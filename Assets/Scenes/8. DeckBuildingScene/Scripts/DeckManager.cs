using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>가진 카드에서 덱 열 장을 고른다. 화면은 DeckScreen이 그린다.</summary>
public class DeckManager : MonoBehaviour
{
    /// <summary>덱 10장 확인 완료 시 발행. TutorialManager가 구독하여 다음 단계로 진행.</summary>
    public static event Action OnDeckConfirmed;

    /// <summary>카드 클릭 시 발행 (선택/해제 무관). TutorialManager 1단계에서 구독.</summary>
    public static event Action OnAnyCardClicked;

    /// <summary>덱이 maxDeckSize(10장)에 도달할 때 발행. TutorialManager DeckBuilding 단계에서 구독.</summary>
    public static event Action OnDeckFull;

    [Header("Configuration")]
    public int maxDeckSize = 10; // 최대 선택 가능한 카드 수
    [SerializeField] private Sprite windowSprite; // 게임에서 함께 쓰는 윈도우 창 그림

    [Header("Containers")]
    public Transform collectionContainer; // 가진 카드 (Grid Layout)
    public Transform selectedContainer;   // 내 덱

    // 고른 순서가 그대로 덱의 순서가 된다.
    private readonly List<DeckTile> selectedCards = new List<DeckTile>();
    private readonly List<DeckTile> tiles = new List<DeckTile>();
    private DeckScreen screen;

    private const string NextSceneName = "StageScene";

    private void Awake()
    {
        // DontDestroyOnLoad로 이전된 스테일 DeckManager 컴포넌트 제거.
        // CardDatabaseManager와 같은 GameObject에 있어 함께 DontDestroyOnLoad로 이동되는 경우를 처리.
        // Destroy(dm)은 컴포넌트만 파괴하므로 같은 오브젝트의 CardDatabaseManager는 유지된다.
        foreach (DeckManager dm in FindObjectsOfType<DeckManager>())
        {
            if (dm != this)
                Destroy(dm);
        }
    }

    private void Start()
    {
        // 챕터를 넘어올 때는 증강이 바꾼 카드와 전투에서 얻은 카드를 그대로 이어 간다.
        bool nextChapter = ChapterManager.instance.IsChapterTransition;
        CardDatabaseManager database = CardDatabaseManager.instance;
        List<CardObject> owned = database ? database.GetOwnedCards(!nextChapter) : new List<CardObject>();
        owned.RemoveAll(card => !card);
        // 덱이 넘치면 앞에서부터 고른 상태로 시작한다.
        int inDeck = nextChapter && database ? Mathf.Min(database.GetCurrentDeck().Count, maxDeckSize) : 0;
        // 지난 게임에서 가져온 카드는 맨 앞에 두고, 나머지는 속성과 코스트 순서로 놓는다.
        int carried = !nextChapter && TutorialManager.instance == null ? RunRecord.NextCards.Count : 0;

        screen = new DeckScreen(this, windowSprite);
        for (int i = 0; i < owned.Count; i++)
        {
            CardObject data = Instantiate(owned[i]);
            data.name = owned[i].name;
            tiles.Add(screen.AddCard(data));
        }
        var order = new List<int>();
        for (int i = 0; i < tiles.Count; i++) order.Add(i);
        order.Sort((a, b) =>
        {
            CardObject x = tiles[a].Data, y = tiles[b].Data;
            int by = (b < carried).CompareTo(a < carried);
            if (by == 0) by = x.cardType.CompareTo(y.cardType);
            if (by == 0) by = x.cost.CompareTo(y.cost);
            return by != 0 ? by : a.CompareTo(b);
        });
        for (int i = 0; i < order.Count; i++) tiles[order[i]].transform.SetSiblingIndex(i);

        selectedCards.AddRange(tiles.GetRange(0, inDeck));
        screen.Begin(tiles, collectionContainer.GetChild(0).GetComponent<DeckTile>());
        screen.Refresh(selectedCards);
        ChapterManager.instance.IsChapterTransition = false;
    }

    public bool InDeck(DeckTile card) => selectedCards.Contains(card);
    public bool Full => selectedCards.Count >= maxDeckSize;

    /// <summary>카드를 덱에 넣거나 뺀다. 가진 카드와 아래의 덱 어느 쪽을 눌러도 같다.</summary>
    public void OnCardClicked(DeckTile card)
    {
        OnAnyCardClicked?.Invoke();
        bool remove = InDeck(card);
        GameAudio.Play(remove ? "card_back" : "card_pick");
        if (remove) selectedCards.Remove(card);
        else if (!Full) selectedCards.Add(card);
        else return;

        screen.Refresh(selectedCards);
        if (!remove && Full) OnDeckFull?.Invoke();
    }

    public void OnConfirmClicked()
    {
        if (selectedCards.Count != maxDeckSize)
        {
            Debug.LogWarning($"카드를 정확히 {maxDeckSize}장 선택해야 합니다! (현재 선택된 카드: {selectedCards.Count}장)");
            return;
        }
        if (CardDatabaseManager.instance == null)
        {
            Debug.LogError("CardDatabaseManager가 없습니다! 씬 전환 불가.");
            return;
        }

        CardDatabaseManager.instance.SetCurrentDeck(selectedCards.ConvertAll(card => card.Data));
        CardDatabaseManager.instance.bench = tiles.FindAll(card => !InDeck(card)).ConvertAll(card => card.Data);

        OnDeckConfirmed?.Invoke();

        // 튜토리얼 씬에서는 TutorialManager가 씬 전환을 담당
        if (TutorialManager.instance == null)
        {
            PlayerStateSaveManager.instance.SaveProgress();
            SceneManager.LoadScene(NextSceneName);
        }
    }
}
