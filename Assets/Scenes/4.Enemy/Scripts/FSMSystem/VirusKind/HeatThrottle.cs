using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 챕터4 일반 몬스터: 히트스로틀.throttle (GPU 열 스로틀링)
///
/// 방어도를 계속 누적하며 버티지만, [과열] 카운터가 임계치(5)에 도달하면 자동으로 자해하며 리셋된다.
/// 무한 버티기를 막는 자체 브레이크가 있는, 챕터4 몬스터 중 가장 복잡한 구조 — 개발 순서상 마지막.
///
/// 스탯(HP25/ATK2/DEF10)·스폰(단독 또는 쿨러.fan과 동시)은 VirusObjectSO/프리팹/씬에서 지정.
/// </summary>
public class HeatThrottle : Virus
{
    private const int   ThrottleDefGain         = 5;    // 스로틀링 방어도 증가
    private const int   OverheatThreshold       = 5;    // [과열] 발동 카운터
    private const float OverheatSelfDamageRatio = 0.3f; // 자해 데미지 = 현재 방어도 × 비율

    private int  _overheatCounter = 0;
    private bool _recoveryTurn    = false; // 과열 직후 1턴: 저전력 타격만

    protected override Dictionary<string, string> GetActionDescriptions() =>
        new Dictionary<string, string>
        {
            { "Def",   Loc.T("방어도 +5, [과열] 카운터 +1. (스로틀링)") },
            { "Atk",   Loc.T("공격력만큼 피해를 줍니다. (저전력 타격)") },
            { "Debuf", Loc.T("[과열] 카운터 5 도달 시 자동 발동: 자해(현재 방어도의 30%) + 방어도/카운터 초기화.") },
        };

    protected override void Start()
    {
        base.Start();
        GraphicOverloadManager.Instance.EnsureEffectsRegistered();
    }

    // ─── 행동 결정 ────────────────────────────────────────────────
    protected override void RollNextAction()
    {
        if (_recoveryTurn) { NextAction = State.Atk; return; } // 과열 직후 재정비 턴

        NextAction = Random.Range(0, 100) < 60 ? State.Def : State.Atk; // 스로틀링 60% / 저전력 타격 40%
    }

    // ─── 행동 실행 ────────────────────────────────────────────────
    protected override IEnumerator CoRunStateAction(State s)
    {
        _recoveryTurn = false;
        switch (s)
        {
            case State.Def: yield return CoThrottle();        break;
            case State.Atk: yield return CoLowPowerStrike();  break;
            default: yield break;
        }
    }

    // 스로틀링: 방어도 +5, [과열] 카운터 +1. 임계 도달 시 즉시 자동 [과열] 발동.
    private IEnumerator CoThrottle()
    {
        _overheatCounter++;
        yield return CoGuard(() =>
        {
            virusData.DefCnt += ThrottleDefGain;
            UpdateData();
        });

        if (_overheatCounter >= OverheatThreshold)
            yield return CoOverheat();
    }

    // 저전력 타격: 공격력만큼 피해 (세 몬스터 중 가장 낮은 고정 데미지)
    private IEnumerator CoLowPowerStrike()
    {
        yield return CoMobStrike(() =>
        {
            HitPlayer(virusData.AtkDmg);
            GraphicOverloadManager.Instance.AddOverload(1); // 챕터4 몬스터 공격 시 [그래픽 과부하] +1
        });
    }

    // 과열: 자동 발동 — 자해(현재 방어도 × 30%) + 방어도/과열 카운터 초기화
    private IEnumerator CoOverheat()
    {
        yield return CoSpecial(() =>
        {
            int selfDmg = Mathf.RoundToInt(virusData.DefCnt * OverheatSelfDamageRatio);
            virusData.DefCnt = 0;
            _overheatCounter = 0;
            _recoveryTurn = true;
            virusData.CurHpCnt = Mathf.Max(0, virusData.CurHpCnt - selfDmg);
            UpdateData();
            Debug.Log($"[HeatThrottle] 과열 발동 — 자해 {selfDmg}, 남은 체력 {virusData.CurHpCnt}");
        });

        if (virusData.CurHpCnt <= 0) OnDeath();
    }
}
