using UnityEngine;

/// <summary>전투 도중 조건에 따라 걸리는 증강 효과. 조합 미리보기와 실제 적용이 같은 값을 읽는다.</summary>
public partial class PlayerManager
{
    private int battleTurn, blockedHits, nextAttack, nextCost;
    private bool specialUsed, revived, won;

    /// <summary>무한 루프가 센 조합 횟수. 전투가 끝나도 이어지고 저장된다.</summary>
    [System.NonSerialized] public int loopCount;

    // 커먼은 여러 번 얻을 수 있으므로 가진 만큼 더한다.
    private int Gain(AugmentSkill skill)
    {
        int sum = 0;
        foreach (var augment in activeAugments) if (augment is SkillAugment owned && owned.skill == skill) sum += owned.gain;
        return sum;
    }

    private int Loss(AugmentSkill skill)
    {
        int sum = 0;
        foreach (var augment in activeAugments) if (augment is SkillAugment owned && owned.skill == skill) sum += owned.loss;
        return sum;
    }

    /// <summary>이미 가진 증강인가. 레어 이상은 한 번만 나온다.</summary>
    public bool HasAugment(AugmentBase augment) =>
        activeAugments.Exists(owned => owned.name.Replace("(Clone)", "").Trim() == augment.name);

    // ─── 카드 수치 ───────────────────────────────────────────

    /// <summary>속성 강화 증강을 카드 수치에 더한다. 오르는 수치는 1 밑으로 내려가지 않는다.</summary>
    public (int pos, int neg) Boost(CardType type, int pos, int neg)
    {
        int up = type switch
        {
            CardType.Vaccine => Gain(AugmentSkill.VaccineBoost) + Loss(AugmentSkill.RootBoost),
            CardType.Patch => Gain(AugmentSkill.PatchBoost) + Loss(AugmentSkill.RootBoost),
            CardType.Root => Loss(AugmentSkill.VaccineBoost) + Loss(AugmentSkill.PatchBoost),
            _ => 0
        };
        if (pos > 0) pos = Mathf.Max(1, pos + up);
        if (type == CardType.Root && neg < 0) neg = Mathf.Min(0, neg + Gain(AugmentSkill.RootBoost));
        return (pos, neg);
    }

    private float AugmentRate(float rate)
    {
        if (Gain(AugmentSkill.AnyType) > 0) rate = specialUsed ? 1.5f : Mathf.Min(rate, 1f);
        if (rate == 1.5f && Gain(AugmentSkill.Certified) > 0) rate = 2f;
        if (sequenceQueue.Count == 1 && Gain(AugmentSkill.Solo) > 0) rate *= 2f;
        return rate;
    }

    private bool InCrisis => Gain(AugmentSkill.Crisis) > 0 && currentHP * 100 < MaxHP * Gain(AugmentSkill.Crisis);
    private bool LoopReady => Gain(AugmentSkill.Loop) > 0 && loopCount % Gain(AugmentSkill.Loop) == Gain(AugmentSkill.Loop) - 1;

    // 카드의 부정 수치를 적용한다. 체력이 실제로 줄었을 때만 고통 변환이 발동한다.
    private void ApplyLoss(StatType stat, int value)
    {
        int before = currentHP;
        AddTurnStatDelta(stat, value);
        if (stat != StatType.Health || currentHP >= before || Gain(AugmentSkill.Pain) == 0) return;
        AddTurnStatDelta(StatType.Attack, Gain(AugmentSkill.Pain));
        AddTurnStatDelta(StatType.Defense, Loss(AugmentSkill.Pain));
    }

    private void AfterCombo(int cards, bool works, bool free)
    {
        if (works && cards == 3 && Gain(AugmentSkill.Triple) > 0)
        {
            AddTurnStatDelta(StatType.Attack, Gain(AugmentSkill.Triple));
            AddTurnStatDelta(StatType.Defense, Loss(AugmentSkill.Triple));
        }
        if (Gain(AugmentSkill.Loop) == 0) return;
        loopCount++;
        if (free) PayHealth(Loss(AugmentSkill.Loop));
    }

    // 재활용은 턴마다 처음 쓴 특수 카드에만 걸린다. 비용 0인 카드로 끝없이 뽑는 것을 막는다.
    private void AfterSpecial()
    {
        if (!specialUsed && Gain(AugmentSkill.Recycle) > 0)
        {
            DrawCards(Gain(AugmentSkill.Recycle));
            PayHealth(Loss(AugmentSkill.Recycle));
        }
        specialUsed = true;
    }

    // ─── 증강이 쓰는 동작 ────────────────────────────────────

    /// <summary>이번 턴과 이어지는 적 턴 동안만 능력치를 바꾼다.</summary>
    public void AddAugmentStat(StatType stat, int value, string source) =>
        AddLastingStat(stat, value, 1, source);

    public void DrawMoreNextTurn(int count) => pendingDraw += count;
    public void AddExtraCombo(int count) => extraCombos += count;
    public void AddCostNextTurn(int amount) => nextCost += amount;

    /// <summary>부정 효과로 체력을 잃는다. 카드와 마찬가지로 1 밑으로는 내려가지 않는다.</summary>
    public void PayHealth(int amount)
    {
        if (currentHP > 0) currentHP = Mathf.Max(1, currentHP + amount);
        UpdateUI();
    }

    public void Heal(int amount)
    {
        if (amount <= 0 || currentHP <= 0) return;
        currentHP = Capped(currentHP, amount);
        GameAudio.Play("heal");
        UpdateUI();
    }

    /// <summary>최대 체력만 낮춘다. 지금 체력은 새 최대치를 넘을 때만 줄어든다.</summary>
    public void LowerMaxHP(int amount)
    {
        int before = currentHP;
        AddPermanentStat(StatType.Health, amount);
        currentHP = Mathf.Min(before, MaxHP);
    }

    /// <summary>쓰러진 적에게 남은 검역을 고른 적에게 옮긴다. 고른 적이 없거나 쓰러졌으면 맨 앞 적이다.</summary>
    public bool SpreadQuarantine(Virus dead)
    {
        if (!dead || dead.Quarantine <= 0) return false;
        Virus next = Target;
        if (!next || next == dead) next = Foes().Find(foe => foe != dead);
        if (!next) return false;
        next.AddQuarantine(dead.Quarantine);
        return true;
    }

    // 회복은 최대 체력을 넘지 않는다. 이미 넘어 있던 체력을 깎지는 않는다.
    private int Capped(int hp, int amount) => Mathf.Max(hp, Mathf.Min(MaxHP, hp + amount));

    /// <summary>방어력으로 막지 못하는 피해로 체력을 깎는다. 취약이면 더 아프다.</summary>
    public void Harm(int damage) => Hurt(Exposed(damage));

    // 비상 복구가 있으면 전투마다 한 번 1로 버틴다.
    private void Hurt(int damage)
    {
        currentHP = Mathf.Max(0, currentHP - damage);
        if (currentHP > 0 || revived || Gain(AugmentSkill.Revive) == 0) return;
        revived = true;
        currentHP = Gain(AugmentSkill.Revive);
    }

    /// <summary>전투에서 이겼을 때 한 번 부른다.</summary>
    public void BattleWon()
    {
        if (won) return;
        won = true;
        GameAudio.Play("win");
        Heal(Gain(AugmentSkill.AutoHeal));
    }

    // ─── 턴과 전투의 경계 ────────────────────────────────────

    private void ResetAugments()
    {
        battleTurn = blockedHits = nextAttack = nextCost = 0;
        specialUsed = revived = won = false;
    }

    // 카드를 뽑고 코스트를 채우기 전에 부른다.
    private void BeginAugmentTurn()
    {
        specialUsed = false;
        battleTurn++;
        if (battleTurn == 1) TriggerBattleStart(handCards, null);
        if (battleTurn == 2) AddAugmentStat(StatType.Cost, Loss(AugmentSkill.DoubleStart), Loc.T("이중 처리"));
        AddAugmentStat(StatType.Attack, nextAttack, Loc.T("가시 방화벽"));
        AddAugmentStat(StatType.Cost, nextCost, Loc.T("연쇄 반응"));
        nextAttack = nextCost = 0;
        PayHealth(Loss(AugmentSkill.Overload));
    }

    private void AddAugmentStatus(System.Action<string, bool, int> add)
    {
        if (Gain(AugmentSkill.Revive) > 0 && !revived) add(Loc.T("비상 복구\n쓰러질 때 한 번 체력 1로 버팀"), true, 0);
        if (Gain(AugmentSkill.Loop) > 0)
            add(LoopReady ? Loc.F($"무한 루프\n이번 조합은 비용이 없고 체력 {Loss(AugmentSkill.Loop)}")
                : Loc.F($"무한 루프\n{Gain(AugmentSkill.Loop)}번째 조합마다 비용 없음"), true, loopCount % Gain(AugmentSkill.Loop) + 1);
        if (Gain(AugmentSkill.AnyType) > 0)
            add(specialUsed ? Loc.T("만능 속성\n이번 턴 조합 배율이 항상 오름") : Loc.T("만능 속성\n특수 카드를 쓰기 전에는 배율이 오르지 않음"), specialUsed, 0);
        if (InCrisis) add(Loc.T("위기 대응\n카드의 내려가는 수치가 사라짐"), true, 0);
    }
}
