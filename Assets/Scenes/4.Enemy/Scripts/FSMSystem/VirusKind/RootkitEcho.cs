using System.Collections;
using UnityEngine;

public sealed class RootkitEcho : Virus
{
    protected override BossStrike Strike => BossStrike.RootClaw;
    BossRootkitZero owner;
    int turn = 1;

    public void Setup(BossRootkitZero source, int hp)
    {
        owner = source;
        virusData.HpCnt = virusData.CurHpCnt = hp;
        GetComponent<SpriteRenderer>().color = new Color(.46f, .84f, 1, .78f);
        UpdateData();
        RollNextActionAndUpdateIcon();
    }

    protected override void Start() { } // SpawnVirus 직후 Setup으로 초기화한다.

    public override void RollNextActionAndUpdateIcon()
    {
        NextAction = owner && owner.Compressible || turn % 2 == 1 ? State.Atk : State.Debuf;
        enemyUIController.state.UpdateStateImage(NextAction);
    }

    protected override IEnumerator CoRunStateAction(State state)
    {
        if (!owner || owner.Finished) yield break;
        if (state == State.Atk)
        {
            int attack = virusData.AtkDmg;
            bool heavy = owner.Compressible;
            virusData.AtkDmg = owner.EchoAttack(attack);
            if (heavy) yield return CoAttack(MotionStateName("Crush"), strike: BossStrike.RootCrush);
            else yield return CoAttack();
            virusData.AtkDmg = attack;
        }
        else
        {
            yield return CoMotionWindup("Puppet");
            owner.AddLeak();
            StatusPulse.Weaken(PlayerManager.instance);
            yield return CoMotionRecover();
        }
        turn++;
    }

    protected override void OnDeath()
    {
        owner.EchoKilled();
        Dismiss();
    }

    public void Dismiss()
    {
        VirusSpawn.instance.SetDiscountVirusCount();
        enemyUIController.panel.SetActive(false);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }
}
