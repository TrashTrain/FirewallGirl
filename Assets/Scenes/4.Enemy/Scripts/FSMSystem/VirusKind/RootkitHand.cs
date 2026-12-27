using System.Collections.Generic;
using UnityEngine;

/// <summary>원본 CardObject를 건드리지 않고 손에 있는 카드 인스턴스의 상태만 관리한다.</summary>
public sealed class RootkitHand
{
    readonly HashSet<PlayerCard> infected = new();
    readonly Dictionary<PlayerCard, int> seals = new();
    readonly Dictionary<PlayerCard, int> bombs = new();
    PlayerCard hooked;
    bool hookUsed;

    public int Count => infected.Count;
    public bool Infected(PlayerCard card) => infected.Contains(card);
    public bool Sealed(PlayerCard card) => seals.ContainsKey(card);
    public bool Keep(PlayerCard card) => Infected(card) || Sealed(card) || bombs.ContainsKey(card);
    public CardType TypeOf(PlayerCard card) => card == hooked ? CardType.Root : card.Type;

    public bool Preview(PlayerCard card, float probability)
    {
        if (card.IsInPreview)
        {
            if (card == hooked) hooked = null;
            return false;
        }
        if (hookUsed || card.Type == CardType.Root || Random.value >= probability) return false;
        hookUsed = true;
        hooked = card;
        return true;
    }

    public void CancelPreview() => hooked = null;

    public string Label(PlayerCard card)
    {
        string text = card == hooked ? Loc.T("루트 ") : "";
        if (Infected(card)) text += Loc.T("감염 x1.2 ");
        if (seals.TryGetValue(card, out int seal)) text += Loc.F($"봉인 {seal} ");
        if (bombs.TryGetValue(card, out int bomb)) text += Loc.F($"폭탄 {bomb}");
        return text.TrimEnd();
    }

    public void Used(PlayerCard card, bool patch)
    {
        if (patch) infected.Clear();
        else infected.Remove(card);
        bombs.Remove(card);
        if (card == hooked) hooked = null;
    }

    public int Infect(IReadOnlyList<PlayerCard> cards, int amount)
    {
        var pool = new List<PlayerCard>();
        foreach (var card in cards)
            if (card && !Infected(card)) pool.Add(card);
        int count = Mathf.Min(pool.Count, amount);
        for (int n = 0; n < count; n++)
        {
            int index = Random.Range(0, pool.Count);
            infected.Add(pool[index]);
            pool.RemoveAt(index);
        }
        return count;
    }

    public bool Mark(IReadOnlyList<PlayerCard> cards, bool seal, int turns)
    {
        var pool = new List<PlayerCard>();
        foreach (var card in cards)
            if (card && !Sealed(card) && !bombs.ContainsKey(card)) pool.Add(card);
        if (pool.Count == 0) return false;
        var target = pool[Random.Range(0, pool.Count)];
        if (seal) seals[target] = turns;
        else bombs[target] = turns;
        return true;
    }

    public int EndTurn(IReadOnlyList<PlayerCard> cards, int infectionDamage, int bombDamage)
    {
        hooked = null;
        hookUsed = false;
        int damage = Count * infectionDamage;
        var spread = new List<PlayerCard>();
        for (int i = 0; i < cards.Count; i++)
        {
            var card = cards[i];
            if (!card) continue;
            if (seals.ContainsKey(card) && --seals[card] <= 0) seals.Remove(card);
            if (bombs.ContainsKey(card) && --bombs[card] <= 0)
            {
                bombs.Remove(card);
                damage += bombDamage;
            }
            if (!Infected(card)) continue;
            bool left = i > 0 && !Infected(cards[i - 1]);
            bool right = i + 1 < cards.Count && !Infected(cards[i + 1]);
            if (left || right)
                spread.Add(cards[i + (left && (!right || Random.value < .5f) ? -1 : 1)]);
        }
        foreach (var card in spread) infected.Add(card);
        return damage;
    }
}
