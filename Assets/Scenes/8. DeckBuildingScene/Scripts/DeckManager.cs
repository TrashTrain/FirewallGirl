using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using TMPro;

public class DeckManager : MonoBehaviour
{
    /// <summary>덱 10장 확인 완료 시 발행. TutorialManager가 구독하여 다음 단계로 진행.</summary>
    public static event Action OnDeckConfirmed;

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
    /// <summary>카드 클릭 시 발행 (선택/해제 무관). TutorialManager 1단계에서 구독.</summary>
    public static event Action OnAnyCardClicked;

    /// <summary>덱이 maxDeckSize(10장)에 도달할 때 발행. TutorialManager DeckBuilding 단계에서 구독.</summary>
    public static event Action OnDeckFull;
    [Header("Configuration")]
    public int maxDeckSize = 10; // 최대 선택 가능한 카드 수
    public GameObject cardPrefab; // 카드 prefab
    public float collectionScale = 0.6f; // 컬렉션에 있을 때 카드 크기
    public float selectedScale = 0.5f; // 선택했을 때 카드 크기
    
    public Sprite attackIcon;
    public Sprite defenseIcon;
    public Sprite healthIcon;
    public Sprite costIcon;

    [Header("Containers")]
    public Transform collectionContainer; // 컬렉션 영역 (Grid Layout)
    public Transform selectedContainer;   // 선택 영역 (Horizontal Layout)
    
    // 현재 선택된 카드들을 추적하는 리스트
    private List<CardController> selectedCards = new List<CardController>();
    
    private string nextSceneName = "StageScene";
    
    private void Start()
    {
        // 챕터를 넘어올 때는 증강이 바꾼 카드와 전투에서 얻은 카드를 그대로 이어 간다.
        bool nextChapter = ChapterManager.instance.IsChapterTransition;
        CardDatabaseManager database = CardDatabaseManager.instance;
        var cardsToLoad = database ? database.GetOwnedCards(!nextChapter) : new List<CardObject>();
        // 지금 덱을 앞에 보여 주고, 덱이 넘치면 앞에서부터 고른 상태로 시작한다.
        int inDeck = nextChapter && database ? Mathf.Min(database.GetCurrentDeck().Count, maxDeckSize) : 0;
        var preselected = new List<CardController>();

        foreach (CardObject cardData in cardsToLoad)
        {
            if (cardData == null) continue;

            GameObject cardObj = Instantiate(cardPrefab, collectionContainer);
            cardObj.transform.localScale = Vector3.one * collectionScale;
            PlayerCard playerCard = cardObj.GetComponent<PlayerCard>();

            if (playerCard != null)
            {
                CardObject clonedData = Instantiate(cardData);
                clonedData.name = cardData.name;
                playerCard.cardData = clonedData;
                playerCard.posValue = cardData.positiveStatValue;
                playerCard.negValue = cardData.negativeStatValue;
                playerCard.cost = cardData.cost;
            }

            CardController cardCtrl = cardObj.GetComponent<CardController>();
            if (cardCtrl != null)
            {
                cardCtrl.SetupForDeckBuilding(this);
                cardCtrl.SetCollectionState(true);
                if (preselected.Count < inDeck) preselected.Add(cardCtrl);
            }

            UpdateCardVisuals(cardObj, cardData);
        }

        foreach (CardController card in preselected) SelectCard(card);
        ChapterManager.instance.IsChapterTransition = false;
    }

    void InitializeCollection(List<CardObject> dataList)
    {
        // 기존에 배치된 테스트용 카드가 있다면 삭제 (선택 사항)
        foreach (Transform child in collectionContainer)
        {
            Destroy(child.gameObject);
        }

        foreach (var data in dataList)
        {
            CreateCard(data);
        }
    }
    
    void CreateCard(CardObject data)
    {
        // 프리팹 생성
        GameObject newCardObj = Instantiate(cardPrefab, collectionContainer);
        newCardObj.transform.localScale = Vector3.one * collectionScale;
        
        // CardController 가져오기
        CardController cardCtrl = newCardObj.GetComponent<CardController>();

        if (cardCtrl != null)
        {
            // A. 덱 빌딩 모드로 설정 (중요: CardController 내부의 모드 전환)
            cardCtrl.SetupForDeckBuilding(this);
            
            // B. 데이터 연동 (PlayerCard 컴포넌트가 있다면 데이터 주입)
            PlayerCard playerCard = newCardObj.GetComponent<PlayerCard>();
            if (playerCard != null)
            {
                playerCard.cardData = data;
                // 필요하다면 playerCard.Setup(data) 같은 초기화 함수 호출
            }

            // C. UI 시각적 갱신 (이미지, 텍스트 등)
            UpdateCardVisuals(newCardObj, data);
        }
    }

    // 카드 프리팹 내부의 UI 요소들을 찾아 데이터를 넣어주는 함수
    void UpdateCardVisuals(GameObject cardObj, CardObject data)
    {
        
        Transform closeBtn = FindChild<Transform>(cardObj.transform, "CloseBtn");
        if (closeBtn != null) closeBtn.gameObject.SetActive(false);
        
        Transform useBtn = FindChild<Transform>(cardObj.transform, "UseBtn");
        if (useBtn != null)
        {
            Button btn = useBtn.GetComponent<Button>();

            if (btn != null)
            {
                btn.interactable = false;
            }
        }
        
        TextMeshProUGUI useBtnText = FindChild<TextMeshProUGUI>(useBtn, "Text");
        if (useBtnText != null) useBtnText.text = Loc.F($"적용 ({data.cost.ToString()})");
        
        TextMeshProUGUI detailNameText = FindChild<TextMeshProUGUI>(cardObj.transform, "CardName/Text");
        if (detailNameText != null) detailNameText.text = data.cardNameEng;
        
        TextMeshProUGUI detailNameTextBody = FindChild<TextMeshProUGUI>(cardObj.transform, "CardNameBody/Text");
        if (detailNameTextBody != null) detailNameTextBody.text = $"{data.FullName}{(Loc.English ? "\n" : "  ")}<size=70%>{RewardTable.Label(data.rank)}</size>";
        
        // Image detailIconImg = FindChild<Image>(cardObj.transform, "Content");
        // if (detailIconImg != null) detailIconImg.sprite = data.cardImage;
        
        string posStatName = data.PositiveName;
        
        TextMeshProUGUI detailPosText = FindChild<TextMeshProUGUI>(cardObj.transform, "PositiveStat/Text");
        if (detailPosText != null)
        {
            detailPosText.text = CardObject.StatLine(posStatName, data.positiveStatValue, data.positiveStatValue.ToString("+#;-#;0"), "#E24E3A");
        }

        Image detailPosIcon = FindChild<Image>(cardObj.transform, "PositiveStat");
        if (detailPosIcon != null) detailPosIcon.sprite = GetStatIcon(data.positiveStatType);
        
        string negStatName = data.NegativeName;
    
        TextMeshProUGUI detailNegText = FindChild<TextMeshProUGUI>(cardObj.transform, "NegativeStat/Text");
        if (detailNegText != null)
        {
            detailNegText.text = CardObject.StatLine(negStatName, data.negativeStatValue, data.negativeStatValue.ToString("+#;-#;0"), "#4152E5");
        }
    
        Image detailNegIcon = FindChild<Image>(cardObj.transform, "NegativeStat");
        if (detailNegIcon != null) detailNegIcon.sprite = GetStatIcon(data.negativeStatType);

        // TextMeshProUGUI detailCostText = FindChild<TextMeshProUGUI>(cardObj.transform, "Cost/CostText");
        // if (detailCostText != null) detailCostText.text = data.cost.ToString();
        
        TextMeshProUGUI detailDescText = FindChild<TextMeshProUGUI>(cardObj.transform, "Description");
        if (detailDescText != null)
        {
            string dynamicDesc = data.DetailText
                .Replace("{0}", data.positiveStatValue.ToString("+#;-#;0"))
                .Replace("{1}", data.negativeStatValue.ToString("+#;-#;0"));
            detailDescText.text = dynamicDesc;
        }
    }

    // CardController의 OnPointerClick에서 호출됨
    public void OnCardClicked(CardController card)
    {
        OnAnyCardClicked?.Invoke();
        GameAudio.Play(card.isClone || card.isSelected ? "card_back" : "card_pick");
        if (card.isClone)
        {
            // 이미 선택된 상태 -> 컬렉션으로 반환
            DeselectCard(card);
        }
        else if (card.isSelected)
        {
            CardController cloneToRemove = selectedCards.Find(c => c.originalCard == card);
            
            if (cloneToRemove != null)
            {
                // 찾은 복제본을 DeselectCard에 넘겨 삭제하고 상태를 복구합니다.
                DeselectCard(cloneToRemove);
            }
        }
        else
        {
            // 선택되지 않은 상태 -> 덱으로 추가
            SelectCard(card);
        }
    }

    void SelectCard(CardController card)
    {
        if (selectedCards.Count >= maxDeckSize) return;
        if (selectedCards.Contains(card)) return;
        
        // GameObject cloneObj = Instantiate(card.gameObject, selectedContainer);
        // cloneObj.name = card.name + "_Clone";
        //
        // card.SetCollectionState(false);
        //
        // CardController cloneController = cloneObj.GetComponent<CardController>();
        //
        // if (cloneController != null)
        // {
        //     cloneController.SetupForDeckBuilding(this);
        //     cloneController.isClone = true;
        //     cloneController.originalCard = card; 
        //     cloneController.SetCollectionState(true);
        //
        //     cloneController.SetScale(selectedScale);
        //     selectedCards.Add(cloneController);
        // }
        
        GameObject selectedObj = Instantiate(cardPrefab, selectedContainer);
        CardController selectedCtrl = selectedObj.GetComponent<CardController>();
        
        PlayerCard selectedPlayerCard = selectedObj.GetComponent<PlayerCard>();
        PlayerCard originalPlayerCard = card.GetComponent<PlayerCard>();

        if (selectedPlayerCard != null && originalPlayerCard != null)
        {
            // ✅ [수정] 선택된 영역에 생성될 때도 원본(이미 클론일 수 있음)을 다시 복제하여 할당합니다.
            CardObject selectedClone = Instantiate(originalPlayerCard.cardData);
            selectedClone.name = originalPlayerCard.cardData.name;
            selectedPlayerCard.cardData = selectedClone;
            
            UpdateCardVisuals(selectedObj, selectedClone);
        }

        if (selectedCtrl != null)
        {
            selectedCtrl.SetupForDeckBuilding(this);
            selectedCtrl.isSelected = true;
            selectedCtrl.isClone = true;
            selectedCtrl.originalCard = card;
            selectedCards.Add(selectedCtrl);
            if (selectedCards.Count == maxDeckSize) OnDeckFull?.Invoke();
        }

        selectedObj.transform.localScale = Vector3.one * selectedScale;
        card.SetCollectionState(false);
    }

    void DeselectCard(CardController card)
    {
        // 1. 리스트에서 제거
        selectedCards.Remove(card);

        // 2. 원본 카드 다시 활성화 (색상 복구, 클릭 가능)
        if (card.originalCard != null)
        {
            card.originalCard.SetCollectionState(true);
        }

        // 3. 복제본 오브젝트 파괴
        Destroy(card.gameObject);
    }
    
    // 유틸리티: 자식 컴포넌트 이름으로 찾기 (재귀 아님, 직계 자식 위주)
    private T FindChild<T>(Transform parent, string name) where T : Component
    {
        Transform child = parent.Find(name);
        if (child != null) return child.GetComponent<T>();
        return null;
    }
    
    // public void OnConfirmClicked()
    // {
    //     // 1. 덱 최소 개수 조건 확인 (옵션)
    //     if (selectedCards.Count == 0)
    //     {
    //         Debug.LogWarning("카드를 한 장 이상 선택해야 합니다!");
    //         return;
    //     }
    //
    //     // 2. 선택된 카드들의 ID 추출
    //     List<int> selectedIds = new List<int>();
    //
    //     foreach (CardController cardCtrl in selectedCards)
    //     {
    //         CardObject cardData = cardCtrl.GetComponent<PlayerCard>().cardData;
    //         
    //         if (cardCtrl.originalCard != null && cardData != null)
    //         {
    //             selectedIds.Add(cardData.cardIndex);
    //         }
    //     }
    //
    //     // 3. DB 매니저에 현재 덱 정보 저장
    //     if (CardDatabaseManager.instance != null)
    //     {
    //         CardDatabaseManager.instance.SetCurrentDeck(selectedIds);
    //         Debug.Log($"덱 저장 완료: {selectedIds.Count}장");
    //         
    //         // 4. 씬 전환
    //         Debug.Log(nextSceneName);
    //         SceneManager.LoadScene(nextSceneName);
    //     }
    //     else
    //     {
    //         Debug.LogError("CardDatabaseManager가 없습니다! 씬 전환 불가.");
    //     }
    // }
    
    public void OnConfirmClicked()
    {
        if (selectedCards.Count == 0)
        {
            Debug.LogWarning("카드를 한 장 이상 선택해야 합니다!");
            return;
        }
        
        if (selectedCards.Count != maxDeckSize)
        {
            Debug.LogWarning($"카드를 정확히 {maxDeckSize}장 선택해야 합니다! (현재 선택된 카드: {selectedCards.Count}장)");
            return;
        }

        // ✅ 수정: ID(int)가 아니라 CardObject 리스트를 만듭니다.
        List<CardObject> finalDeck = new List<CardObject>();

        foreach (CardController cardCtrl in selectedCards)
        {
            CardObject cardData = cardCtrl.GetComponent<PlayerCard>().cardData;

            if (cardCtrl.originalCard != null && cardData != null)
            {
                finalDeck.Add(cardData);
            }
            else
            {
                Debug.LogWarning($"[DeckManager] 카드 필터링됨 — originalCard: {cardCtrl.originalCard != null}, cardData: {cardData != null}");
            }
        }

        Debug.Log($"[DeckManager] finalDeck.Count = {finalDeck.Count} / selectedCards.Count = {selectedCards.Count}");

        if (CardDatabaseManager.instance != null)
        {
            CardDatabaseManager.instance.SetCurrentDeck(finalDeck);
            var bench = new List<CardObject>();
            foreach (Transform child in collectionContainer)
                if (child.TryGetComponent(out CardController card) && !selectedCards.Exists(chosen => chosen.originalCard == card))
                    bench.Add(child.GetComponent<PlayerCard>().cardData);
            CardDatabaseManager.instance.bench = bench;
            Debug.Log($"덱 저장 완료: {finalDeck.Count}장");

            OnDeckConfirmed?.Invoke();

            // 튜토리얼 씬에서는 TutorialManager가 씬 전환을 담당
            if (TutorialManager.instance == null)
            {
                PlayerStateSaveManager.instance.SaveChapterStart();
                Debug.Log(nextSceneName);
                SceneManager.LoadScene(nextSceneName);
            }
        }
        else
        {
            Debug.LogError("CardDatabaseManager가 없습니다! 씬 전환 불가.");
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

// 🎯 스탯 타입에 맞는 아이콘(Sprite)을 반환해주는 함수
    private Sprite GetStatIcon(StatType type)
    {
        switch (type)
        {
            case StatType.Attack: return attackIcon;
            case StatType.Defense: return defenseIcon;
            case StatType.Health: return healthIcon;
            case StatType.Cost: return costIcon;
            default: return null;
        }
    }
}
