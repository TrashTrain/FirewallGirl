using System.Collections;
using UnityEngine;

/// <summary>
/// 챕터4(GPU) 전용 기믹 매니저 — [그래픽 과부하] → [프레임 드랍] 스택 시스템.
///
/// ● [그래픽 과부하] (전투 단위 디버프)
///   - 챕터4 일반 몬스터의 공격에 맞을 때마다 +1 (데미지량 무관, 상한 없음).
///   - 해당 턴 긍정조합(백신+패치 / 루트+루트 / 백신×3 / 패치×3) 중 하나 이상 사용 시 -2.
///   - 전투 종료(전멸) 시 남은 스택 전량이 [프레임 드랍]으로 1:1 전환, 0으로 리셋.
///
/// ● [프레임 드랍] (챕터 전체 누적 디버프, 스테이지3 [수집]과 반대 방향 — 쌓일수록 불리)
///   - 초기화 없이 챕터4 클리어까지 누적.
///   - 5/10/15/20 구간마다 화면 프리징/노이즈 연출이 강화된다(실제 FPS 영향 없는 시뮬레이션).
///
/// DontDestroyOnLoad 싱글톤. 챕터4 몬스터가 처음 스폰될 때 Instance 접근으로 자동 부트스트랩된다.
/// </summary>
public class GraphicOverloadManager : MonoBehaviour
{
    private static GraphicOverloadManager _instance;
    public static GraphicOverloadManager Current => _instance;

    public void Restore(int frameDrop)
    {
        OverloadStacks = 0;
        FrameDropStacks = Mathf.Max(0, frameDrop);
        RaiseChanged();
        RefreshPresentation();
    }
    public static GraphicOverloadManager Instance
    {
        get
        {
            if (_instance == null)
            {
                var go = new GameObject("GraphicOverloadManager");
                _instance = go.AddComponent<GraphicOverloadManager>();
            }
            return _instance;
        }
    }

    // ─── [그래픽 과부하] ────────────────────────────────────────────
    private const int ComboReduction = 2;
    public int OverloadStacks { get; private set; }

    // ─── [프레임 드랍] ──────────────────────────────────────────────
    public int FrameDropStacks { get; private set; }

    private const int Tier1 = 5;
    private const int Tier2 = 10;
    private const int Tier3 = 15;
    private const int Tier4 = 20;

    public static readonly int[] MilestoneThresholds = { Tier1, Tier2, Tier3, Tier4 };
    public static readonly string[] MilestoneEffects =
    {
        "화면 프리징 시작", "프리징 빈도/길이 증가", "노이즈 연출 추가", "프리징+노이즈 최대 강도"
    };
    public int MilestoneCount => MilestoneThresholds.Length;

    /// <summary>0(무효과)~4(최대 강도) 단계.</summary>
    public int PresentationTier
    {
        get
        {
            if (FrameDropStacks >= Tier4) return 4;
            if (FrameDropStacks >= Tier3) return 3;
            if (FrameDropStacks >= Tier2) return 2;
            if (FrameDropStacks >= Tier1) return 1;
            return 0;
        }
    }

    /// <summary>index(0~3) 구간에 도달했는지.</summary>
    public bool IsMilestoneAchieved(int index) =>
        index >= 0 && index < MilestoneThresholds.Length && FrameDropStacks >= MilestoneThresholds[index];

    // ─── 상태 UI 효과 ([그래픽 과부하] 디버프 아이콘) ────────────────
    [Header("Status Icon (선택 — 씬 배치 시 지정)")]
    [SerializeField] private Sprite _overloadIcon;
    private ActiveEffect _overloadEffect;

    // ─── 화면 연출 컴포넌트 ─────────────────────────────────────────
    private Canvas _battleCanvas;
    private FreezeFrameEffect _freezeEffect;
    private ScreenNoiseEffect _noiseEffect;
    private Coroutine _presentationCo;

    private const float FreezeDurationBase  = 0.15f;
    private const float FreezeDurationMax   = 0.4f;
    private const float FreezeIntervalTier1 = 6f;
    private const float FreezeIntervalTier4 = 2f;

    private bool _eventsHooked;

    /// <summary>과부하/프레임 드랍 상태가 바뀔 때 발행. FrameDropPanelUI가 구독한다.</summary>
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
        EnemyTurnManager.OnPlayerTurnEnded += HandlePlayerTurnEnded;
        VirusSpawn.OnAllEnemiesDefeated    += HandleBattleEnded;
        _eventsHooked = true;
    }

    private void UnhookEvents()
    {
        if (!_eventsHooked) return;
        EnemyTurnManager.OnPlayerTurnEnded -= HandlePlayerTurnEnded;
        VirusSpawn.OnAllEnemiesDefeated    -= HandleBattleEnded;
        _eventsHooked = false;
    }

    // ══════════════════════════════════════════════════════════════
    // 턴 / 전투 종료 이벤트 핸들러
    // ══════════════════════════════════════════════════════════════

    /// <summary>플레이어 턴 종료: 이번 턴 긍정조합 사용 여부 확인 후 [그래픽 과부하] -2.</summary>
    private void HandlePlayerTurnEnded()
    {
        if (PlayerManager.instance == null || OverloadStacks <= 0) return;

        int v = PlayerManager.instance.turnVaccineCount;
        int p = PlayerManager.instance.turnPatchCount;
        int r = PlayerManager.instance.turnRootCount;

        bool positiveCombo = (v >= 1 && p >= 1) || (r >= 2) || (v >= 3) || (p >= 3);
        if (positiveCombo)
        {
            ReduceOverload(ComboReduction);
            Debug.Log($"[GraphicOverload] 긍정조합 감지 — 과부하 -{ComboReduction} (남음 {OverloadStacks})");
        }
    }

    /// <summary>전투 종료(전멸): 남은 [그래픽 과부하] 전량을 [프레임 드랍]으로 전환.</summary>
    private void HandleBattleEnded()
    {
        if (OverloadStacks <= 0) return;

        FrameDropStacks += OverloadStacks;
        Debug.Log($"[GraphicOverload] 전투 종료 — 과부하 {OverloadStacks} → 프레임 드랍 전환 (누적 {FrameDropStacks})");
        OverloadStacks = 0;
        RaiseChanged();
        RefreshPresentation();
        PlayerManager.instance?.UpdateUI();
    }

    // ══════════════════════════════════════════════════════════════
    // [그래픽 과부하] 조작
    // ══════════════════════════════════════════════════════════════

    /// <summary>챕터4 몬스터의 공격에 맞을 때 호출 — [그래픽 과부하] +amount (데미지량 무관).</summary>
    public void AddOverload(int amount = 1)
    {
        if (amount <= 0) return;
        OverloadStacks += amount;
        RaiseChanged();
        PlayerManager.instance?.UpdateUI();
    }

    private void ReduceOverload(int amount)
    {
        if (amount <= 0) return;
        OverloadStacks = Mathf.Max(0, OverloadStacks - amount);
        RaiseChanged();
        PlayerManager.instance?.UpdateUI();
    }

    // ══════════════════════════════════════════════════════════════
    // 상태 UI 효과 + 화면 연출 등록 (몬스터 Start에서 호출)
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// [그래픽 과부하] 디버프 아이콘 등록 + 화면 프리징/노이즈 연출 컴포넌트 연결.
    /// PlayerManager.InitializeBattleDeck()이 전투마다 효과 목록을 비우므로,
    /// 챕터4 몬스터 Start에서 매 전투 재등록을 보장한다.
    /// </summary>
    public void EnsureEffectsRegistered()
    {
        if (PlayerManager.instance == null) return;

        if (_overloadEffect == null)
        {
            _overloadEffect = new ActiveEffect(
                _overloadIcon, false,
                () => OverloadStacks > 0,
                () => Loc.F($"그래픽 과부하 ({OverloadStacks})\n긍정조합(백신+패치/루트+루트/백신×3/패치×3) 사용 시 -2\n전투 종료 시 [프레임 드랍]으로 전환"), () => OverloadStacks
            );
        }

        bool has = false;
        foreach (var e in PlayerManager.instance.RegisteredEffects)
            if (e == _overloadEffect) { has = true; break; }
        if (!has) PlayerManager.instance.RegisterEffect(_overloadEffect);

        PlayerManager.instance.UpdateUI();

        EnsurePresentationComponents();
        RefreshPresentation();
    }

    // ══════════════════════════════════════════════════════════════
    // 화면 연출 (프리징/노이즈)
    // ══════════════════════════════════════════════════════════════

    private void EnsurePresentationComponents()
    {
        if (_battleCanvas != null && _freezeEffect != null && _noiseEffect != null) return;

        var source = VirusSpawn.instance ? VirusSpawn.instance : FindObjectOfType<VirusSpawn>();
        _battleCanvas = source && source.enemyUIController.Count > 0
            ? source.enemyUIController[0].GetComponentInParent<Canvas>(true)?.rootCanvas
            : FindObjectOfType<Canvas>();
        if (_battleCanvas == null)
        {
            Debug.LogWarning("[GraphicOverload] 배틀 Canvas를 찾을 수 없어 프리징/노이즈 연출을 붙일 수 없습니다.");
            return;
        }

        _freezeEffect = _battleCanvas.GetComponent<FreezeFrameEffect>();
        if (_freezeEffect == null) _freezeEffect = _battleCanvas.gameObject.AddComponent<FreezeFrameEffect>();

        _noiseEffect = _battleCanvas.GetComponent<ScreenNoiseEffect>();
        if (_noiseEffect == null) _noiseEffect = _battleCanvas.gameObject.AddComponent<ScreenNoiseEffect>();
    }

    /// <summary>현재 [프레임 드랍] 구간에 맞춰 프리징 루프/노이즈 on-off를 갱신한다.</summary>
    private void RefreshPresentation()
    {
        if (_freezeEffect == null || _noiseEffect == null) return;

        int tier = PresentationTier;

        if (tier <= 0)
        {
            if (_presentationCo != null) { StopCoroutine(_presentationCo); _presentationCo = null; }
            _noiseEffect.SetActive(false);
            return;
        }

        if (_presentationCo == null)
            _presentationCo = StartCoroutine(CoPresentationLoop());

        bool noiseOn = tier >= 3;
        float intensity = tier >= 4 ? 0.35f : 0.2f;
        _noiseEffect.SetActive(noiseOn, intensity);
    }

    private IEnumerator CoPresentationLoop()
    {
        while (true)
        {
            int tier = PresentationTier;
            if (tier <= 0) { _presentationCo = null; yield break; }

            float t = Mathf.Clamp01((tier - 1) / 3f); // 0(tier1) ~ 1(tier4)
            float interval = Mathf.Lerp(FreezeIntervalTier1, FreezeIntervalTier4, t);
            float duration = Mathf.Lerp(FreezeDurationBase, FreezeDurationMax, t);

            yield return new WaitForSeconds(interval);

            if (_freezeEffect != null) _freezeEffect.TriggerFreeze(duration);
        }
    }

    // ══════════════════════════════════════════════════════════════
    // 챕터 종료 처리
    // ══════════════════════════════════════════════════════════════

    /// <summary>
    /// 챕터4 종료(보스 클리어 등) 시 호출 — [그래픽 과부하]/[프레임 드랍] 초기화.
    /// 초기화 여부/정책은 기획서(Stage4_Monster_Design.md) "미확정 항목" 참고 — 호출 여부는 별도 결정 필요.
    /// </summary>
    public void ResetChapter()
    {
        OverloadStacks = 0;
        FrameDropStacks = 0;
        RaiseChanged();
        RefreshPresentation();
        PlayerManager.instance?.UpdateUI();
    }
}
