using System;
using System.Collections;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

// 여러 턴 동안 유지되는 상태 이상을 관리하기 위한 클래스
[System.Serializable]
public class StatModifier
{
    public StatType statType;
    public int amount;
    public int durationTurns; // 남은 유지 턴 수

    [Header("UI Display")]
    public Sprite statusIcon;
    public bool isBuff = false;
    [System.NonSerialized] public bool fromCard; // 카드가 만든 효과. 전투가 끝나면 사라진다.
    [System.NonSerialized] public bool held; // 상시 방화벽이 쌓아 둔 방어력. 턴이 지나도 줄지 않는다.
    [TextArea]
    public string descriptionText;
}

// 보스 등 외부 소스가 등록하는 지속 효과 — PlayerStatusUI가 순회하며 표시
public class ActiveEffect
{
    public Sprite icon;
    public bool isBuff;
    public Func<bool> isActive;   // 현재 유효한지 판단
    public Func<string> getText;  // 표시 텍스트 (동적)
    public Func<int> getCount;    // 아이콘에 붙일 남은 턴이나 스택 수. 없으면 null

    public ActiveEffect(Sprite icon, bool isBuff, Func<bool> isActive, Func<string> getText, Func<int> getCount = null)
    {
        this.getCount = getCount;
        this.icon = icon;
        this.isBuff = isBuff;
        this.isActive = isActive;
        this.getText = getText;
    }
}

public partial class PlayerManager : MonoBehaviour
{
    /// <summary>효과 적용 버튼 클릭 후 조합 실행 완료 시 발행.</summary>
    public static event Action OnCombinationExecuted;
    /// <summary>플레이어가 턴 종료 버튼을 눌러 공격 시퀀스가 끝나면 발행.</summary>
    public static event Action OnPlayerTurnEnded;
    /// <summary>PreparePlayerTurn에서 모든 드로우가 완료된 직후 발행.</summary>
    public static event Action OnHandRefreshed;
    // Player info
    public int maxHP;
    public int currentHP;
    public int currentCost;
    public int totalCost;
    public int attackPower;
    public int defensePower;

    // GetFinalStat 함수가 업데이트되어 이제 activeModifiers도 반영합니다.
    public int AttackPower => GetFinalStat(StatType.Attack);
    public int DefensePower => GetFinalStat(StatType.Defense);
    /// <summary>화면에 보여 주는 방어력. 카드로 깎이면 0 밑으로도 내려간다. 막는 계산에는 DefensePower를 쓴다.</summary>
    public int ShownDefense => RawStat(StatType.Defense);
    public int MaxHP => GetFinalStat(StatType.Health);
    public int TotalCost => GetFinalStat(StatType.Cost);
    public int Evasion => GetFinalStat(StatType.Evasion);

    private int[] baseStats; // 기본 스탯
    private int[] turnDeltaStats; // 1턴(이번 턴) 임시 스탯

    // [추가] 다중 턴 상태이상 리스트 & 방어도 획득 불가 턴 카운터
    public List<StatModifier> activeModifiers = new List<StatModifier>();
    public int cannotGainDefenseTurns = 0;
    public bool nextEnemyTurnDamageImmune = false; // 활성화 시 다음 적 턴 동안 받는 모든 공격 피해를 무효화 (무적의 방화벽 등)

    // 플레이어가 현재 보유 중인 증강체 리스트
    public List<AugmentBase> activeAugments = new List<AugmentBase>();

    [Header("Turn Card Tracking")]
    public int turnVaccineCount = 0;
    public int TurnCostSpent { get; private set; }
    public int turnPatchCount = 0;
    public int turnRootCount = 0;
    public int turnTotalCardCount = 0;

    [Header("Draw Bonus (오버클럭-과열)")]
    public int bonusDrawCount = 0;

    [Header("Heat Stacks (오버클럭-열기)")]
    public int heatStacks = 0;

    [Header("Debuffs")]
    public int currentDotDamage = 0;

    [Header("Boss Debuffs")]
    public int reducedDrawCount = 0;        // 다음 턴 드로우 감소량 (패킷손실, 보스 공격 후 적용 예정)
    public int appliedDrawReduction = 0;    // 이번 플레이어 턴에 실제 적용된 드로우 감소량 (UI 표시용)
    public float defenseMultiplier = 1.0f;  // 방어도 획득 배율 (3페이즈 0.5, 발악 5.0)
    public bool isDefenseRetained = false;  // 발악 페이즈: 방어도 유지 여부

    [Header("Pending Flash Cards")]
    public List<CardObject> pendingFlashCards = new List<CardObject>(); // 다음 플레이어 턴 지급 예정 임시 카드
    public int pendingFakeCardCount = 0; // 다음 플레이어 턴에 추가할 페이크 카드 수
    public int pendingNextTurnCostPenalty = 0; // 다음 플레이어 턴에만 적용할 예약된 최대 코스트 변동량 (오버클럭 등)
    public int pendingNextTurnCostDiscountPerCard = 0; // 다음 플레이어 턴에만 적용할 예약된 카드별 코스트 할인량 (비용 절감 등)
    public int activeCardCostDiscount = 0; // 이번 플레이어 턴에 실제 적용 중인 카드별 코스트 할인량

    // ─── 효과 레지스트리 ───────────────────────────────────────
    private readonly List<ActiveEffect> _registeredEffects = new List<ActiveEffect>();
    public IReadOnlyList<ActiveEffect> RegisteredEffects => _registeredEffects;

    public void RegisterEffect(ActiveEffect effect) => _registeredEffects.Add(effect);
    public void UnregisterEffect(ActiveEffect effect) => _registeredEffects.Remove(effect);

    // PlayerManager 외부(보스 스크립트 등)에 등록된 조건부 디버프가
    // 강제 재부팅 등으로 정리되었을 때 자체적으로 구독을 해제할 수 있도록 알리는 이벤트
    public event System.Action OnStatusEffectsCleared;

    /// <summary>
    /// 아군에게 적용된 모든 버프/디버프를 제거한다 (강제 재부팅 카드 등에서 사용).
    /// PlayerStatusUI에 표시되는 상태(activeModifiers, cannotGainDefenseTurns,
    /// lagDebuffTurns, currentDotDamage, 등록된 보스 효과)를 모두 정리한다.
    /// </summary>
    public void ClearAllStatusEffects()
    {
        int costBefore = TotalCost;

        activeModifiers.Clear();
        cannotGainDefenseTurns = 0;
        lagDebuffTurns = 0;
        currentDotDamage = 0;
        exposedTurns = 0;
        counter = 0;
        pierce = keepDefense = false;
        _registeredEffects.Clear();

        // Cost 디버프 해제로 늘어난 최대치만큼 현재 코스트도 함께 복원
        int costAfter = TotalCost;
        currentCost = Mathf.Clamp(currentCost + (costAfter - costBefore), 0, costAfter);

        OnStatusEffectsCleared?.Invoke();
    }

    public void RecordCardUsed(CardType type)
    {
        turnTotalCardCount++;
        switch (type)
        {
            case CardType.Vaccine: turnVaccineCount++; battleVaccines++; break;
            case CardType.Patch:   turnPatchCount++;   break;
            case CardType.Root:    turnRootCount++;    break;
        }
    }


    public HealthBar hpBar;
    public PowerUI powerUI;
    public CostUI costUI;
    
    [Header("Deck & Card System")]
    public GameObject cardPrefab;      // 생성할 카드 프리팹
    public Transform handContainer;    // 카드가 배치될 UI 부모 (Horizontal Layout Group 권장)
    
    public List<CardObject> masterDeck = new List<CardObject>(); // 전체 덱
    private List<CardObject> drawPile = new List<CardObject>();   // 뽑을 더미
    [SerializeField]
    private List<PlayerCard> handCards = new List<PlayerCard>();  // 현재 손에 든 카드 객체들

    public static PlayerManager instance;

    private bool _running = false;
    public IReadOnlyList<PlayerCard> Hand => handCards;
    public bool ResolvingTurn => _running;

    /// <summary>true이면 PreparePlayerTurn에서 드로우를 건너뜀. 튜토리얼 전용.</summary>
    [HideInInspector] public bool isTutorialMode = false;

    [Header("Debuff States")]
    public int lagDebuffTurns = 0; // Lag 디버프 유지 턴 수 (0이면 안 걸린 상태)
    public int lagDebuffValue = 1; // 쿨타임을 얼마나 증가시킬 것인가 (기본 1)
    
    [Header("Sequence Queue System")]
    public List<PlayerCard> sequenceQueue = new List<PlayerCard>(); // 사용 대기열 리스트
    public Button executeCombinationBtn; 
    private bool isCombinationUsedThisTurn = false;
    private int previewTotalCost = 0;

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            UnityEngine.SceneManagement.SceneManager.sceneLoaded += DropLostCards;
            if (cardPrefab == null)
                cardPrefab = Resources.Load<GameObject>("Prefabs/NewCard");
            if (handContainer == null)
            {
                CardDeckController cdc = FindObjectOfType<CardDeckController>(true);
                if (cdc != null) handContainer = cdc.transform;
            }
        }
        else
        {
            // 씬에 배치한 시작점을 유지 중인 아이에게 적용한다.
            instance.transform.position = transform.position;
            Destroy(gameObject);
            return;
        }

        int statCount = Enum.GetNames(typeof(StatType)).Length;

        baseStats = new int[statCount];
        turnDeltaStats = new int[statCount];

        baseStats[(int)StatType.Attack] = attackPower;
        baseStats[(int)StatType.Defense] = defensePower;
        baseStats[(int)StatType.Cost] = totalCost;
        baseStats[(int)StatType.Health] = maxHP;
        baseStats[(int)StatType.Evasion] = 0;

        currentHP = baseStats[(int)StatType.Health];
        currentCost = baseStats[(int)StatType.Cost];

        ResetTurnDeltaStats();
        UpdateUI();
    }
    
    // 카드를 담은 채 전투가 끝나면 카드는 사라지고 목록에만 남는다. 새 씬의 UI가 시작하기 전에 지운다.
    private void DropLostCards(UnityEngine.SceneManagement.Scene scene, UnityEngine.SceneManagement.LoadSceneMode mode) =>
        sequenceQueue.RemoveAll(card => !card);

    private void OnDestroy() => UnityEngine.SceneManagement.SceneManager.sceneLoaded -= DropLostCards;

    public void SetSceneReferences(Transform container)
    {
        this.handContainer = container;
        Debug.Log($"[PlayerManager] 새로운 씬의 HandContainer 연결 완료: {container.name}");
    }
    
    // 프리뷰에 카드를 넣거나 빼는 토글 함수
    public void ToggleCardInPreview(PlayerCard card)
    {
        var root = BossRootkitZero.Active;
        if (!card || card.IsSealed || Picking || !GameManager.PlayerTurn || _running ||
            (VirusSpawn.instance && VirusSpawn.instance.VictoryPending)) return;
        if (root && !card.IsInPreview && !root.CanSelect(card)) return;
        if (card.IsInPreview)
        {
            if (root) root.Preview(card);
            // 빼기 (취소)
            sequenceQueue.Remove(card);
            card.SetPreviewState(false);
            GameAudio.Play("card_back");
            Debug.Log($"[미리보기 취소] {card.cardData.cardName} 제거됨");
        }
        else
        {
            // 넣기 (적용)
            if (sequenceQueue.Count >= 3)
            {
                Debug.Log("조합은 최대 3장까지만 가능합니다.");
                GameAudio.Play("denied");
                return;
            }
            if (ComboSpent)
            {
                Debug.Log("이번 턴에는 이미 조합 효과를 사용했습니다.");
                GameAudio.Play("denied");
                return; 
            }

            if (root) root.Preview(card);
            sequenceQueue.Add(card);
            card.SetPreviewState(true);
            GameAudio.Play("card_pick");
            Debug.Log($"[미리보기 등록] {card.cardData.cardName} 추가됨");
        }

        // 큐 변동 시 즉시 UI 업데이트
        UpdateSequenceSummaryUI();
    }
    
    // 즉시발동 특수 카드 처리: 대기열(sequenceQueue)을 거치지 않고 버튼 클릭 즉시 효과를 적용한다.
    public void UseInstantCard(PlayerCard card, ISpecialCardEffect effect)
    {
        if (card == null || card.cardData == null || !card.cardData.Instant || Picking) return;
        if (card.currentCoolTime > 0) return;
        if (card.IsSealed || !GameManager.PlayerTurn || _running ||
            (VirusSpawn.instance && VirusSpawn.instance.VictoryPending)) return;
        var root = BossRootkitZero.Active;
        if (root && !root.CanSelect(card)) return;
        int price = root && root.FreeCost ? 0 : card.cost;
        if (currentCost < price || !CanUseSkill(card)) return;

        currentCost -= price;
        TurnCostSpent += price;
        int defenseBefore = ShownDefense;
        GameAudio.Play("special");
        if (effect != null)
        {
            effect.ApplyEffect(this);
            ApplyLoss(card.cardData.negativeStatType, SpecialLoss(card));
        }
        else UseSkill(card);
        CheckExposed(defenseBefore);

        card.currentCoolTime = card.cardData.coolTime;
        RecordCardUsed(card.cardData.cardType);
        OnCardUsed(card);
        AfterSpecial();
        CheckPick();
        UpdateUI();
    }

    // 각 카드의 배율을 계산하여 반환
    private Dictionary<PlayerCard, float> GetCardMultipliers()
    {
        Dictionary<PlayerCard, float> multipliers = new Dictionary<PlayerCard, float>();
        
        var root = BossRootkitZero.Active;
        int roots = 0, vaccines = 0, patches = 0, others = 0;
        
        // 1. 속성별 개수 카운트
        foreach (var c in sequenceQueue)
        {
            if (root && root.Cards.Infected(c)) continue;
            var type = TypeNow(c);
            if (type == CardType.Root) roots++;
            else if (type == CardType.Vaccine) vaccines++;
            else if (type == CardType.Patch) patches++;
            else others++;
        }

        int otherThanRoot = vaccines + patches + others;

        // 2. 규칙에 따른 배율 결정
        foreach (var c in sequenceQueue)
        {
            if (root && root.Cards.Infected(c))
            {
                multipliers[c] = 1.2f;
                continue;
            }
            CardType t = TypeNow(c);
            float mult = 1.0f;

            if (roots == 1 && otherThanRoot > 0) {
                mult = 1.0f; // 루트 1장 + 타 속성 : 변화 없음
            }
            else if (roots >= 2 && otherThanRoot > 0) {
                mult = (t == CardType.Root) ? 1.5f : 0.5f; // 루트 2장 + 타 속성
            }
            else if (otherThanRoot == 0 && roots > 0) {
                mult = 1.5f; // 루트만 있을 경우
            }
            else if (roots == 0 && vaccines > 0 && patches > 0) {
                mult = 1.5f; // 루트 없이 백신+패치 조합
            }
            else {
                mult = 1.0f; // 그 외 (동일 속성 통일 등)
            }

            multipliers[c] = AugmentRate(mult);
        }

        return multipliers;
    }
    
    /// <summary>카드 한 장이 실제로 바꾸는 수치. 미리보기와 적용이 함께 쓴다.</summary>
    private (int pos, int neg) CardDeltas(PlayerCard card, float mult)
    {
        // 그래픽-붕괴: 긍/부 수치 모두 절반
        if (BossUnrendered.CollapseDebuffActive) mult *= 0.5f;
        var (up, down) = Boost(TypeNow(card), card.posValue, card.negValue);
        int pos = Mathf.RoundToInt(up * mult);
        int neg = Mathf.RoundToInt(down * mult);

        // 권한복구-렌더: 긍정수치 ×1.5, 부정수치 0
        if (BossUnrendered.PermissionRecoveryActive)
        {
            pos = Mathf.RoundToInt(pos * 1.5f);
            neg = 0;
        }

        // 오버클럭-열기: 카드 부정수치를 열기 스택만큼 악화
        if (heatStacks > 0 && neg < 0) neg -= heatStacks;
        return (pos, neg);
    }

    /// <summary>담은 카드의 배율과 적용 전후 능력치를 조합 칸에 보여 준다.</summary>
    public void UpdateSequenceSummaryUI()
    {
        var root = BossRootkitZero.Active;
        var multipliers = GetCardMultipliers();
        var view = new CombinationPreview
        {
            hidden = BossUnrendered.GraphicChangeLevel >= 1,
            used = ComboSpent,
            prompt = PickPrompt()
        };
        // 0 밑으로 내려간 만큼도 이어서 계산해야 실제 적용과 맞는다.
        int atk = RawStat(StatType.Attack), def = RawStat(StatType.Defense), hp = currentHP, cost = currentCost;
        view.attack.before = AttackPower;
        view.defense.before = def;
        view.health.before = hp;
        view.cost.before = cost;
        previewTotalCost = 0;
        int lost = MaxHP - currentHP;
        SkillContext context = ReadSkills();

        var parts = new List<string>();
        var bonus = new SortedDictionary<float, List<string>>();
        foreach (var card in sequenceQueue)
        {
            var type = TypeNow(card);
            string typeName = GetCardTypeNameKorean(type);
            float mult = multipliers[card];
            view.cards.Add(card);
            view.types.Add(type);
            parts.Add(typeName);
            if (!bonus.TryGetValue(mult, out var names)) bonus[mult] = names = new List<string>();
            if (!names.Contains(typeName)) names.Add(typeName);
            if (!root || !root.FreeCost) previewTotalCost += card.cost;

            var (pos, neg) = CardDeltas(card, mult);
            var (gain, loss) = Effect(card, pos, neg, context, def, lost, lostLastTurn);
            Preview(card.cardData.positiveStatType, gain);
            Preview(card.cardData.negativeStatType, loss);
        }
        if (sequenceQueue.Count == 3 && Gain(AugmentSkill.Triple) > 0)
        {
            Preview(StatType.Attack, Gain(AugmentSkill.Triple));
            Preview(StatType.Defense, Loss(AugmentSkill.Triple));
        }
        if (sequenceQueue.Count > 0 && LoopReady)
        {
            previewTotalCost = 0;
            hp = Mathf.Max(1, hp + Loss(AugmentSkill.Loop));
        }
        view.attack.after = Mathf.Max(0, atk);
        view.defense.after = def;
        view.health.after = hp;
        view.cost.after = cost - previewTotalCost;

        // 모두 같은 배율이면 한 번만, 섞이면 속성마다 적는다.
        view.combo = string.Join(" + ", parts);
        if (bonus.Count == 1)
        {
            foreach (var pair in bonus) if (pair.Key != 1f) view.combo += $"  {Rate(pair.Key)}";
        }
        else if (bonus.Count > 1)
        {
            view.combo = "";
            foreach (var pair in bonus) view.combo += $"{string.Join(", ", pair.Value)} {Rate(pair.Key)}   ";
        }
        if (sequenceQueue.Count > 0 && Exposes(view.defense.before, def)) view.combo += $"  <color=#FF8076>{Loc.T("취약")}</color>";
        view.usable = sequenceQueue.Count > 0 && !ComboSpent && !Picking && currentCost >= previewTotalCost;
        if (CombinationPanel.Current) CombinationPanel.Current.Show(view);

        // AddTurnStatDelta와 같은 규칙으로 더한다.
        void Preview(StatType stat, int value)
        {
            if (stat == StatType.Attack) atk += value;
            else if (stat == StatType.Health)
            {
                int before = hp;
                hp = value > 0 ? Capped(hp, value) : value < 0 ? Mathf.Max(1, hp + value) : hp;
                if (hp >= before)
                {
                    lost -= hp - before;
                    return;
                }
                lost += before - hp;
                if (Gain(AugmentSkill.Pain) == 0) return;
                Preview(StatType.Attack, Gain(AugmentSkill.Pain));
                Preview(StatType.Defense, Loss(AugmentSkill.Pain));
            }
            else if (stat == StatType.Cost) cost = Mathf.Max(0, cost + value);
            else if (stat == StatType.Defense && !(value > 0 && cannotGainDefenseTurns > 0))
                def += value > 0 ? Mathf.RoundToInt(value * defenseMultiplier) : value;
        }
        static string Rate(float mult) =>
            Loc.F($"<color={(mult > 1 ? "#6EF0AA" : mult < 1 ? "#FF8076" : "#FFCE54")}>{mult:0.#}배</color>");
    }
    
    /// <summary>대기열의 모든 카드 프리뷰 상태를 해제하고 큐를 비웁니다.</summary>
    public void ClearSequenceQueue()
    {
        BossRootkitZero.Active?.Cards.CancelPreview();
        foreach (var card in sequenceQueue)
            if (card) card.SetPreviewState(false);
        sequenceQueue.Clear();
        UpdateSequenceSummaryUI();
    }

    // '효과 적용' 버튼을 눌렀을 때 1회 한정으로 실제 적용하는 함수
    public void ExecuteCombination()
    {
        if (_running || Picking || !GameManager.PlayerTurn || ComboSpent || sequenceQueue.Count == 0) return;
        var root = BossRootkitZero.Active;
        if (sequenceQueue.Exists(card => !card || card.IsSealed)) return;
        if (root && !sequenceQueue.TrueForAll(root.CanSelect)) return;
        if (currentCost < previewTotalCost) return;

        // 턴당 1회. 실행 취소로 얻은 횟수가 있으면 그만큼 더 쓴다.
        if (isCombinationUsedThisTurn) extraCombos--;
        isCombinationUsedThisTurn = true;
        SkillContext context = ReadSkills();
        int defenseBefore = ShownDefense;
        bool freeCombo = LoopReady;
        int price = previewTotalCost; // 적용하는 동안 미리보기가 다시 계산되므로 지금 값을 쓴다.

        Dictionary<PlayerCard, float> multipliers = GetCardMultipliers();

        // 복사본 리스트를 만들어 순회 (OnCardUsed에서 리스트가 파괴될 수 있으므로)
        List<PlayerCard> cardsToExecute = new List<PlayerCard>(sequenceQueue);
        if (root) root.Combo(cardsToExecute);

        // 페이크 카드가 포함되면 이번 조합 전체 효과 무효화
        bool hasFakeCard = cardsToExecute.Exists(c => c.isFakeCard);
        if (hasFakeCard)
            Debug.Log("[FakeCard] 페이크 카드 감지 — 이번 조합 효과 전부 무효, 공격력·방어도 0");

        foreach (var card in cardsToExecute)
        {
            if (!hasFakeCard && card.cardData != null)
            {
                float mult = multipliers.ContainsKey(card) ? multipliers[card] : 1f;

                var (finalPos, finalNeg) = CardDeltas(card, mult);

                // 실제 스탯과 고유 효과 반영
                ApplyCard(card, finalPos, finalNeg, context);

                var type = TypeNow(card);
                RecordCardUsed(type);
                if (root) root.Cards.Used(card, type == CardType.Patch);
            }

            // 카드 소모 처리 (페이크 포함 모든 카드 제거)
            OnCardUsed(card);
        }

        // 페이크 카드 효과: 현재 공격력·방어도를 델타에서 상쇄 → 최종값 0
        if (hasFakeCard)
        {
            turnDeltaStats[(int)StatType.Attack]  -= AttackPower;
            turnDeltaStats[(int)StatType.Defense] -= DefensePower;
        }

        AfterCombo(cardsToExecute.Count, !hasFakeCard, freeCombo);
        if (!hasFakeCard) CheckExposed(defenseBefore);
        if (!hasFakeCard)
        {
            bool strong = false;
            foreach (float mult in multipliers.Values) strong |= mult >= UltimateCombo;
            ChargeUltimate(cardsToExecute.Count + (strong ? 1 : 0));
        }
        TurnCostSpent += price;
        currentCost -= price;
        sequenceQueue.Clear();
        UpdateSequenceSummaryUI();
        UpdateUI();

        GameAudio.Play(hasFakeCard ? "denied" : "combine");
        OnCombinationExecuted?.Invoke();
        Debug.Log("조합 효과 적용 완료!");
    }

    private void Start()
    {
        // 전투 씬에서는 GameManager가 덱 복원 직후 한 번 초기화한다.
        if (!GameManager.Instance) InitializeBattleDeck();
    }

    public void InitializeBattleDeck()
    {
        ResetSkills();
        // 이전 전투 디버프/상태이상 초기화 (DontDestroyOnLoad로 인해 씬 전환 후에도 유지되는 값들)
        activeModifiers.Clear();
        cannotGainDefenseTurns = 0;
        lagDebuffTurns         = 0;
        currentDotDamage       = 0;
        nextEnemyTurnDamageImmune = false;
        reducedDrawCount       = 0;
        bonusDrawCount         = 0;
        heatStacks             = 0;
        defenseMultiplier      = 1.0f;
        isDefenseRetained      = false;
        pendingFakeCardCount   = 0;
        _registeredEffects.Clear();

        masterDeck.Clear(); // 기존 리스트 초기화

        // 1. CardDatabaseManager에서 확정된 덱 데이터 가져오기
        if (CardDatabaseManager.instance != null)
        {
            List<CardObject> savedDeck = CardDatabaseManager.instance.GetCurrentDeck();

            if (savedDeck != null && savedDeck.Count > 0)
            {
                foreach (CardObject cardData in savedDeck)
                {
                    // [중요] 원본 보호를 위해 복사본(Clone)을 생성하여 마스터 덱에 추가
                    CardObject clonedCard = Instantiate(cardData);
                    clonedCard.name = cardData.cardName; // 이름 깔끔하게 정리
                    masterDeck.Add(clonedCard);
                }
                Debug.Log($"[PlayerManager] DB로부터 {masterDeck.Count}장의 카드를 로드하고 복제 완료했습니다.");
            }
            else
            {
                Debug.LogWarning("저장된 덱이 비어있습니다. CardDatabaseManager를 확인하세요.");
            }
        }
#if UNITY_EDITOR
        else if (GameManager.Instance && TutorialManager.instance == null)
        {
            // 에디터에서 덱 빌딩을 건너뛰고 씬만 실행한 경우에 한한다.
            foreach (var data in Resources.LoadAll<CardObject>("Cards")) masterDeck.Add(Instantiate(data));
            var editorDeck = new GameObject("Editor Battle Deck").AddComponent<CardDatabaseManager>();
            editorDeck.SetCurrentDeck(masterDeck);
        }
#endif
        else
        {
            Debug.LogError("CardDatabaseManager 인스턴스를 찾을 수 없습니다!");
        }
        
        drawPile.Clear();
        drawPile.AddRange(masterDeck);

        Debug.Log($"[InitializeBattleDeck] masterDeck={masterDeck.Count}장, drawPile={drawPile.Count}장");
    }
    
    // 리스트 셔플 (Fisher-Yates 알고리즘)
    private void Shuffle(List<CardObject> list)
    {
        for (int i = list.Count - 1; i > 0; i--)
        {
            int rnd = UnityEngine.Random.Range(0, i + 1);
            CardObject temp = list[i];
            list[i] = list[rnd];
            list[rnd] = temp;
        }
    }

    public int GetBaseStat(StatType type) => baseStats[(int)type];
    public void SetBaseStat(StatType type, int value) => baseStats[(int)type] = value;

    public int[] GetBaseStats()
    {
        int[] copy = new int[baseStats.Length];
        Array.Copy(baseStats, copy, baseStats.Length);
        return copy;
    }

    public void SetBaseStats(int[] stats)
    {
        if (stats == null || stats.Length != baseStats.Length) return;
        Array.Copy(stats, baseStats, baseStats.Length);
    }

    /// <summary>세이브 파일에서 불러온 데이터로 플레이어 스탯을 복원한다.</summary>
    public void RestoreFromSave(PlayerSaveData data)
    {
        if (data == null) return;

        SetBaseStats(data.baseStats);
        loopCount = data.loopCount;
        UltimateCharge = data.ultimateCharge;

        // Inspector 노출 필드 동기화
        maxHP        = baseStats[(int)StatType.Health];
        attackPower  = baseStats[(int)StatType.Attack];
        defensePower = baseStats[(int)StatType.Defense];
        totalCost    = baseStats[(int)StatType.Cost];
        currentCost  = baseStats[(int)StatType.Cost];

        // currentHP 복원 (fullHP 초과 방지). 첫 전투 전에 한 저장에는 체력이 없으므로 가득 채운다.
        currentHP = data.fullHP > 0 ? Mathf.Clamp(data.currentHP, 0, data.fullHP) : maxHP;

        // 턴 임시 스탯·디버프 초기화
        ResetTurnDeltaStats();
        activeModifiers.Clear();
        cannotGainDefenseTurns = 0;
        lagDebuffTurns         = 0;
        currentDotDamage       = 0;
        nextEnemyTurnDamageImmune = false;

        UpdateUI();
    }

    /// <summary>저장된 증강체 ID 목록으로 activeAugments를 재구성한다. OnEquip은 재호출하지 않는다.</summary>
    public void RestoreAugments(List<string> augmentIds, List<string> texts)
    {
        activeAugments.Clear();
        activeAugments.AddRange(LoadAugments(augmentIds, texts));
    }

    /// <summary>저장된 ID와 설명으로 증강체 복사본을 만든다.</summary>
    public static List<AugmentBase> LoadAugments(List<string> augmentIds, List<string> texts)
    {
        var loaded = new List<AugmentBase>();
        if (augmentIds == null) return loaded;

        for (int i = 0; i < augmentIds.Count; i++)
        {
            string augId = augmentIds[i];
            AugmentBase original = Resources.Load<AugmentBase>("Augments/" + augId.Replace("(Clone)", "").Trim());
            if (original == null)
            {
                Debug.LogWarning($"[PlayerManager] 알 수 없는 증강체 ID: {augId} — 스킵");
                continue;
            }
            AugmentBase clone = Instantiate(original);
            clone.name = original.name;
            // 예전 저장에는 설명이 없다.
            if (texts != null && i < texts.Count && !string.IsNullOrEmpty(texts[i])) clone.description = texts[i];
            loaded.Add(clone);
        }
        return loaded;
    }

    public int GetFinalStat(StatType type) => Mathf.Max(0, RawStat(type));

    private int RawStat(StatType type)
    {
        int idx = (int)type;
        int multiTurnBonus = 0;

        // [추가] 유지 중인 다중 턴 버프/디버프를 모두 합산합니다.
        foreach (var mod in activeModifiers)
        {
            if (mod.statType == type) multiTurnBonus += mod.amount;
        }

        int chapterBonus = LeakDataManager.Current && ChapterManager.instance.CurrentChapterId == 3
            ? LeakDataManager.Current.StatBonus(type) : 0;
        return baseStats[idx] + turnDeltaStats[idx] + multiTurnBonus + chapterBonus;
    }

    // [추가] 외부(ErrorVirus 등)에서 다중 턴 디버프를 걸 때 사용합니다.
    public void AddMultiTurnStat(StatType type, int amount, int duration, string descriptionText)
    {
        activeModifiers.Add(new StatModifier { statType = type, amount = amount, durationTurns = duration, descriptionText = descriptionText });
        UpdateUI();
    }

    // 다음 플레이어 턴에만 적용되는 코스트 변동을 예약한다. PreparePlayerTurn()에서 소비된다.
    public void AddPendingNextTurnCostModifier(int amount)
    {
        pendingNextTurnCostPenalty += amount;
    }

    // 다음 플레이어 턴에만 적용되는 카드별 코스트 할인을 예약한다. PreparePlayerTurn()에서 소비된다.
    public void AddPendingNextTurnCostDiscount(int amount)
    {
        pendingNextTurnCostDiscountPerCard += amount;
    }

    // 이번 턴 활성화된 카드별 코스트 할인을 반영한 실제 코스트를 계산한다.
    public int GetEffectiveCardCost(int baseCost)
    {
        return Mathf.Max(0, baseCost - activeCardCostDiscount);
    }

    // [추가] 턴 종료/시작 시 호출하여 디버프 지속 시간을 깎습니다.
    public void OnTurnEndProcess()
    {
        isCombinationUsedThisTurn = false;
        ClearSequenceQueue();
        
        // 방어 불가 턴 감소
        if (cannotGainDefenseTurns > 0) cannotGainDefenseTurns--;

        // 💡 [추가] 쿨타임 증가(Lag) 디버프 턴 감소
        if (lagDebuffTurns > 0) lagDebuffTurns--;

        if (exposedTurns > 0) exposedTurns--;

        // 이번 턴 적용된 드로우 감소 초기화 (플레이어 턴 종료 시)
        appliedDrawReduction = 0;

        // 비용 절감 등으로 부여된 카드별 코스트 할인은 해당 턴이 끝나면 원상복구
        activeCardCostDiscount = 0;

        // 무적의 방화벽 등으로 부여된 피해 무효화는 적 턴 공격이 모두 끝나면 해제
        nextEnemyTurnDamageImmune = false;

        // 역순으로 순회하며 기간이 다 된 디버프 제거
        for (int i = activeModifiers.Count - 1; i >= 0; i--)
        {
            if (activeModifiers[i].held) continue; // 상시 방화벽
            activeModifiers[i].durationTurns--;
            if (activeModifiers[i].durationTurns <= 0)
            {
                activeModifiers.RemoveAt(i);
            }
        }
        EndSkillTurn();
        
        // 활성화된 모든 카드의 쿨타임 1씩 감소
        PlayerCard[] activeCards = FindObjectsOfType<PlayerCard>();
        if (lagDebuffTurns <= 0)
        {
            foreach (PlayerCard card in activeCards)
            {
                card.DecreaseCooldown();
            }
        }
        ResetTurnDeltaStats();
        UpdateUI();
    }

    public void ResetTurnDeltaStats()
    {
        int defIndex = (int)StatType.Defense;
        for (int i = 0; i < turnDeltaStats.Length; i++)
        {
            if (i == defIndex && isDefenseRetained) continue;
            turnDeltaStats[i] = 0;
        }
    }

    // 플레이어 카드의 스탯 임시 적용
    public void AddTurnStatDelta(StatType stat, int value)
    {
        switch (stat)
        {
            case StatType.Attack:
                turnDeltaStats[(int)stat] += value;
                break;

            case StatType.Defense:
                if (value > 0 && cannotGainDefenseTurns > 0)
                {
                    Debug.Log("방어력 획득 불가 상태로 인해 방어도 증가가 차단되었습니다.");
                    break;
                }
                if (value > 0 && defenseMultiplier != 1.0f)
                    value = Mathf.RoundToInt(value * defenseMultiplier);
                turnDeltaStats[(int)stat] += value;
                break;

            case StatType.Health:
                if (value > 0) currentHP = Capped(currentHP, value);
                else
                {
                    currentHP = Mathf.Max(1, currentHP + value);
                    if (value < 0) PlayHitMotion();
                }
                break;

            case StatType.Cost:
                turnDeltaStats[(int)stat] += value;
                currentCost = Mathf.Max(0, currentCost + value);
                break;

            case StatType.Evasion:
                break;
        }

        UpdateUI();
    }

    public void ApplyCardStats(UpDownMgr.GenerateCard pos, UpDownMgr.GenerateCard neg)
    {
        ModifyStat(pos.stat, pos.valueAmount);
        ModifyStat(neg.stat, -neg.valueAmount);
        UpdateUI();
    }

    private void ModifyStat(StatType stat, int amount)
    {
        switch (stat)
        {
            case StatType.Attack:
                baseStats[(int)stat] = Mathf.Max(0, baseStats[(int)stat] += amount);
                break;

            case StatType.Defense:
                // [수정] 영구 스탯 변경 시에도 방어력 획득 불가 플래그를 체크합니다.
                if (amount > 0 && cannotGainDefenseTurns > 0)
                {
                    Debug.Log("방어력 획득 불가 상태입니다.");
                    break;
                }
                baseStats[(int)stat] = Mathf.Max(0, baseStats[(int)stat] += amount);
                break;

            case StatType.Health:
                if (amount > 0) currentHP = Capped(currentHP, amount);
                else
                {
                    currentHP = Mathf.Max(0, currentHP + amount);
                    if (amount < 0) PlayHitMotion();
                }
                break;

            case StatType.Cost:
                baseStats[(int)stat] = Mathf.Max(0, baseStats[(int)stat] + amount);
                currentCost = Mathf.Max(0, currentCost + amount);
                break;

            case StatType.Evasion:
                break;
        }
    }

    // 카드 사용 즉시 무적 상태를 활성화한다. 곧이어 벌어지는 다음 적 턴의 공격 전체를 무효화하며, OnTurnEndProcess()에서 자동 해제된다.
    public void ActivateNextEnemyTurnDamageImmunity()
    {
        nextEnemyTurnDamageImmune = true;
    }

    public void TakeDamage(int damage)
    {
        if (nextEnemyTurnDamageImmune)
        {
            Debug.Log("[PlayerManager] 무적의 방화벽: 공격 피해 무효화");
            return;
        }

        if (acting) damage = Mathf.Max(0, damage - acting.Weaken); // 포트 차단
        damage = Exposed(damage);

        // int finalDamage = Mathf.Max(0, damage - DefensePower);
        // currentHP = Mathf.Max(0, currentHP - finalDamage);
        //
        // Debug.Log($"받은 데미지: {finalDamage}, 남은 체력: {currentHP}");
        //
        // UpdateUI();
        //
        // if (currentHP <= 0)
        // {
        //     // GameManager.Instance.GameOver(); 
        // }
        
        // 1. 현재 총 방어력 가져오기
        int currentDef = DefensePower;
        
        // 2. 방어력으로 막을 수 있는 데미지와 실제 체력에 들어갈 데미지 계산
        int blockedDamage = Mathf.Min(damage, currentDef);
        int finalDamage = damage - blockedDamage;

        // 3. 방어력 차감 (새로 추가한 ConsumeDefense 로직 호출)
        if (blockedDamage > 0)
        {
            ConsumeDefense(blockedDamage);
            if (acting)
            {
                blocked += blockedDamage;
                blockedHits++;
            }
        }

        // 4. 남은 데미지만큼 체력 차감
        Hurt(finalDamage);
        if (finalDamage > 0) PlayHitMotion();

        Debug.Log($"적 공격: {damage} / 방어됨: {blockedDamage} / 실제 받은 데미지: {finalDamage} / 남은 체력: {currentHP}");

        UpdateUI();

        if (currentHP <= 0)
        {
            GameManager.Instance.GameOver(); 
        }
    }
    
    private void ConsumeDefense(int amount)
    {
        int defIndex = (int)StatType.Defense;

        // 1순위: 이번 턴 임시 방어도 (turnDeltaStats) 먼저 소모
        if (turnDeltaStats[defIndex] > 0)
        {
            int consume = Mathf.Min(amount, turnDeltaStats[defIndex]);
            turnDeltaStats[defIndex] -= consume;
            amount -= consume;
        }

        if (amount <= 0) return;

        // 2순위: 다중 턴 유지 방어도 버프 (activeModifiers) 소모
        for (int i = 0; i < activeModifiers.Count; i++)
        {
            if (activeModifiers[i].statType == StatType.Defense && activeModifiers[i].amount > 0)
            {
                int consume = Mathf.Min(amount, activeModifiers[i].amount);
                activeModifiers[i].amount -= consume;
                amount -= consume;

                if (amount <= 0) return;
            }
        }

        // 3순위: 영구 기본 방어도 (baseStats) 소모
        if (baseStats[defIndex] > 0)
        {
            int consume = Mathf.Min(amount, baseStats[defIndex]);
            baseStats[defIndex] -= consume;
            amount -= consume;
        }
    }
    
    public void PreparePlayerTurn()
    {
        Debug.Log("턴 준비!");
        isCombinationUsedThisTurn = false;
        sequenceQueue.Clear();
        UpdateSequenceSummaryUI();

        var root = BossRootkitZero.Active;
        TurnCostSpent = 0;
        turnVaccineCount = 0;
        turnPatchCount = 0;
        turnRootCount = 0;
        turnTotalCardCount = 0;

        ClearHand(root ? root.Cards : null, true);
        BeginAugmentTurn();
        int reserved = handCards.FindAll(card => card.Reserved).Count, extraDraw = TakePendingDraw();
        Shuffle(drawPile);

        appliedDrawReduction = root ? root.Cards.Count : reducedDrawCount;
        int chapterDraw = LeakDataManager.Current && ChapterManager.instance.CurrentChapterId == 3
            ? LeakDataManager.Current.ExtraDraw : 0;
        int drawCount = (root ? Mathf.Max(0, 3 - handCards.Count + reserved) : Mathf.Max(1, 3 - reducedDrawCount + bonusDrawCount + chapterDraw)) + extraDraw;
        reducedDrawCount = 0;

        // 발악 페이즈 등에서 예약된 임시 카드를 ClearHand 이후 지급
        foreach (var flashCard in pendingFlashCards)
            DrawFlashCard(flashCard);
        pendingFlashCards.Clear();

        // 그래픽-시스템 페이크: 페이크 카드 지급
        for (int i = 0; i < pendingFakeCardCount; i++)
            DrawFakeCard();
        pendingFakeCardCount = 0;

        // 카드 효과로 예약된 다음 턴 한정 코스트 변동 적용 (예: 오버클럭)
        if (pendingNextTurnCostPenalty != 0)
        {
            AddMultiTurnStat(StatType.Cost, pendingNextTurnCostPenalty, 1, Loc.T("오버클럭: 이번 턴 최대 코스트 감소"));
            pendingNextTurnCostPenalty = 0;
        }

        PayUltimate();

        // 카드 효과로 예약된 다음 턴 한정 카드별 코스트 할인 적용 (예: 비용 절감)
        if (pendingNextTurnCostDiscountPerCard != 0)
        {
            activeCardCostDiscount = pendingNextTurnCostDiscountPerCard;
            pendingNextTurnCostDiscountPerCard = 0;
        }

        foreach (var card in handCards) if (card.Reserved) card.EndReserve();
        DrawCards(drawCount);
        CarryCost();

        // 턴 시작 시 코스트를 최대치로 리필 (전멸 승리로 적 턴을 거치지 않고 다음 전투가 시작되는 경우 포함)
        currentCost = TotalCost;

        UpdateUI();
        OnHandRefreshed?.Invoke();
    }

    /// <summary>튜토리얼 전용: drawPile과 무관하게 지정 카드를 손에 올림.</summary>
    public void DrawTutorialHand(List<CardObject> specificCards)
    {
        ClearHand();
        foreach (CardObject cardData in specificCards)
        {
            if (cardData == null) continue;
            GameObject cardObj = Instantiate(cardPrefab, handContainer);
            PlayerCard pCard = cardObj.GetComponent<PlayerCard>();
            if (pCard != null)
            {
                pCard.SetCardData(cardData);
                handCards.Add(pCard);
            }
        }
        if (CardDeckController.instance != null)
        {
            CardDeckController.instance.RefreshHandLayout(handCards);
            CardDeckController.instance.UpdateDeckUI(drawPile.Count, 0);
        }
    }

    public void StartPlayerTurn()
    {
        if (VirusSpawn.instance && VirusSpawn.instance.VictoryPending) return;
        if (BossRootkitZero.Active && !BossRootkitZero.Active.CanEndTurn) return;
        if (_running) return;
        if (!GameManager.PlayerTurn) return;

        ClearSequenceQueue();
        UpdateUI();
        GameAudio.Play("turn");

        StartCoroutine(CoPlayerTurnSequence());
    }
    
    public void DrawCards(int count)
    {
        Debug.Log($"[DrawCards] 요청={count}, drawPile={drawPile.Count}, handContainer={(handContainer != null ? handContainer.name : "NULL")}, cardPrefab={(cardPrefab != null ? "OK" : "NULL")}");
        for (int i = 0; i < count; i++)
        {
            // 뽑을 카드가 없으면 버린 더미를 다시 섞음
            if (drawPile.Count == 0) break;
            if (i == 0) GameAudio.Play("card_draw");

            // 카드 생성 및 데이터 할당
            CardObject data = drawPile[0];
            drawPile.RemoveAt(0);

            GameObject cardObj = Instantiate(cardPrefab, handContainer);
            PlayerCard pCard = cardObj.GetComponent<PlayerCard>();
            
            if (pCard != null)
            {
                pCard.SetCardData(data); // 데이터 주입 함수 필요
                handCards.Add(pCard);
            }
        }
        
        if (CardDeckController.instance != null)
        {
            CardDeckController.instance.RefreshHandLayout(handCards);
            CardDeckController.instance.UpdateDeckUI(drawPile.Count, 0); // 버린 더미는 없으므로 0
        }
    }

    /// <summary>손패 카드 전체의 사용 버튼 활성/비활성. false 시 조합 실행 버튼도 함께 차단.</summary>
    public void SetHandCardsInteractable(bool interactable)
    {
        foreach (PlayerCard card in handCards)
        {
            if (card != null)
                card.SetHoverUseBtnInteractable(interactable);
        }
        if (!interactable && executeCombinationBtn != null)
            executeCombinationBtn.interactable = false;
    }

    public void OnCardUsed(PlayerCard card)
    {
        if (handCards.Contains(card))
        {
            if (!card.isTemporary)
                drawPile.Add(card.cardData);

            handCards.Remove(card);
            Destroy(card.gameObject);

            if (CardDeckController.instance != null)
            {
                CardDeckController.instance.RefreshHandLayout(handCards);
                CardDeckController.instance.UpdateDeckUI(drawPile.Count, 0);
            }
        }
    }

    private void ClearHand(RootkitHand retained = null, bool keepReserved = false, bool keepCombo = false)
    {
        for (int i = handCards.Count - 1; i >= 0; i--)
        {
            if (handCards[i] != null)
            {
                if (Keep(handCards[i]))
                {
                    handCards[i].SetPreviewState(keepCombo && sequenceQueue.Contains(handCards[i]));
                    continue;
                }
                if (!handCards[i].isTemporary)
                    drawPile.Add(handCards[i].cardData);
                Destroy(handCards[i].gameObject);
            }
        }
        handCards.RemoveAll(card => !card || !Keep(card));
        // 버린 카드가 조합 칸에 남으면 적용도 취소도 할 수 없다.
        sequenceQueue.RemoveAll(card => !handCards.Contains(card));

        bool Keep(PlayerCard card) => keepReserved && card.Reserved || keepCombo && sequenceQueue.Contains(card) ||
            retained != null && retained.Keep(card);

        if (CardDeckController.instance != null)
        {
            CardDeckController.instance.RefreshHandLayout(handCards);
        }
    }

    // 조합 칸에 담지 않은 손의 카드를 버리고 drawPile을 섞은 뒤 지정된 수만큼 새로 뽑는다. (긴급 정리 등 즉시발동 카드용)
    public void DiscardHandAndRedraw(int count)
    {
        ClearHand(keepCombo: true);
        Shuffle(drawPile);
        DrawCards(count);
    }

    // 보스 발악 페이즈 전용: 임시 카드를 손에 직접 추가 (덱에 들어가지 않음)
    public void DrawFlashCard(CardObject cardData)
    {
        if (cardData == null || cardPrefab == null || handContainer == null) return;

        GameObject cardObj = Instantiate(cardPrefab, handContainer);
        PlayerCard pCard = cardObj.GetComponent<PlayerCard>();
        if (pCard == null) return;

        pCard.isTemporary = true;
        pCard.SetCardData(cardData);
        handCards.Add(pCard);

        if (CardDeckController.instance != null)
            CardDeckController.instance.RefreshHandLayout(handCards);
    }

    private static CardObject _fakeCardData;

    private static CardObject GetOrCreateFakeCardData()
    {
        if (_fakeCardData != null) return _fakeCardData;
        _fakeCardData = ScriptableObject.CreateInstance<CardObject>();
        _fakeCardData.cardName    = "???";
        _fakeCardData.cardNameEng = "???";
        _fakeCardData.cost        = 0;
        _fakeCardData.summaryDescription = "???";
        _fakeCardData.description        = "???";
        return _fakeCardData;
    }

    private void DrawFakeCard()
    {
        if (cardPrefab == null || handContainer == null) return;

        GameObject cardObj = Instantiate(cardPrefab, handContainer);
        PlayerCard pCard = cardObj.GetComponent<PlayerCard>();
        if (pCard == null) { Destroy(cardObj); return; }

        pCard.isTemporary = true;
        pCard.SetCardData(GetOrCreateFakeCardData());
        pCard.SetAsFakeCard();
        handCards.Add(pCard);

        if (CardDeckController.instance != null)
            CardDeckController.instance.RefreshHandLayout(handCards);
    }

    private IEnumerator CoPlayerTurnSequence()
    {
        Debug.Log("플레이어 턴 시작");
        _running = true;

        // 블루스크린 예고/활성 중: 플레이어 공격 불가
        if (!BossUnrendered.BluescreenAttackBlocked)
        {
            int remainingDamage = AttackPower;
            if (BossRootkitZero.Active && BossRootkitZero.Active.FlashActive) remainingDamage *= 2;

            Virus[] enemies = AttackOrder();

            for (int i = 0; i < enemies.Length; i++)
            {
                if (remainingDamage <= 0) break;

                Virus enemy = enemies[i];
                if (enemy == null) continue;
                if (enemy.virusData.CurHpCnt <= 0) continue;

                // 턴 시작 때 진행 중인 페이크 돌진이 끝난 자리에 조준한다.
                while (enemy && enemy.AttackHome.HasValue) yield return null;
                if (!enemy || enemy.virusData.CurHpCnt <= 0) continue;
                yield return CoShoot();
                // 발사하는 동안 사라진 적은 건너뛴다.
                if (enemy == null) continue;
                int before = enemy.virusData.CurHpCnt;
                Vector3 target = enemy.transform.TransformPoint(enemy.ShotAnchor);
                remainingDamage = pierce ? enemy.ApplyPiercing(remainingDamage) : enemy.ApplyDamage(remainingDamage);
                bool blocked = enemy && enemy.virusData.CurHpCnt >= before;
                if (TryGetComponent(out SpriteRenderer body))
                    CombatImpact.Shot(body, transform.TransformPoint(.65f, 0f, 0f), target, blocked, shotEffects);
                if (enemy && !blocked) enemy.PlayHitMotion();
                if (BossRootkitZero.Active && BossRootkitZero.Active.Finished) break;
            }
        }
        else
        {
            Debug.Log("[PlayerManager] 블루스크린 차단 — 플레이어 공격 스킵");
        }

        pierce = false;

        // 사용하지 않은 페이크 카드 제거
        for (int i = handCards.Count - 1; i >= 0; i--)
        {
            if (handCards[i] != null && handCards[i].isFakeCard)
            {
                Destroy(handCards[i].gameObject);
                handCards.RemoveAt(i);
            }
        }
        if (CardDeckController.instance != null)
            CardDeckController.instance.RefreshHandLayout(handCards);

        // 사격은 피해 시점에 제어를 돌려준다. 마지막 반동과 복귀까지 입력을 잠근다.
        while (Time.time < _shotEndTime) yield return null;
        _running = false;
        GameManager.PlayerTurn = false;
        OnPlayerTurnEnded?.Invoke();

        Debug.Log("플레이어 턴 종료");
    }

    [SerializeField] private AiShotEffects shotEffects;
    private static readonly int ShotState = Animator.StringToHash("Base Layer.Attack");
    private static readonly int HitState = Animator.StringToHash("Base Layer.Hit");
    private const float ShotLength = .55f;
    private const float ShotImpact = .2f; // Ai_Pulse_05에서 탄선과 피해를 함께 처리한다.
    private float _shotEndTime;

    /// <summary>제자리에서 조준하고 발사 순간까지 기다린다. 반동과 대기 복귀는 컨트롤러가 이어서 재생한다.</summary>
    private IEnumerator CoShoot()
    {
        // 적이 여럿이면 앞선 사격의 반동이 끝난 뒤 다음 적을 조준한다.
        while (Time.time < _shotEndTime) yield return null;

        _shotEndTime = Time.time + ShotLength;
        PlayMotion(ShotState);
        // Animator와 같은 시간 간격을 누적한다. 긴 전투에서도 절대 시각의 반올림으로 한 틱 늦어지지 않는다.
        for (float t = 0f; t < ShotImpact; t += Time.deltaTime) yield return null;
    }

    /// <summary>체력이 줄었을 때 움츠리는 모션을 재생한다. 조준 중에는 발사할 때까지 사격 모션을 유지한다.</summary>
    public void PlayHitMotion()
    {
        if (Time.time >= _shotEndTime - ShotLength + ShotImpact) PlayMotion(HitState);
    }

    private void PlayMotion(int state)
    {
        if (TryGetComponent(out Animator animator) && animator.isActiveAndEnabled
            && animator.runtimeAnimatorController && animator.HasState(0, state))
            animator.Play(state, 0, 0f);
    }

    public void UpdateUI()
    {
        if (hpBar != null) hpBar.UpdateHPBar(currentHP, MaxHP);
        // 2페이즈~: 플레이어 체력 수치 가리기
        if (BossUnrendered.PlayerHPHiddenActive && hpBar?.hpText != null)
            hpBar.hpText.text = "???";
        if (powerUI != null) powerUI.UpdateAttackPowerUI(AttackPower);
        if (powerUI != null) powerUI.UpdateDefensePowerUI(ShownDefense);
        if (costUI != null) costUI.UpdateCostUI(currentCost, TotalCost);

        // 💡 [추가] 턴 종료/시작 등으로 스탯 변경이 끝난 후 상태 아이콘을 1번만 갱신합니다.
        if (PlayerStatusUI.instance != null) PlayerStatusUI.instance.RefreshStatusUI();
        // 조합 칸의 적용 전 수치도 함께 맞춘다. 보스가 수치를 가렸을 때 실제 값이 남지 않게 한다.
        UpdateSequenceSummaryUI();
    }

    public void RefreshHandVisuals()
    {
        if (CardDeckController.instance == null) return;
        foreach (var card in handCards)
            if (card != null && !card.isFakeCard)
                CardDeckController.instance.UpdateCardVisuals(card.gameObject, card.cardData);
    }

    public PlayerCard GetRandomHandCard()
    {
        if (handCards.Count == 0) return null;
        return handCards[Random.Range(0, handCards.Count)];
    }
    
    // 1. 증강체를 새로 획득했을 때 호출할 함수
    public void AcquireAugment(AugmentBase newAugment)
    {
        activeAugments.Add(newAugment);
        Debug.Log($"증강체 획득 완료: {newAugment.augmentName}");

        // 획득 즉시 발동해야 하는 효과(OnEquip) 처리
        BattleContext context = new BattleContext 
        {
            player = this,
            // 주의: 실제 게임 덱을 관리하는 리스트를 넘겨야 합니다.
            cards = new List<PlayerCard>(FindObjectsOfType<PlayerCard>()), 
            viruses = null 
        };
        
        newAugment.OnEquip(context);
    }
    
    // 2. 전투 시작 시 호출할 함수 (GameManager 등에서 호출)
    public void TriggerBattleStart(List<PlayerCard> currentHand, List<Virus> currentMonsters)
    {
        BattleContext context = new BattleContext 
        {
            player = this,
            cards = currentHand,
            viruses = currentMonsters
        };

        foreach (var augment in activeAugments)
        {
            augment.OnBattleStart(context);
        }
    }
    
    // 3. 몬스터 처치 시 호출할 함수 (Virus 스크립트에서 호출)
    public void TriggerVirusKilled(Virus killedVirus)
    {
        RunRecord.Current.kills++;
        ChargeUltimate(1);
        GameAudio.Play("kill");
        BattleContext context = new BattleContext 
        {
            player = this,
            cards = null, // 처치 시점엔 카드가 필요 없을 수 있음
            viruses = new List<Virus> { killedVirus } 
        };

        foreach (var augment in activeAugments)
        {
            augment.OnVirusKilled(context);
        }
    }

    /// <summary>
    /// 튜토리얼 종료 후 실제 런 시작 전 플레이어 상태를 Inspector 초기값으로 되돌린다.
    /// </summary>
    public void ResetForNewRun()
    {
        baseStats[(int)StatType.Attack]  = attackPower;
        baseStats[(int)StatType.Defense] = defensePower;
        baseStats[(int)StatType.Cost]    = totalCost;
        baseStats[(int)StatType.Health]  = maxHP;
        baseStats[(int)StatType.Evasion] = 0;

        currentHP   = baseStats[(int)StatType.Health];
        currentCost = baseStats[(int)StatType.Cost];

        ResetTurnDeltaStats();

        ResetSkills();
        ResetUltimate();
        loopCount = 0;
        RunRecord.Reset();
        activeAugments.Clear();
        activeModifiers.Clear();
        cannotGainDefenseTurns = 0;
        lagDebuffTurns         = 0;
        currentDotDamage       = 0;
        nextEnemyTurnDamageImmune = false;

        masterDeck.Clear();
        drawPile.Clear();
        handCards.Clear();
        sequenceQueue.Clear();
        isCombinationUsedThisTurn = false;
    }

    public void AddCardToDeck(CardObject originalCardData)
    {
        CardObject clonedCard = Instantiate(originalCardData);
        clonedCard.name = originalCardData.cardName; 
        masterDeck.Add(clonedCard);
    }
    
    // ✅ 외부(증강체 등)에서 플레이어의 영구 스탯을 올리고 내릴 때 사용하는 함수
    public void AddPermanentStat(StatType type, int amount)
    {
        // 1. baseStats 배열에 적용 
        int index = (int)type;
        if (baseStats != null && index >= 0 && index < baseStats.Length)
        {
            baseStats[index] += amount;
        }

        // 2. Inspector에 노출된 기본 변수들도 함께 동기화
        switch (type)
        {
            case StatType.Attack:
                attackPower = Mathf.Max(0, attackPower + amount);
                break;
            case StatType.Defense:
                defensePower = Mathf.Max(0, defensePower + amount);
                break;
            case StatType.Health:
                maxHP = Mathf.Max(1, maxHP + amount); // 최대 체력은 1 밑으로 내려가지 않음
                currentHP = Mathf.Clamp(currentHP + amount, 1, maxHP); // 최대 체력이 깎이면 현재 체력도 동기화
                break;
            case StatType.Cost:
                totalCost = Mathf.Max(0, totalCost + amount);
                currentCost = Mathf.Clamp(currentCost + amount, 0, totalCost);
                break;
        }
    }
    
    private string GetStatNameKorean(StatType type)
    {
        switch (type)
        {
            case StatType.Attack: return Loc.T("공격력");
            case StatType.Defense: return Loc.T("방어력");
            case StatType.Health: return Loc.T("체력");
            case StatType.Cost: return Loc.T("코스트");
            default: return type.ToString();
        }
    }
    
    private string GetCardTypeNameKorean(CardType type)
    {
        switch (type)
        {
            case CardType.Vaccine: return Loc.T("백신");
            case CardType.Patch: return Loc.T("패치");
            case CardType.Root: return Loc.T("루트");
            default: return Loc.T("일반"); // CardType.None 등
        }
    }
}
