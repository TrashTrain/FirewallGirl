using System.Collections.Generic;
using UnityEngine;

/// <summary>능력치를 올리고 내리는 것 말고 카드가 하는 일. Copy부터는 조합하지 않고 누르는 즉시 발동한다.</summary>
public enum CardSkill
{
    None,
    // 백신
    Quarantine, QuarantineAll, Antibody, Detonate, Culture, Memory,
    // 패치
    AutoUpdate, DoubleWall, Traceback, PortBlock, Audit, Rollback,
    // 루트
    Elevate, Pierce, Backdoor, KernelPanic, MemoryDump, Signature,
    // 특수
    Copy, Undo, Convert, Reserve, Debug, PowerSave
}

/// <summary>카드 고유 효과. 미리보기와 실제 적용이 같은 계산(Effect)을 쓴다.</summary>
public partial class PlayerManager
{
    public const int AntibodyBonus = 3, MemoryNeed = 5, MemoryBonus = 7, UpdateTurns = 3;
    public const int ExposedAt = -5, ExposedPercent = 50; // 취약: 방어력이 이 값 이하가 되면 받는 피해가 늘어난다

    private int extraCombos, counter, powerSave, pendingDraw, battleVaccines, lostLastTurn, enemyTurnHP, blocked, picks, exposedTurns;
    private bool pierce, keepDefense;
    private Virus acting;
    private CardSkill picking;

    public bool Picking => picking != CardSkill.None;
    private bool ComboSpent => isCombinationUsedThisTurn && extraCombos <= 0;

    private struct SkillContext
    {
        public int hand, vaccines, usedVaccines;
        public bool quarantined, signed, crisis;
    }

    private CardType TypeNow(PlayerCard card) =>
        BossRootkitZero.Active ? BossRootkitZero.Active.Cards.TypeOf(card) : card.Type;

    // 조합을 시작할 때 한 번만 읽는다. 카드를 쓰는 도중에 손패가 줄어도 값이 바뀌지 않는다.
    private SkillContext ReadSkills()
    {
        var context = new SkillContext
        {
            hand = handCards.FindAll(card => card && !card.isFakeCard && !sequenceQueue.Contains(card)).Count,
            vaccines = sequenceQueue.FindAll(card => TypeNow(card) == CardType.Vaccine).Count,
            usedVaccines = battleVaccines,
            crisis = InCrisis,
            signed = sequenceQueue.Exists(card => card.cardData.skill == CardSkill.Signature),
            quarantined = Foes().Exists(foe => foe.Quarantine > 0)
                || sequenceQueue.Exists(card => card.cardData.skill is CardSkill.Quarantine or CardSkill.QuarantineAll)
        };
        return context;
    }

    /// <summary>배율까지 적용한 수치로 실제로 바뀔 능력치를 구한다. 능력치를 올리지 않는 카드는 gain이 0이다.</summary>
    private static (int gain, int loss) Effect(PlayerCard card, int pos, int neg, SkillContext context, int defense, int lostHP, int lostLastTurn)
    {
        CardSkill skill = card.cardData.skill;
        if (context.crisis && neg < 0) neg = 0;
        if (skill == CardSkill.MemoryDump) neg *= context.hand;
        if (context.signed && skill != CardSkill.Signature && neg < 0) neg = -((1 - neg) / 2);
        int gain = skill switch
        {
            CardSkill.Antibody => pos + (context.quarantined ? AntibodyBonus : 0),
            CardSkill.Culture => pos * Mathf.Max(0, context.vaccines - (card.Type == CardType.Vaccine ? 1 : 0)),
            CardSkill.Memory => pos + (context.usedVaccines >= MemoryNeed ? MemoryBonus : 0),
            CardSkill.Audit => pos + Mathf.Max(0, defense) / 2,
            CardSkill.Rollback => pos + lostLastTurn / 2,
            CardSkill.KernelPanic => pos * (Mathf.Max(0, lostHP) / 10),
            CardSkill.MemoryDump => pos * context.hand,
            CardSkill.Quarantine or CardSkill.QuarantineAll or CardSkill.Detonate or CardSkill.Traceback
                or CardSkill.PortBlock or CardSkill.Backdoor => 0,
            _ => pos
        };
        return (gain, neg);
    }

    private void ApplyCard(PlayerCard card, int pos, int neg, SkillContext context)
    {
        CardObject data = card.cardData;
        var (gain, loss) = Effect(card, pos, neg, context, DefensePower, MaxHP - currentHP, lostLastTurn);
        if (data.skill == CardSkill.AutoUpdate)
        {
            AddLastingStat(data.positiveStatType, gain, UpdateTurns, data.cardName);
            AddLastingStat(data.negativeStatType, loss, UpdateTurns, data.cardName);
            return;
        }
        AddTurnStatDelta(data.positiveStatType, gain);
        Virus aimed = Aimed();
        switch (data.skill)
        {
            case CardSkill.Quarantine:
                if (aimed) aimed.AddQuarantine(pos);
                break;
            case CardSkill.QuarantineAll:
                foreach (Virus foe in Foes()) foe.AddQuarantine(pos);
                break;
            case CardSkill.Detonate:
                if (aimed) aimed.Detonate(pos);
                break;
            case CardSkill.DoubleWall: keepDefense = true; break;
            case CardSkill.Traceback: counter += pos; break;
            case CardSkill.PortBlock:
                if (aimed) aimed.AddWeaken(pos);
                break;
            case CardSkill.Pierce: pierce = true; break;
            case CardSkill.Backdoor: pendingDraw += pos; break;
        }
        ApplyLoss(data.negativeStatType, loss);
    }

    // 자동 업데이트나 증강처럼 정해진 턴 동안 이어지는 변화. 방어 불가와 방어 배율은 한 턴짜리와 똑같이 따른다.
    private void AddLastingStat(StatType stat, int value, int turns, string source)
    {
        if (stat == StatType.Defense && value > 0)
        {
            if (cannotGainDefenseTurns > 0) return;
            value = Mathf.RoundToInt(value * defenseMultiplier);
        }
        if (value == 0) return;
        activeModifiers.Add(new StatModifier
        {
            statType = stat, amount = value, durationTurns = turns, isBuff = value > 0, fromCard = true,
            descriptionText = $"{Loc.T(source)}\n{GetStatNameKorean(stat)} {value:+#;-#;0}"
        });
    }

    /// <summary>지금 때릴 수 있는 적. 앞쪽부터 센다.</summary>
    private static List<Virus> Foes()
    {
        var foes = new List<Virus>();
        foreach (Virus virus in FindObjectsOfType<Virus>())
            if (virus.virusData != null && virus.virusData.CurHpCnt > 0
                && !(virus is BossRootkitZero root && root.Battle == BossRootkitZero.Round.Waves)) foes.Add(virus);
        foes.Sort((a, b) => a.spawnNum.CompareTo(b.spawnNum));
        return foes;
    }

    public IReadOnlyList<Virus> AliveFoes() => Foes();

    /// <summary>적 한 명에게 쓰는 카드의 대상. 고른 적이 없으면 맨 앞 적이다.</summary>
    private Virus Aimed()
    {
        Virus chosen = Target;
        if (chosen) return chosen;
        var foes = Foes();
        return foes.Count > 0 ? foes[0] : null;
    }

    // ─── 취약 ────────────────────────────────────────────────

    private static bool Exposes(int before, int after) => after < before && after <= ExposedAt;

    // 카드로 방어력이 깎여 기준 밑으로 내려가면 이어지는 적 턴까지 취약해진다.
    private void CheckExposed(int before)
    {
        if (!Exposes(before, ShownDefense)) return;
        if (exposedTurns == 0) StatusPulse.Weaken(this);
        exposedTurns = 1;
    }

    /// <summary>취약까지 반영한 피해. 방어력으로 막기 전에 늘어난다.</summary>
    public int Exposed(int damage) =>
        exposedTurns > 0 && damage > 0 ? Mathf.CeilToInt(damage * (100 + ExposedPercent) / 100f) : damage;

    // ─── 특수 카드 ───────────────────────────────────────────

    private bool CanUseSkill(PlayerCard card) =>
        card.cardData.skill is not (CardSkill.Copy or CardSkill.Convert or CardSkill.Reserve)
        || handCards.Exists(other => other != card && CanPick(card.cardData.skill, other));

    private void UseSkill(PlayerCard card)
    {
        int pos = CardDeltas(card, 1f).pos;
        switch (card.cardData.skill)
        {
            case CardSkill.Copy:
            case CardSkill.Convert:
            case CardSkill.Reserve:
                picking = card.cardData.skill;
                picks = pos;
                break;
            case CardSkill.Undo: extraCombos += pos; break;
            case CardSkill.Debug:
                for (int i = 0; i < pos && RemoveDebuff(); i++) { }
                DrawCards(1);
                break;
            case CardSkill.PowerSave: powerSave += pos; break;
        }
        ApplyLoss(card.cardData.negativeStatType, SpecialLoss(card));
    }

    private int SpecialLoss(PlayerCard card) => InCrisis ? 0 : CardDeltas(card, 1f).neg;

    // 보스가 직접 관리하는 상태는 지워도 되살아나므로 건드리지 않는다.
    private bool RemoveDebuff()
    {
        int index = activeModifiers.FindIndex(mod => mod.amount < 0);
        if (cannotGainDefenseTurns > 0) cannotGainDefenseTurns = 0;
        else if (exposedTurns > 0) exposedTurns = 0;
        else if (lagDebuffTurns > 0) lagDebuffTurns = 0;
        else if (index >= 0)
        {
            int before = TotalCost;
            activeModifiers.RemoveAt(index);
            currentCost += Mathf.Max(0, TotalCost - before);
        }
        else return false;
        return true;
    }

    private static bool CanPick(CardSkill skill, PlayerCard card)
    {
        if (!card || !card.cardData || card.isFakeCard || card.IsSealed) return false;
        return skill switch
        {
            // 복제한 카드를 다시 복제하면 비용이 0일 때 끝없이 늘어난다.
            CardSkill.Copy => !card.isTemporary && card.cardData.skill != CardSkill.Copy,
            CardSkill.Reserve => !card.isTemporary && !card.Reserved,
            CardSkill.Convert => card.Type is CardType.Vaccine or CardType.Patch or CardType.Root,
            _ => false
        };
    }

    public bool CanPick(PlayerCard card) => Picking && CanPick(picking, card);

    /// <summary>대상을 고르는 중이면 누른 카드에 효과를 적용한다. 고르는 중이 아니면 false.</summary>
    public bool TryPick(PlayerCard card)
    {
        if (!Picking) return false;
        if (_running || !GameManager.PlayerTurn || !CanPick(card)) return true;
        switch (picking)
        {
            case CardSkill.Copy:
                DrawFlashCard(card.cardData);
                handCards[handCards.Count - 1].SetType(card.Type);
                break;
            case CardSkill.Reserve:
                card.Reserved = true;
                break;
            case CardSkill.Convert:
                card.SetType(card.Type == CardType.Vaccine ? CardType.Patch : card.Type == CardType.Patch ? CardType.Root : CardType.Vaccine);
                break;
        }
        CardDeckController.instance.UpdateCardVisuals(card.gameObject, card.cardData);
        picks--;
        CheckPick();
        UpdateSequenceSummaryUI();
        return true;
    }

    private void CheckPick()
    {
        if (picks <= 0 || !handCards.Exists(CanPick)) picking = CardSkill.None;
        foreach (var card in handCards) if (card && !card.isFakeCard) card.SetPreviewState(card.IsInPreview);
    }

    private string PickPrompt() => picking switch
    {
        CardSkill.Copy => Loc.T("복제할 카드를 고르세요"),
        CardSkill.Convert => Loc.T("속성을 바꿀 카드를 고르세요"),
        CardSkill.Reserve => Loc.T("다음 턴까지 남길 카드를 고르세요"),
        _ => null
    };

    // ─── 턴과 전투의 경계 ────────────────────────────────────

    private void ResetSkills()
    {
        extraCombos = counter = powerSave = pendingDraw = battleVaccines = lostLastTurn = blocked = picks = exposedTurns = 0;
        pierce = keepDefense = ultimateTired = false;
        acting = null;
        picking = CardSkill.None;
        activeModifiers.RemoveAll(mod => mod.fromCard);
        ResetAugments();
    }

    // 지속 효과의 남은 턴을 깎은 뒤, 한 턴짜리 능력치를 지우기 전에 부른다.
    private void EndSkillTurn()
    {
        int left = turnDeltaStats[(int)StatType.Defense];
        string source = Loc.T("이중 방화벽");
        bool hold = Gain(AugmentSkill.HoldDefense) > 0;
        if (hold && battleTurn > 0 && !isDefenseRetained) HoldDefense(left);
        if (hold) left = 0;
        else if (!keepDefense)
        {
            source = Loc.T("방어 유지");
            left = battleTurn > 0 ? left * Gain(AugmentSkill.KeepDefense) / 100 : 0;
        }
        if (!isDefenseRetained && left > 0)
            activeModifiers.Add(new StatModifier
            {
                statType = StatType.Defense, amount = left, durationTurns = 1, isBuff = true, fromCard = true,
                descriptionText = Loc.F($"{source}\n지난 턴에 남은 방어력 +{left}")
            });
        keepDefense = false;
        extraCombos = counter = 0;
        picking = CardSkill.None;
    }

    // 상시 방화벽: 남은 방어력을 한 칸에 모아 전투가 끝날 때까지 쌓는다. 막거나 카드로 깎인 만큼 줄어든다.
    private void HoldDefense(int left)
    {
        var wall = activeModifiers.Find(mod => mod.held);
        int total = Mathf.Max(0, (wall?.amount ?? 0) + left);
        activeModifiers.Remove(wall);
        if (total == 0) return;
        activeModifiers.Add(new StatModifier
        {
            statType = StatType.Defense, amount = total, durationTurns = 1, isBuff = true, fromCard = true, held = true,
            descriptionText = Loc.F($"상시 방화벽\n쌓아 둔 방어력 +{total}")
        });
    }

    private int TakePendingDraw()
    {
        int count = pendingDraw;
        pendingDraw = 0;
        return count;
    }

    // 새 턴의 코스트를 채우기 직전에 부른다.
    private void CarryCost()
    {
        int saved = Mathf.Min(currentCost, powerSave);
        powerSave = 0;
        if (saved > 0)
            activeModifiers.Add(new StatModifier
            {
                statType = StatType.Cost, amount = saved, durationTurns = 1, isBuff = true, fromCard = true,
                descriptionText = Loc.F($"절전 모드\n지난 턴에 남긴 코스트 +{saved}")
            });
    }

    public void BeginEnemyTurn() => enemyTurnHP = currentHP;
    public void EndEnemyTurn()
    {
        lostLastTurn = Mathf.Max(0, enemyTurnHP - currentHP);
        foreach (Virus virus in FindObjectsOfType<Virus>()) virus.EndWeaken();
    }

    public void BeginEnemyAction(Virus enemy)
    {
        acting = enemy;
        blocked = blockedHits = 0;
    }

    /// <summary>행동을 마친 적에게 역추적과 가시 방화벽의 피해를 돌려준다. 동작 도중에 쓰러지면 연출이 끊기므로 끝난 뒤에 준다.</summary>
    public void EndEnemyAction()
    {
        Virus enemy = acting;
        acting = null;
        if (blocked <= 0) return;
        nextAttack += Loss(AugmentSkill.Thorns) * blockedHits;
        int damage = Gain(AugmentSkill.Thorns) * blockedHits + (counter > 0 ? blocked / 2 + counter : 0);
        if (damage > 0 && enemy && enemy.virusData.CurHpCnt > 0) enemy.ApplyDamage(damage);
    }

    public void AddSkillStatus(System.Action<string, bool, int> add)
    {
        if (exposedTurns > 0) add(Loc.F($"취약\n받는 피해 {ExposedPercent}% 증가\n({exposedTurns}턴 남음)"), false, exposedTurns);
        if (extraCombos > 0) add(Loc.F($"추가 조합\n이번 턴에 조합 {extraCombos}번 더 사용"), true, extraCombos);
        if (pierce) add(Loc.T("강제 실행\n이번 턴 공격이 적의 방어력을 무시"), true, 0);
        if (keepDefense) add(Loc.T("이중 방화벽\n남은 방어력이 다음 턴까지 유지"), true, 0);
        if (counter > 0) add(Loc.F($"역추적\n공격을 막으면 막은 피해의 절반 + {counter}을 돌려줌"), true, counter);
        if (pendingDraw > 0) add(Loc.F($"백도어\n다음 턴에 카드 {pendingDraw}장 더 뽑음"), true, pendingDraw);
        if (powerSave > 0) add(Loc.F($"절전 모드\n남은 코스트를 최대 {powerSave}까지 다음 턴으로 넘김"), true, powerSave);
        AddUltimateStatus(add);
        AddAugmentStatus(add);
    }
}
