using System.Collections;
using UnityEngine;

public sealed class RootkitEcho : RootkitCaster
{
    protected override BossStrike Strike => BossStrike.RootSpell;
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
            bool heavy = owner.Compressible;
            yield return CoCast(heavy ? Spell.Cube : Spell.Lance, owner.EchoAttack(virusData.AtkDmg));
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
        PlayFall();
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
