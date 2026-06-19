using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 챕터3 일반 몬스터: 누수.leak
/// 매 턴 [누수] 스택을 부여하는 디버프 압박형. [오염 타격] 데미지는 누수 스택만큼 증가한다.
/// 처치 시 [누수]를 전량 초기화. ([수집]은 유지)
/// 스탯(HP5/ATK5/DEF30)·스폰(2마리 1조)은 VirusObjectSO/프리팹/씬에서 지정.
/// </summary>
public class RamLeak : Virus
{
    private const int InjectBase    = 1; // 누수 주입 기본 스택
    private const int InjectCharged = 2; // 누적 강화 후 주입 스택
    private const int EarlyTurns    = 2; // 초반 N턴은 오염 타격 없음

    private int _turnCount = 0;        // 행동 수행 턴 수
    private bool _chargedNext = false; // 누적 강화 → 다음 행동 [누수 주입](2스택) 고정

    protected override Dictionary<string, string> GetActionDescriptions() =>
        new Dictionary<string, string>
        {
            { "Debuf", "[누수]를 부여합니다. (누적 강화 직후엔 2스택)" },
            { "Atk",   "공격력 + 현재 [누수] 스택만큼 피해를 주고 [누수] 1스택을 추가합니다." },
            { "Sup",   "다음 턴 행동을 [누수 주입](2스택)으로 고정합니다." },
        };

    protected override void Start()
    {
        base.Start();
        LeakDataManager.Instance.EnsureEffectsRegistered();
    }

    // ─── 행동 결정 ────────────────────────────────────────────────
    protected override void RollNextAction()
    {
        // 체력 1 이하: [누수 주입]만 사용 (생존 시간 극대화)
        if (virusData != null && virusData.CurHpCnt <= 1)
        {
            NextAction = State.Debuf;
            return;
        }

        // 누적 강화 예약 → [누수 주입] 고정
        if (_chargedNext)
        {
            NextAction = State.Debuf;
            return;
        }

        // 초반 2턴: [누수 주입]/[누적 강화] 위주 (오염 타격 없음)
        if (_turnCount < EarlyTurns)
        {
            NextAction = Random.Range(0, 100) < 70 ? State.Debuf : State.Sup;
            return;
        }

        // 오염 타격 비율: 누수 3스택 이상이면 50%, 아니면 30%
        int leak = LeakDataManager.Instance.LeakStacks;
        int atkChance = leak >= 3 ? 50 : 30;

        int r = Random.Range(0, 100);
        if (r < atkChance)             NextAction = State.Atk;   // 오염 타격
        else if (r < atkChance + 20)   NextAction = State.Sup;   // 누적 강화 (20%)
        else                           NextAction = State.Debuf; // 누수 주입 (나머지)
    }

    // ─── 행동 실행 ────────────────────────────────────────────────
    protected override IEnumerator CoRunStateAction(State s)
    {
        _turnCount++;
        switch (s)
        {
            case State.Debuf: yield return CoInject();      break;
            case State.Atk:   yield return CoContaminate(); break;
            case State.Sup:   yield return CoCharge();      break;
            default: yield break;
        }
    }

    // 누수 주입: [누수] 부여 (누적 강화 시 2스택)
    private IEnumerator CoInject()
    {
        int amount = _chargedNext ? InjectCharged : InjectBase;
        _chargedNext = false;
        LeakDataManager.Instance.AddLeak(amount);
        yield return CoNudge();
    }

    // 오염 타격: (공격력 + 현재 누수 스택) 피해 + 누수 1스택 추가
    private IEnumerator CoContaminate()
    {
        int leak = LeakDataManager.Instance.LeakStacks;
        int dmg = virusData.AtkDmg + leak;
        yield return CoCustomAttack(dmg);
        LeakDataManager.Instance.AddLeak(1);
    }

    // 누적 강화: 다음 행동을 2스택 누수 주입으로 고정
    private IEnumerator CoCharge()
    {
        _chargedNext = true;
        yield return CoNudge();
    }

    // ─── 사망 처리 ────────────────────────────────────────────────
    protected override void OnDeath()
    {
        LeakDataManager.Instance.ResetLeak(); // 처치 시 [누수] 전량 초기화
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
