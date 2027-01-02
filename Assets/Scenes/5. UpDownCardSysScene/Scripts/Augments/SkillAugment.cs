using UnityEngine;

/// <summary>증강이 하는 일. 값은 에셋에 저장되므로 순서를 바꾸지 않는다.</summary>
public enum AugmentSkill
{
    None,
    // 커먼
    WarmUp, Shield, AutoHeal, SpareMemory, VaccineBoost, PatchBoost, RootBoost, Storage,
    // 레어
    Loot, Chain, Triple, Solo, Contagion, Thorns, Pain, Recycle,
    // 유니크
    DoubleStart, KeepDefense, Overload, AnyType, Crisis,
    // 에픽
    Revive, Loop, Certified, HoldDefense
}

/// <summary>좋은 효과(gain)와 부정 효과(loss)를 함께 갖는 증강. 조합과 피격에 걸리는 효과는 PlayerAugments가 처리한다.</summary>
[CreateAssetMenu(menuName = "Augments/Skill")]
public class SkillAugment : AugmentBase
{
    public AugmentSkill skill;
    public int gain;
    public int loss; // 부정 효과. 항상 0 이하이다.

    public override void OnEquip(BattleContext context)
    {
        PlayerManager player = context.player;
        switch (skill)
        {
            case AugmentSkill.Storage: player.AddPermanentStat(StatType.Health, gain); break;
            case AugmentSkill.Overload: player.AddPermanentStat(StatType.Cost, gain); break;
            case AugmentSkill.HoldDefense:
            case AugmentSkill.KeepDefense: player.AddPermanentStat(StatType.Attack, loss); break;
            case AugmentSkill.Revive:
            case AugmentSkill.Certified: player.LowerMaxHP(loss); break;
        }
        player.UpdateUI();
    }

    public override void OnBattleStart(BattleContext context)
    {
        PlayerManager player = context.player;
        switch (skill)
        {
            case AugmentSkill.WarmUp:
                player.AddAugmentStat(StatType.Attack, gain, augmentName);
                player.AddAugmentStat(StatType.Defense, loss, augmentName);
                break;
            case AugmentSkill.Shield:
                player.AddAugmentStat(StatType.Defense, gain, augmentName);
                player.AddAugmentStat(StatType.Attack, loss, augmentName);
                break;
            case AugmentSkill.AutoHeal:
            case AugmentSkill.Storage:
                player.AddAugmentStat(StatType.Defense, loss, augmentName);
                break;
            case AugmentSkill.SpareMemory:
                player.DrawMoreNextTurn(gain);
                player.PayHealth(loss);
                break;
            case AugmentSkill.Loot:
            case AugmentSkill.Crisis:
                player.PayHealth(loss);
                break;
            case AugmentSkill.DoubleStart:
                player.AddExtraCombo(gain);
                break;
        }
    }

    public override void OnVirusKilled(BattleContext context)
    {
        PlayerManager player = context.player;
        switch (skill)
        {
            case AugmentSkill.Loot: player.Heal(gain); break;
            case AugmentSkill.Chain:
                player.AddCostNextTurn(gain);
                player.PayHealth(loss);
                break;
            case AugmentSkill.Contagion:
                if (player.SpreadQuarantine(context.viruses[0])) player.PayHealth(loss);
                break;
        }
    }
}
