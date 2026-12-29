using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine.UI;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using Unity.VisualScripting;
using System.Security.Cryptography.X509Certificates;

// 카드 속성 = 스탯 
public enum StatType
{
    Attack, //공격력
    Defense, //방어력
    Cost, //코스트
    Health, //체력
    Evasion //회피율
}
// 속성의 + or - 값
public enum ValueType
{
    Positive, // +
    Negative  // -
}


public class UpDownMgr : MonoBehaviour
{
    /// <summary>증강체 카드를 선택했을 때 발행. TutorialManager가 구독하여 다음 단계로 진행.</summary>
    public static event Action OnAugmentSelected;
    [SerializeField] private Sprite windowSprite; // 게임에서 함께 쓰는 윈도우 창 그림

    /// <summary>보상 창의 줄. 창을 열 때 만든다.</summary>
    [NonSerialized] public Image[] Card;

    private const int Rows = 3;
    private RectTransform window;
    private CanvasGroup windowGroup;
    private TextMeshProUGUI windowTitle, title;

    //카드 기억: 중복허용x 자료구조형으로
    private HashSet<(StatType, ValueType)> usedCombinations = new();
    private const int RECENT_HISTORY_LIMIT = 10; // 기억할 최근 값의 수

    // 현재 생성된 카드들의 정보를 저장해둘 리스트
    private List<(GenerateCard pos, GenerateCard neg)> currentCardsInfo = new();
    
    // 현재 화면에 뜬 증강체들을 기억할 리스트
    private List<AugmentBase> currentAugmentRewards = new List<AugmentBase>();



    // 남은 보상 단계. true는 카드, false는 증강.
    private readonly Queue<bool> steps = new();
    private RewardSource source;
    private Action bossDone;
    private List<CardObject> cardRewards;
    private float lockedUntil;

    /// <summary>보스를 쓰러뜨린 뒤의 보상. 창을 열기 전에 부른다.</summary>
    public void SetBossReward(Action done) => bossDone = done;

    void Start()
    {
        BuildWindow();
        bool lesson = TutorialManager.instance != null;
        int augments = 1;
        if (bossDone != null)
        {
            source = RewardSource.Boss;
            // 보스에게서 나올 수 있는 등급의 증강이 세 칸을 채울 만큼 있을 때만 증강도 고른다.
            int high = 0;
            foreach (AugmentBase augment in AugmentPool())
                if (RewardTable.Allows(source, augment.rank)) high++;
            augments = high >= Card.Length ? 1 : 0;
        }
        else if (!lesson)
        {
            int room = StageSaveManager.CurrentStageIdx;
            source = StageSaveManager.Map.rooms[room].kind == RoomKind.Elite ? RewardSource.Elite : RewardSource.Normal;
            augments = StageSaveManager.Map.HasAugment(room) ? 1 : 0;
        }

        if (!lesson) steps.Enqueue(true);
        for (int i = 0; i < augments; i++) steps.Enqueue(false);
        NextStep();
    }

    private void NextStep()
    {
        bool card = steps.Dequeue();
        cardRewards = null;
        if (card) ShowCards();
        else CardSystem();

        // 앞 단계를 누른 손이 다음 보상까지 고르지 않게 잠깐 막는다.
        lockedUntil = Time.unscaledTime + .8f;
        windowTitle.text = card ? Loc.T("카드 설치") : Loc.T("증강 설치");
        title.text = card ? Loc.T("덱에 넣을 카드를 선택하세요.") : Loc.T("적용할 증강체를 선택하세요.");
        GameAudio.Play("reward");
        StartCoroutine(Open());
    }

    private void BuildWindow()
    {
        Image frame = StoryPlayer.Window(transform, "RewardWindow", windowSprite);
        frame.pixelsPerUnitMultiplier = 1 / 3f; // 도트 한 칸을 세 배로 키운다.
        window = frame.rectTransform;
        StoryPlayer.Place(window, Vector2.one / 2, Vector2.zero, new Vector2(1400, 840));
        windowGroup = frame.gameObject.AddComponent<CanvasGroup>();

        windowTitle = StoryPlayer.Label(window, 28, TextAlignmentOptions.Left, Color.white);
        RewardCard.Put(windowTitle.rectTransform, 26, 8, 900, 46);
        title = StoryPlayer.Label(window, 32, TextAlignmentOptions.Left, new Color32(22, 32, 74, 255));
        title.fontStyle = FontStyles.Bold;
        RewardCard.Put(title.rectTransform, 36, 70, 1328, 50);

        Card = new Image[Rows];
        for (int i = 0; i < Rows; i++)
            Card[i] = RewardCard.Create(window, 36, 130 + i * (RewardCard.Height + 16)).GetComponent<Image>();
    }

    private IEnumerator Open()
    {
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .25f)
        {
            float left = (1 - t) * (1 - t);
            windowGroup.alpha = 1 - left;
            window.anchoredPosition = new Vector2(0, -120 * left);
            yield return null;
        }
        windowGroup.alpha = 1;
        window.anchoredPosition = Vector2.zero;
    }

    private void ShowCards()
    {
        cardRewards = RewardTable.Draw(CardDatabaseManager.instance.GetAllCards(), card => card.rank, source, Card.Length);
        for (int i = 0; i < Card.Length; i++)
        {
            Card[i].gameObject.SetActive(i < cardRewards.Count);
            if (i >= cardRewards.Count) continue;
            Card[i].GetComponent<RewardCard>().SetupCardReward(cardRewards[i]);
            Listen(i);
        }
    }

    private void Listen(int index)
    {
        if (!Card[index].TryGetComponent(out UpDownCardClickHandler handler)) handler = Card[index].gameObject.AddComponent<UpDownCardClickHandler>();
        handler.Init(index, OnCardClicked);
    }

    public struct GenerateCard
    {
        public StatType stat; // 속성
        public ValueType valueType; // + -
        public int valueAmount; // 절댓값

        public GenerateCard (StatType stat, ValueType type, int value)
        {
            this.stat = stat;
            this.valueType = type;
            this.valueAmount = value; 
        }

        public int GetSignedValue() => valueType == ValueType.Positive ? valueAmount : -valueAmount;

        public override string ToString() => $"{(valueType == ValueType.Positive ? "+" : "-")}{valueAmount}";

    }

    // 스탯 생성기 
    GenerateCard GenerateStat(ValueType value, HashSet<StatType> excludeStats) //+ or - , 제외할 스탯
    {
        List<StatType> availableStats = new(); // 허용할 스탯 
        foreach (StatType stat in System.Enum.GetValues(typeof(StatType)))
        {
            // 제외할 수치가 아니고, 이미 사용한 조합이 아니라면 허용할 스탯 리스트에 Add
            if (!excludeStats.Contains(stat) && !usedCombinations.Contains((stat, value)))
                availableStats.Add(stat);
        }
        // 허용할 스탯의 수가  = 0 인경우 
        if (availableStats.Count == 0)
            throw new System.Exception("사용 가능한 속성 조합이 부족합니다.");

        // 가능한 스탯 중 무작위로 selectedStat로 지정
        StatType selectedStat = availableStats[UnityEngine.Random.Range(0, availableStats.Count)];
        int selectValueAmount = UnityEngine.Random.Range(1, 4); // +1~+3 또는 -1~-3 의 절댓값
        // 제외할 스탯을 전부 재외하고 스탯을 하나 생성
        return new GenerateCard(selectedStat, value, selectValueAmount);
    }

    // 증감 시스템 
    // public void CardSystem()
    // {
    //     Debug.Log("CardSystem 시작");
    //     usedCombinations.Clear();
    //     currentCardsInfo.Clear(); // 리스트 초기화
    //
    //     for (int i = 0; i < Card.Length; i++)
    //     {
    //         if (Card[i] == null) continue;
    //
    //         Card[i].gameObject.SetActive(true);
    //
    //         
    //         HashSet<StatType> localUsedStats = new HashSet<StatType>();
    //
    //         // 긍정 스탯 생성 및 기록
    //         GenerateCard pos = GenerateStat(ValueType.Positive, localUsedStats);
    //         usedCombinations.Add((pos.stat, ValueType.Positive));
    //         localUsedStats.Add(pos.stat); // 같은 카드 내 중복 방지
    //
    //         // 부정 스탯 생성 및 기록
    //         GenerateCard neg = GenerateStat(ValueType.Negative, localUsedStats);
    //         usedCombinations.Add((neg.stat, ValueType.Negative));
    //         localUsedStats.Add(neg.stat);
    //
    //         // 정보 저장 (나중에 클릭 시 사용)
    //         currentCardsInfo.Add((pos, neg));
    //
    //         RewardCard rewardCardScript = Card[i].GetComponent<RewardCard>();
    //         if (rewardCardScript != null)
    //         {
    //             rewardCardScript.SetupCard(
    //                 pos, neg,
    //                 GetSprite(pos.stat, pos.valueType),
    //                 GetSprite(neg.stat, neg.valueType)
    //             );
    //             Debug.Log($"{i}번 카드 세팅 완료: {pos.stat} / {neg.stat}");
    //         }
    //
    //         int index = i;
    //
    //         UpDownCardClickHandler clickHandler = Card[index].GetComponent<UpDownCardClickHandler>();
    //         if (clickHandler == null)
    //         {
    //             clickHandler = Card[index].gameObject.AddComponent<UpDownCardClickHandler>();
    //         }
    //
    //         clickHandler.Init(index, OnCardClicked);
    //     }
    // }
    // 레어 이상은 한 번만 얻는다. 튜토리얼은 정해진 전투를 바꾸지 않는 증강만 보여 준다.
    private static List<AugmentBase> AugmentPool()
    {
        var pool = new List<AugmentBase>(Resources.LoadAll<AugmentBase>("Augments"));
        if (TutorialManager.instance != null) pool.RemoveAll(augment => augment is SkillAugment);
        else pool.RemoveAll(augment => augment.rank != AugmentRank.Common && PlayerManager.instance.HasAugment(augment));
        return pool;
    }

    public void CardSystem()
    {
        currentAugmentRewards.Clear();
        // 패치는 뽑을 때마다 내용이 달라지므로 한 화면에 여러 개 나올 수 있다.
        var drawn = RewardTable.Draw(AugmentPool(), augment => augment.rank, source, Card.Length,
            augment => augment is PlayerStatRandomizeAugment);

        for (int i = 0; i < Card.Length; i++)
        {
            Card[i].gameObject.SetActive(i < drawn.Count);
            if (i >= drawn.Count) continue;

            // 원본 대신 복사본에 값을 정해, 같은 증강이 두 칸에 나와도 따로 움직이게 한다.
            AugmentBase augment = Instantiate(drawn[i]);
            augment.Initialize();
            currentAugmentRewards.Add(augment);
            Card[i].GetComponent<RewardCard>().SetupAugmentCard(augment);
            Listen(i);
        }
    }

    private bool rewardClaimed;

    void OnCardClicked(int index)
    {
        if (TutorialManager.instance == null)
        {
            if (rewardClaimed || Time.unscaledTime < lockedUntil || !VirusSpawn.instance ||
                !VirusSpawn.instance.VictoryPending || PlayerManager.instance.currentHP <= 0) return;
            rewardClaimed = true;
        }

        GameAudio.Play("install");
        if (cardRewards != null) CardDatabaseManager.instance.AddCard(cardRewards[index]);
        else
        {
            PlayerManager.instance.AcquireAugment(currentAugmentRewards[index]);
            OnAugmentSelected?.Invoke();
        }

        // 튜토리얼 중에는 TutorialManager가 다음 단계를 맡는다. 이어지는 대사와 겹치지 않게 창만 닫는다.
        if (TutorialManager.instance != null)
        {
            window.gameObject.SetActive(false);
            return;
        }

        if (steps.Count > 0)
        {
            NextStep();
            rewardClaimed = false;
            return;
        }

        if (bossDone != null)
        {
            bossDone();
            return;
        }

        int room = StageSaveManager.CurrentStageIdx;
        StageRewards.Heal(StageSaveManager.Map.HealPercent(room));
        StageSaveManager.ClearStage(room);
        PlayerStateSaveManager.instance.SaveProgress();
        SceneManager.LoadScene("StageScene");
    }
}

// 속성 한국어 매칭
public static class StatTypeExtensions
{
    public static string ToKorean(this StatType stat)
    {
        switch (stat)
        {
            case StatType.Attack: return Loc.T("공격력");
            case StatType.Defense: return Loc.T("방어력");
            case StatType.Cost: return Loc.T("코스트");
            case StatType.Health: return Loc.T("체력");
            case StatType.Evasion: return Loc.T("회피율");
            default: return stat.ToString();
        }
    }
}


