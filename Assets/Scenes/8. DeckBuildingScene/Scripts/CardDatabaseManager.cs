using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CardDatabaseManager : MonoBehaviour
{
    public static CardDatabaseManager instance;
    
    private Dictionary<int, CardObject> cardDictionary = new Dictionary<int, CardObject>();

    [Header("Current Run Data")]
    [Tooltip("다음 씬(배틀)에서 사용할 덱의 ID 리스트입니다.")]
    // public List<int> currentDeckIds = new List<int>();
    public List<CardObject> masterDeck = new List<CardObject>();

    [Tooltip("가지고 있지만 덱에 넣지 않은 카드입니다.")]
    public List<CardObject> bench = new List<CardObject>();

    [Header("Player Progress (Optional)")]
    [Tooltip("플레이어가 현재 보유 중인 카드 ID 리스트 (컬렉션 표시용)")]
    public List<int> ownedCardIds = new List<int>();

    private void Awake()
    {
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            
            InitCardDatabase();
        }
        else
        {
            Destroy(gameObject);
        }
    }
    
    /// <summary>덱 구성 씬을 거치지 않고 이어할 때는 관리자가 아직 없으므로 만든다.</summary>
    public static CardDatabaseManager Ensure() =>
        instance ? instance : new GameObject("CardDatabaseManager").AddComponent<CardDatabaseManager>();

    private void InitCardDatabase()
    {
        // "Resources/Cards" 폴더 안의 모든 CardData 타입 에셋을 배열로 불러옴
        CardObject[] allCards = Resources.LoadAll<CardObject>("Cards");

        foreach (CardObject card in allCards)
        {
            // 카드 안에 설정된 고유 id를 키값으로 사전에 저장
            if (!cardDictionary.ContainsKey(card.cardIndex))
            {
                cardDictionary.Add(card.cardIndex, card);
            }
        }
        
        Debug.Log($"총 {cardDictionary.Count}장의 카드를 동적으로 불러왔습니다!");
    }
    
    // public void SetCurrentDeck(List<int> ids)
    // {
    //     currentDeckIds = new List<int>(ids); // 리스트 깊은 복사
    //     Debug.Log($"[Database] 현재 덱 저장 완료: {currentDeckIds.Count}장");
    // }
    //
    // public List<int> GetCurrentDeck()
    // {
    //     return currentDeckIds;
    // }
    
    public void SetCurrentDeck(List<CardObject> deck)
    {
        masterDeck = new List<CardObject>(deck);
        Debug.Log($"[Database] 마스터 덱 저장 완료: {masterDeck.Count}장");
    }
    
    public List<CardObject> GetCurrentDeck()
    {
        return masterDeck;
    }
    
    public CardObject GetCardById(int id)
    {
        if (cardDictionary.TryGetValue(id, out CardObject obj))
        {
            return obj;
        }
        Debug.LogWarning($"ID가 {id}인 카드를 찾을 수 없습니다.");
        return null;
    }

    public List<CardObject> GetAllCards()
    {
        return new List<CardObject>(cardDictionary.Values);
    }

    /// <summary>전투 보상으로 얻은 카드를 덱에 넣는다. 같은 카드도 여러 장 가질 수 있다.</summary>
    public void AddCard(CardObject original)
    {
        CardObject card = Instantiate(original);
        card.name = original.cardName;
        masterDeck.Add(card);
        RunRecord.Current.gained.Add(original.cardIndex);
    }

    /// <summary>덱을 짤 때 고를 수 있는 카드. 커먼은 처음부터 한 장씩 있고, 새 게임에서는 지난 게임의 카드를 버리고 이어받은 카드만 더한다.</summary>
    public List<CardObject> GetOwnedCards(bool newRun)
    {
        var owned = new List<CardObject>();
        if (!newRun)
        {
            owned.AddRange(masterDeck);
            owned.AddRange(bench);
        }
        foreach (CardObject card in cardDictionary.Values)
            if (card.rank == AugmentRank.Common && !owned.Exists(mine => mine.cardIndex == card.cardIndex)) owned.Add(card);
        // 지난 게임이 끝날 때 고른 카드. 커먼을 골랐으면 같은 카드가 한 장 더 생긴다.
        if (newRun && TutorialManager.instance == null)
            owned.InsertRange(0, RunRecord.NextCards.ConvertAll(GetCardById).FindAll(card => card));
        return owned;
    }

    /// <summary>세이브 데이터로부터 덱을 복원한다. 증강체 적용 후 최종 스탯이 반영된다.</summary>
    public void RestoreDeckFromSave(List<CardSaveData> savedDeck, List<CardSaveData> savedBench)
    {
        Restore(masterDeck, savedDeck);
        Restore(bench, savedBench);
        Debug.Log($"[CardDatabaseManager] 덱 복원 완료: {masterDeck.Count}장");
    }

    private void Restore(List<CardObject> cards, List<CardSaveData> savedDeck)
    {
        cards.Clear();
        if (savedDeck == null) return;

        foreach (CardSaveData cardSave in savedDeck)
        {
            CardObject original = GetCardById(cardSave.cardIndex);
            if (original == null)
            {
                Debug.LogWarning($"[CardDatabaseManager] 알 수 없는 카드 ID: {cardSave.cardIndex} — 스킵");
                continue;
            }
            CardObject clone = Instantiate(original);
            clone.name = original.cardName;
            // 부정 수치가 없던 때에 저장한 특수 카드는 지금 수치를 쓴다.
            if (cardSave.positiveStatValue != 0 || cardSave.negativeStatValue != 0)
            {
                clone.positiveStatValue = cardSave.positiveStatValue;
                clone.negativeStatValue = cardSave.negativeStatValue;
            }
            clone.cost              = cardSave.cost;
            clone.coolTime          = cardSave.coolTime;
            cards.Add(clone);
        }
    }
    
    // 테스트용
    private void Start()
    {
        
    }
}
