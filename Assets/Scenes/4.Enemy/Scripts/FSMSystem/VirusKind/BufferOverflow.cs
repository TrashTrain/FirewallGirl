using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 챕터3 일반 몬스터: 버퍼.오버플로 (버퍼 오버플로우)
///
/// [버퍼 충전](2턴, 방어도 누적) → [과부하 방출](공격력 × [누수] 스택 + 카드 봉쇄)
/// → 이후 [범람] 또는 재충전(50:50)을 반복하는 폭발형.
///  - 충전 중 처치: [폭발 저지] 데미지 2 + [누수 데이터 수집] +1 보너스.
///  - 충전 완료 후 처치: [폭발 저지] 데미지 1 + [과부하](카드 1장 봉쇄).
///
/// 스탯(HP20/ATK7/DEF1)·스폰(1마리 단독, 중반 이후 RamLeak 2와 동시)은 SO/프리팹/씬에서 지정.
/// </summary>
public class BufferOverflow : Virus
{
    private const int ChargeDef   = 2; // 충전 1턴당 방어도
    private const int ChargeTurns = 2; // 충전 소요 턴

    private int _chargeLeft = ChargeTurns; // 남은 충전 턴 (시작 시 충전부터)
    private bool _dischargePending = false; // 충전 완료 → 다음 턴 과부하 방출 예고

    protected override Dictionary<string, string> GetActionDescriptions() =>
        new Dictionary<string, string>
        {
            { "Def",   "2턴간 방어도를 모읍니다. (충전 중 — 공격 없음)" },
            { "Atk",   "공격력 × [누수] 스택 피해를 주고, 다음 턴 카드 1장을 봉쇄합니다. (과부하 방출)" },
            { "Debuf", "[누수 데이터 수집]을 2 감소시키고 [누수]를 1 부여합니다. (범람)" },
        };

    protected override void Start()
    {
        base.Start();
        LeakDataManager.Instance.EnsureEffectsRegistered();
    }

    // ─── 행동 결정 ────────────────────────────────────────────────
    protected override void RollNextAction()
    {
        if (_chargeLeft > 0)        { NextAction = State.Def;  return; } // 충전 중
        if (_dischargePending)      { NextAction = State.Atk;  return; } // 과부하 방출 (예고됨)

        // 방출 이후: 범람 or 재충전 (50:50)
        if (Random.Range(0, 2) == 0)
        {
            NextAction = State.Debuf; // 범람
        }
        else
        {
            _chargeLeft = ChargeTurns; // 재충전 시작
            NextAction = State.Def;
        }
    }

    // ─── 행동 실행 ────────────────────────────────────────────────
    protected override IEnumerator CoRunStateAction(State s)
    {
        switch (s)
        {
            case State.Def:   yield return CoBufferCharge();      break;
            case State.Atk:   yield return CoOverloadDischarge(); break;
            case State.Debuf: yield return CoFlood();             break;
            default: yield break;
        }
    }

    // 버퍼 충전: 방어도 누적, 충전 완료 시 다음 턴 방출 예고
    private IEnumerator CoBufferCharge()
    {
        virusData.DefCnt += ChargeDef;
        UpdateData();

        if (_chargeLeft > 0) _chargeLeft--;
        if (_chargeLeft == 0) _dischargePending = true; // 1턴 전 예고

        yield return CoNudge();
    }

    // 과부하 방출: 공격력 × [누수] 스택 피해 + 다음 턴 카드 1장 봉쇄
    private IEnumerator CoOverloadDischarge()
    {
        _dischargePending = false;

        int leak = LeakDataManager.Instance.LeakStacks;
        int dmg = virusData.AtkDmg * leak;

        if (dmg > 0) yield return CoCustomAttack(dmg);
        else         yield return new WaitForSeconds(0.3f);

        LeakDataManager.Instance.SealRandomCardNextTurn(1); // [과부하]
    }

    // 범람: 수집 -2, 누수 +1
    private IEnumerator CoFlood()
    {
        LeakDataManager.Instance.ReduceCollect(2);
        LeakDataManager.Instance.AddLeak(1);
        yield return CoNudge();
    }

    // ─── 사망 처리 (폭발 저지) ────────────────────────────────────
    protected override void OnDeath()
    {
        bool killedWhileCharging = _chargeLeft > 0;

        if (killedWhileCharging)
        {
            // 충전 중 처치: 데미지 2 + 수집 +1 (과부하 없음)
            PlayerManager.instance?.TakeDamage(2);
            LeakDataManager.Instance.AddCollect(1);
            Debug.Log("[Buffer] 충전 중 폭발 저지 — 데미지 2 + 수집 +1");
        }
        else
        {
            // 일반 처치: 데미지 1 + [과부하](카드 1장 봉쇄)
            PlayerManager.instance?.TakeDamage(1);
            LeakDataManager.Instance.SealRandomCardNextTurn(1);
            Debug.Log("[Buffer] 폭발 저지 — 데미지 1 + 과부하");
        }

        base.OnDeath();
    }

    // ─── 연출 헬퍼 ────────────────────────────────────────────────
    private IEnumerator CoCustomAttack(int damage)
    {
        Transform playerTr = PlayerManager.instance != null ? PlayerManager.instance.transform : null;
        if (playerTr == null) yield break;

        Vector3 start = _originPos;
        Vector3 target = playerTr.position;
        target.y = start.y;

        yield return LerpPos(start, target, 0.3f);
        PlayerManager.instance.TakeDamage(damage);
        yield return new WaitForSeconds(0.1f);
        yield return LerpPos(target, start, 0.3f);
        transform.position = start;
    }

    private IEnumerator CoNudge()
    {
        Vector3 start = _originPos;
        Vector3 up = start + new Vector3(0f, 0.20f, 0f);
        yield return LerpPos(start, up, 0.15f);
        yield return LerpPos(up, start, 0.15f);
        transform.position = start;
    }
}
