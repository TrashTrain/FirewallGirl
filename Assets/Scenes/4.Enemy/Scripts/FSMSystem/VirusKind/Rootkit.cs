using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Rootkit : Virus
{
    private const int SelfDefGain = 8;

    protected override Dictionary<string, string> GetActionDescriptions() =>
        new Dictionary<string, string>
        {
            { "Atk", "플레이어의 방어도를 무시하는 관통 공격을 가합니다." },
            { "Def", $"방어도를 {SelfDefGain} 획득합니다." },
        };

    // 50% 관통 공격, 50% 방어도 대량 획득
    protected override void RollNextAction()
    {
        NextAction = Random.Range(0, 2) == 0 ? State.Atk : State.Def;
    }

    protected override IEnumerator CoRunStateAction(State s)
    {
        switch (s)
        {
            case State.Atk:
                yield return CoPenetrateAttack();
                break;
            case State.Def:
                yield return CoRootHide();
                break;
            default:
                yield break;
        }
    }

    // 방어도 무시 관통 공격 — TakeDamage() 우회, currentHP에 직접 피해
    private IEnumerator CoPenetrateAttack()
    {
        yield return CoMobStrike(() =>
        {
            var player = PlayerManager.instance;
            player.currentHP = Mathf.Max(0, player.currentHP - Mathf.Max(0, virusData.AtkDmg - Weaken));
            player.PlayHitMotion();
            player.UpdateUI();
            CombatImpact.Play(GetComponent<SpriteRenderer>(), player.transform.TransformPoint(.16f, .08f, 0f), Mob ? Mob.Accent : Color.red, false);
            if (player.currentHP <= 0) GameManager.Instance.GameOver();
        });
    }

    // 자신 방어도 대량 획득
    private IEnumerator CoRootHide()
    {
        // 몸을 숨긴 뒤 뿌리를 세운다.
        yield return CoSpecial(() =>
        {
            virusData.DefCnt += SelfDefGain;
            UpdateData();
        }, MobMotion.Pose.Guard);
    }
}
