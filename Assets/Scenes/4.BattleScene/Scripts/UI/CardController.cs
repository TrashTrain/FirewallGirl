using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class CardController : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    [HideInInspector] public bool isLockedByTutorial = false;
    
    private RectTransform rect;
    public bool isDragging = false;

    GameObject cardDeck;
    private CardDeckController cardDeckController;
    private PlayerCard playerCard;

    public static GameObject card;
    [SerializeField]
    private Canvas canvas;
    private Image background;
    private Image miniViewImage;
    private Color bgOriginColor = Color.white;
    
    private Transform originalParent;
    [HideInInspector] public Transform startParent;
    private PlayerManager playerManager;
    
    // 추가: 원래 렌더 순서(형제 인덱스) 저장
    private int originalSiblingIndex;
    
    public static event Action OnCardClicked;
    
    private void Awake()
    {
        playerCard = GetComponent<PlayerCard>();
        
        Transform bgTransform = transform.Find("Background");
        
        if (bgTransform != null)
        {
            background = bgTransform.GetComponent<Image>();
        }

        if (transform != null)
        {
            miniViewImage = transform.GetComponent<Image>();
        }
    }
    
    void Start()
    {
        playerManager = FindObjectOfType<PlayerManager>();
    }

    private void Update()
    {
        UpdateBattleVisuals();
    }
    
    private void UpdateBattleVisuals()
    {
        if (miniViewImage == null || playerCard == null || playerManager == null) return;

        // 사용 가능 조건: 쿨타임이 0 이하이고, 플레이어 코스트가 카드 코스트보다 많을 때
        bool isUsable = (playerCard.currentCoolTime <= 0) && (playerManager.currentCost >= playerCard.cost);

        // 사용 가능하면 흰색(원래색), 불가능하면 회색
        miniViewImage.color = isUsable ? Color.white : Color.gray;
    }
    
    private void SetCardUsableVisual(bool usable)
    {
        if (background == null) return;

        if (usable)
        {
            background.color = bgOriginColor;
            
        }
        else
        {
            Color color = Color.gray;
            color.a = 0.7f;
            background.color = color;
        }
    }
    
    public void OnPointerClick(PointerEventData eventData)
    {
        if (isLockedByTutorial || playerCard == null) return;
        OnCardClicked?.Invoke();
        playerCard.ShowDetailView();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isLockedByTutorial || playerCard == null) return;
        playerCard.ToggleHover(true); // HoverView 애니메이션과 함께 켜기
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        // 튜토리얼이 잠근 동안에는 끌고 있던 카드도 닫는다.
        if (playerCard != null && (isLockedByTutorial || !isDragging)) playerCard.ToggleHover(false);
    }

    // public void OnBeginDrag(PointerEventData eventData)
    // {
    //     if (currentMode == CardMode.DeckBuilding) return;
    //     if (PlayerManager.instance == null) return;
    //     if (PlayerManager.instance.currentCost < playerCard.cost || playerCard.currentCoolTime > 0) return;
    //
    //     isDragging = true;
    //
    //     if (playerCard != null)
    //     {
    //         playerCard.ToggleHover(false); // 드래그 시작 시 방해 안 되게 호버 뷰 숨기기
    //     }
    //
    //     // 💡 [핵심] Horizontal Layout Group의 자동 정렬을 벗어나 자유롭게 이동하려면
    //     // 카드의 부모를 캔버스 최상단으로 임시로 변경해야 합니다.
    //     originalParent = transform.parent;
    //     originalSiblingIndex = transform.GetSiblingIndex();
    //         
    //     Canvas rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
    //     transform.SetParent(rootCanvas.transform, true);
    //     transform.SetAsLastSibling(); // 다른 UI들에 가려지지 않게 맨 앞으로 가져오기
    // }

    // public void OnDrag(PointerEventData eventData)
    // {
    //     if (currentMode == CardMode.DeckBuilding) return;
    //     if (!isDragging) return;
    //     
    //     Canvas rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
    //     rect.anchoredPosition += eventData.delta / rootCanvas.scaleFactor;
    // }

    // public void OnEndDrag(PointerEventData eventData)
    // {
    //     if (currentMode == CardMode.DeckBuilding) return;
    //     if (!isDragging) return;
    //     
    //     isDragging = false;
    //         bool cardUsed = false; // 카드 사용 성공 여부
    //
    //         // 기존 카드 사용 로직 유지 (캐릭터 위에 올려놓았는지 판별)
    //         List<RaycastResult> results = new List<RaycastResult>();
    //         EventSystem.current.RaycastAll(eventData, results);
    //
    //         foreach (RaycastResult result in results)
    //         {
    //             if (result.gameObject.CompareTag("Player"))
    //             {
    //                 if (playerManager != null && playerCard != null)
    //                 {
    //                     int cost = playerCard.cost;
    //                     if (playerManager.currentCost >= cost)
    //                     {
    //                         // 코스트 차감 및 스탯 적용
    //                         int posValue = playerCard.posValue;
    //                         int negValue = playerCard.negValue;
    //                         StatType posType = playerCard.cardData.positiveStatType;
    //                         StatType negType = playerCard.cardData.negativeStatType;
    //
    //                         playerManager.AddTurnStatDelta(posType, posValue);
    //                         playerManager.AddTurnStatDelta(negType, negValue);
    //                         playerManager.currentCost = Mathf.Max(0, playerManager.currentCost - cost);
    //
    //                         if (playerCard.cardData.coolTime > 0)
    //                             playerCard.currentCoolTime = playerCard.cardData.coolTime;
    //                         else
    //                             playerCard.currentCoolTime = 0;
    //                         
    //                         playerManager.UpdateUI();
    //                         cardUsed = true;
    //                         break; // 사용 완료
    //                     }
    //                     else
    //                     {
    //                         Debug.Log("코스트 부족으로 사용 불가");
    //                     }
    //                 }
    //             }
    //         }
    //         
    //         // 💡 드래그 취소되거나 코스트 부족으로 사용 실패 시 원래 자리로 되돌리기
    //         if (!cardUsed)
    //         {
    //             // 부모를 원래 작업표시줄 패널로 되돌리고, 순서도 원래대로 복구
    //             transform.SetParent(originalParent, true);
    //             transform.SetSiblingIndex(originalSiblingIndex);
    //         }
    //         else
    //         {
    //             // TODO: 카드를 사용한 이후의 처리 (덱에서 버리기, 파괴하기 등)
    //             // 현재는 테스트용으로 원래 자리로 되돌리거나 삭제하는 코드를 상황에 맞게 넣으세요.
    //             // Destroy(gameObject); // 카드를 무덤으로 보내거나 파괴한다면 주석 해제
    //             
    //             // 임시로 원래 자리로 돌려둠
    //             transform.SetParent(originalParent, true);
    //             transform.SetSiblingIndex(originalSiblingIndex);
    //         }
    // }
}
