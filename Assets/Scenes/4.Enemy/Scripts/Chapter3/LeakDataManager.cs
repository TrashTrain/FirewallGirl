using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 챕터3 전용 기믹 매니저 — [누수] ↔ [누수 데이터 수집] 스택 시스템.
///
/// ● [누수] (디버프, 최대 5)
///   - 몬스터 행동으로 플레이어에게 부여.
///   - 3스택 도달 → 다음 플레이어 턴 카드 사용 불가(1턴).
///   - 5스택 도달 → 다음 플레이어 턴 카드 1장 무작위 봉쇄.
///   - RamLeak 처치 시 전량 초기화.
///
/// ● [누수 데이터 수집] (버프, 챕터 전체 누적)
///   - 백신 카드 사용 시 1:1로 [누수] → [수집] 전환.
///   - 스테이지가 끝나도 유지(챕터 전체). 최대 제한 없음.
///   - 5/10/15/20 도달 시 단계 버프 자동 적용(한 번 적용되면 챕터 클리어까지 유지).
///
/// DontDestroyOnLoad 싱글톤. 챕터3 몬스터가 처음 스폰될 때 Instance 접근으로 자동 부트스트랩된다.
/// 씬에 직접 배치해 아이콘 스프라이트를 지정하면 상태 UI에 전용 아이콘이 표시된다.
/// </summary>
public class LeakDataManager : MonoBehaviour
{
    private static LeakDataManager _instance;
    public static LeakDataManager Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("LeakDataManager");
                _instance = go.AddComponent<LeakDataManager>();
            }
            return _instance;
        }
    }

    // ─── [누수] ────────────────────────────────────────────────────
    public const int MaxLeak = 5;
    private const int BlockThreshold = 3; // 카드 사용 불가 임계
    public int LeakStacks { get; private set; }

    // ─── [누수 데이터 수집] ─────────────────────────────────────────
    public int CollectStacks { get; private set; }

    // 단계 버프 임계값 / 수치
    private const int M1_Attack  = 5;   // 공격력 +2
    private const int M2_Defense = 10;  // 매 턴 방어력 +2
    private const int M3_Cost    = 15;  // 최대 코스트 +1
    private const int M4_Draw    = 20;  // 드로우 +1
    private const int AttackBonus    = 2;
    private const int DefensePerTurn = 2;
    private const int CostBonus      = 1;
    private const int DrawBonus      = 1;

    private bool _m1Applied, _m2Applied, _m3Applied, _m4Applied;

    // 단계 정보 (전용 UI 표시용)
    public static readonly int[] MilestoneThresholds = { M1_Attack, M2_Defense, M3_Cost, M4_Draw };
    public static readonly string[] MilestoneEffects = { "공격력 +2", "매 턴 방어력 +2", "최대 코스트 +1", "드로우 +1" };
    public int MilestoneCount => MilestoneThresholds.Length;

    /// <summary>index(0~3) 단계가 달성(적용)되었는지. 수집이 감소해도 한 번 달성하면 유지된다.</summary>
    public bool IsMilestoneAchieved(int index)
    {
        switch (index)
        {
            case 0:  return _m1Applied;
            case 1:  return _m2Applied;
            case 2:  return _m3Applied;
            case 3:  return _m4Applied;
            default: return false;
        }
    }

    // ─── 카드 차단/봉쇄 예약 ───────────────────────────────────────
    private bool _blockCardUseNextTurn; // 누수 3스택 → 다음 플레이어 턴 카드 사용 불가
    private int _sealCardCountNextTurn;  // 누수 5스택 / 과부하 → 다음 플레이어 턴 봉쇄할 카드 수

    // ─── 상태 UI 효과 ([누수] 디버프만 아이콘으로 표시) ──────────────
    // [수집]은 아이콘 대신 전용 상시 패널(LeakCollectPanelUI)로 표시한다.
    [Header("Status Icons (선택 — 씬 배치 시 지정)")]
    [SerializeField] private Sprite _leakIcon;
    private ActiveEffect _leakEffect;

    private bool _eventsHooked;

    // ─── [수집] 전용 UI 연동 ───────────────────────────────────────
    /// <summary>누수/수집/단계 상태가 바뀔 때 발행. LeakCollectPanelUI가 구독한다.</summary>
    public static event System.Action OnStateChanged;

    private void RaiseChanged() => OnStateChanged?.Invoke();

    // ══════════════════════════════════════════════════════════════
    private void Awake()
    {
        if (_instance != null && _instance != this)
        {
            Destroy(gameObject);
            return;
        }
        _instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnEnable()  => HookEvents();
    private void OnDestroy() => UnhookEvents();

    private void HookEvents()
    {
        if (_eventsHooked) return;
        EnemyTurnManager.OnPlayerTurnEnded   += HandlePlayerTurnEnded;
        EnemyTurnManager.OnPlayerTurnStarted += HandlePlayerTurnStarted;
        PlayerManager.OnHandRefreshed        += HandleHandRefreshed;
        _eventsHooked = true;
    }

    private void UnhookEvents()
    {
        if (!_eventsHooked) return;
        EnemyTurnManager.OnPlayerTurnEnded   -= HandlePlayerTurnEnded;
        EnemyTurnManager.OnPlayerTurnStarted -= HandlePlayerTurnStarted;
        PlayerManager.OnHandRefreshed        -= HandleHandRefreshed;
        _eventsHooked = false;
    }

    // ══════════════════════════════════════════════════════════════
    // 턴 이벤트 핸들러
    // ══════════════════════════════════════════════════════════════

    /// <summary>플레이어 턴 종료(적 행동 전): 이번 턴 사용한 백신 카드 수만큼 누수→수집 전환.</summary>
    private void HandlePlayerTurnEnded()
    {
        if (PlayerManager.instance == null) return;

        int vaccines = PlayerManager.instance.turnVaccineCount;
        if (vaccines > 0 && LeakStacks > 0)
        {
            int converted = Mathf.Min(vaccines, LeakStacks);
            LeakStacks -= converted;
            AddCollect(converted);
            Debug.Log($"[Leak] 백신 {vaccines}장 사용 → 전환 {converted} (누수 {LeakStacks} / 수집 {CollectStacks})");
        }
        PlayerManager.instance.UpdateUI();
    }

    /// <summary>플레이어 턴 시작: 단계 버프(매 턴 방어도/드로우) 적용 + 누수 3스택 카드 차단.</summary>
    private void HandlePlayerTurnStarted()
    {
        if (PlayerManager.instance == null) return;

        // 단계 버프 ②: 매 턴 방어력 +2 (수집 10+)
        if (CollectStacks >= M2_Defense)
            PlayerManager.instance.AddTurnStatDelta(StatType.Defense, DefensePerTurn);

        // 단계 버프 ④: 드로우 +1 (수집 20+) — 전투마다 bonusDrawCount가 리셋되므로 보강
        if (CollectStacks >= M4_Draw && PlayerManager.instance.bonusDrawCount < DrawBonus)
            PlayerManager.instance.bonusDrawCount = DrawBonus;

        // 누수 3스택: 이번 플레이어 턴 카드 사용 불가
        if (_blockCardUseNextTurn)
        {
            _blockCardUseNextTurn = false;
            PlayerManager.instance.SetHandCardsInteractable(false);
            Debug.Log("[Leak] 누수 3스택 — 이번 턴 카드 사용 불가");
        }

        PlayerManager.instance.UpdateUI();
    }

    /// <summary>손패 드로우 완료 직후: 예약된 카드 봉쇄 적용.</summary>
    private void HandleHandRefreshed()
    {
        if (_sealCardCountNextTurn <= 0 || PlayerManager.instance == null) return;

        for (int i = 0; i < _sealCardCountNextTurn; i++)
        {
            PlayerCard card = PlayerManager.instance.GetRandomHandCard();
            if (card != null) card.SetSealed(true);
        }
        Debug.Log($"[Leak] 카드 {_sealCardCountNextTurn}장 봉쇄");
        _sealCardCountNextTurn = 0;
    }

    // ══════════════════════════════════════════════════════════════
    // [누수] 조작
    // ══════════════════════════════════════════════════════════════

    /// <summary>[누수] 스택을 부여한다. (최대 MaxLeak)</summary>
    public void AddLeak(int amount)
    {
        if (amount <= 0) return;

        int before = LeakStacks;
        LeakStacks = Mathf.Clamp(LeakStacks + amount, 0, MaxLeak);

        // 3스택 도달 → 다음 플레이어 턴 카드 사용 불가
        if (before < BlockThreshold && LeakStacks >= BlockThreshold)
            _blockCardUseNextTurn = true;

        // 5스택 도달 → 다음 플레이어 턴 카드 1장 봉쇄
        if (before < MaxLeak && LeakStacks >= MaxLeak)
            _sealCardCountNextTurn += 1;

        RaiseChanged();
        PlayerManager.instance?.UpdateUI();
    }

    /// <summary>RamLeak 처치 시 호출 — [누수] 전량 초기화.</summary>
    public void ResetLeak()
    {
        LeakStacks = 0;
        RaiseChanged();
        PlayerManager.instance?.UpdateUI();
    }

    // ══════════════════════════════════════════════════════════════
    // [누수 데이터 수집] 조작
    // ══════════════════════════════════════════════════════════════

    /// <summary>[수집] 스택을 누적하고 단계 버프를 검사한다. (Fragment 동시처치/Buffer 충전처치 등 보너스)</summary>
    public void AddCollect(int amount)
    {
        if (amount == 0) return;
        CollectStacks = Mathf.Max(0, CollectStacks + amount);
        ApplyMilestones();
        RaiseChanged();
        PlayerManager.instance?.UpdateUI();
    }

    /// <summary>[수집] 스택을 감소시킨다. (Buffer 범람) — 이미 획득한 단계 버프는 유지된다.</summary>
    public void ReduceCollect(int amount)
    {
        if (amount <= 0) return;
        CollectStacks = Mathf.Max(0, CollectStacks - amount);
        RaiseChanged();
        PlayerManager.instance?.UpdateUI();
    }

    /// <summary>단계 버프 자동 적용. 각 단계는 한 번만 적용되며 챕터 클리어까지 유지.</summary>
    private void ApplyMilestones()
    {
        if (PlayerManager.instance == null) return;

        if (!_m1Applied && CollectStacks >= M1_Attack)
        {
            _m1Applied = true;
            PlayerManager.instance.AddPermanentStat(StatType.Attack, AttackBonus);
            Debug.Log($"[Collect] 단계1(수집 {M1_Attack}) — 공격력 +{AttackBonus}");
        }
        if (!_m2Applied && CollectStacks >= M2_Defense)
        {
            _m2Applied = true; // 실제 적용은 매 턴 HandlePlayerTurnStarted에서
            Debug.Log($"[Collect] 단계2(수집 {M2_Defense}) — 매 턴 방어력 +{DefensePerTurn}");
        }
        if (!_m3Applied && CollectStacks >= M3_Cost)
        {
            _m3Applied = true;
            PlayerManager.instance.AddPermanentStat(StatType.Cost, CostBonus);
            Debug.Log($"[Collect] 단계3(수집 {M3_Cost}) — 최대 코스트 +{CostBonus}");
        }
        if (!_m4Applied && CollectStacks >= M4_Draw)
        {
            _m4Applied = true;
            PlayerManager.instance.bonusDrawCount += DrawBonus;
            Debug.Log($"[Collect] 단계4(수집 {M4_Draw}) — 드로우 +{DrawBonus}");
        }
    }

    // ══════════════════════════════════════════════════════════════
    // 카드 봉쇄 예약 (외부 — Buffer 과부하/폭발저지)
    // ══════════════════════════════════════════════════════════════

    /// <summary>다음 플레이어 턴에 카드 count장을 무작위 봉쇄하도록 예약한다. ([과부하] 등)</summary>
    public void SealRandomCardNextTurn(int count = 1)
    {
        if (count > 0) _sealCardCountNextTurn += count;
    }

    // ══════════════════════════════════════════════════════════════
    // 상태 UI 효과 등록 (몬스터 Start에서 호출)
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// [누수] 디버프 상태 효과를 PlayerStatusUI에 등록한다. ([수집]은 전용 패널이 담당)
    /// PlayerManager.InitializeBattleDeck()이 전투마다 효과 목록을 비우므로,
    /// 챕터3 몬스터 Start에서 매 전투 재등록을 보장한다.
    /// </summary>
    public void EnsureEffectsRegistered()
    {
        if (PlayerManager.instance == null) return;

        if (_leakEffect == null)
        {
            _leakEffect = new ActiveEffect(
                _leakIcon, false,
                () => LeakStacks > 0,
                () => $"누수 ({LeakStacks}/{MaxLeak})\n3스택: 카드 사용 불가 / 5스택: 카드 1장 봉쇄"
            );
        }

        bool hasLeak = false;
        foreach (var e in PlayerManager.instance.RegisteredEffects)
            if (e == _leakEffect) { hasLeak = true; break; }
        if (!hasLeak) PlayerManager.instance.RegisterEffect(_leakEffect);

        PlayerManager.instance.UpdateUI();
    }

    // ══════════════════════════════════════════════════════════════
    // 챕터 종료 처리 (통합 지점)
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// 챕터3 종료(보스 클리어 등) 시 호출 — 누수/수집 및 단계 적용 플래그 초기화.
    /// ※ AddPermanentStat으로 적용한 영구 버프(공격력/코스트)는 게임 진행 정책에 따라
    ///    호출 측에서 별도 처리해야 한다. (여기서는 자동 환원하지 않음)
    /// </summary>
    public void ResetChapter()
    {
        LeakStacks = 0;
        CollectStacks = 0;
        _m1Applied = _m2Applied = _m3Applied = _m4Applied = false;
        _blockCardUseNextTurn = false;
        _sealCardCountNextTurn = 0;
        RaiseChanged();
        PlayerManager.instance?.UpdateUI();
    }
}
