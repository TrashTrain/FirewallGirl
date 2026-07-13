using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 챕터4 일반 몬스터: 쿨러.fan (GPU 냉각팬)
/// 스스로를 계속 보강하며 버티는 순수 방어형 몬스터. 챕터4 몬스터 중 가장 단순한 구조 — 개발 순서상 첫 번째.
/// 스탯(HP30/ATK2/DEF15)·스폰(단독 또는 2마리)은 VirusObjectSO/프리팹/씬에서 지정.
/// </summary>
public class CoolerFan : Virus
{
    private const int DefGain              = 5;  // 방열 강화 방어도 증가
    private const int DefGainBoosted       = 10; // 팬 가속 직후 방열 강화 증가량
    private const int DefThresholdForAtkUp = 30; // 이 이상 누적되면 공격 비중 상승

    private bool _boostedNext = false; // 팬 가속 → 다음 [방열 강화] 2배 고정
    private bool _firstTurn   = true;  // 초반 1턴: 방열 강화만

    protected override Dictionary<string, string> GetActionDescriptions() =>
        new Dictionary<string, string>
        {
            { "Def", "방어도를 강화합니다. (팬 가속 직후엔 2배)" },
            { "Atk", "공격력만큼 피해를 줍니다. (미풍 타격)" },
            { "Sup", "다음 [방열 강화]를 2배 효과로 고정합니다. (팬 가속)" },
        };

    protected override void Start()
    {
        base.Start();
        GraphicOverloadManager.Instance.EnsureEffectsRegistered();
    }

    // ─── 행동 결정 ────────────────────────────────────────────────
    protected override void RollNextAction()
    {
        if (_firstTurn) { NextAction = State.Def; return; } // 초반 1턴: 즉시 공격하지 않음
        if (_boostedNext) { NextAction = State.Def; return; }

        // 방어도가 일정치 이상 누적되면 [미풍 타격] 비중 상승
        int atkChance = (virusData != null && virusData.DefCnt >= DefThresholdForAtkUp) ? 60 : 40;

        int r = Random.Range(0, 100);
        if (r < atkChance)           NextAction = State.Atk; // 미풍 타격
        else if (r < atkChance + 10) NextAction = State.Sup; // 팬 가속 (10%)
        else                         NextAction = State.Def; // 방열 강화 (나머지)
    }

    // ─── 행동 실행 ────────────────────────────────────────────────
    protected override IEnumerator CoRunStateAction(State s)
    {
        _firstTurn = false;
        switch (s)
        {
            case State.Def: yield return CoReinforce();  break;
            case State.Atk: yield return CoGustStrike(); break;
            case State.Sup: yield return CoAccelerate(); break;
            default: yield break;
        }
    }

    // 방열 강화: 방어도 증가 (팬 가속 직후엔 2배)
    private IEnumerator CoReinforce()
    {
        int amount = _boostedNext ? DefGainBoosted : DefGain;
        _boostedNext = false;
        virusData.DefCnt += amount;
        UpdateData();
        yield return CoNudge();
    }

    // 미풍 타격: 공격력만큼 피해
    private IEnumerator CoGustStrike()
    {
        yield return CoCustomAttack(virusData.AtkDmg);
    }

    // 팬 가속: 다음 [방열 강화] 2배 고정
    private IEnumerator CoAccelerate()
    {
        _boostedNext = true;
        yield return CoNudge();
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
        GraphicOverloadManager.Instance.AddOverload(1); // 챕터4 몬스터 공격 시 [그래픽 과부하] +1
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
