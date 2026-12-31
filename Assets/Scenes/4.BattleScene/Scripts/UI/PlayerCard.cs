using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Unity.VisualScripting;

public enum CardViewState { Mini, Hover, Detailed }

public class PlayerCard : MonoBehaviour
{
    private CardObject _cardData;
    public CardObject cardData
    {
        get => _cardData;
        set
        {
            _cardData = value;
            ApplyAttributeVisual();
        }
    }

    // 속성 변환으로 이번 턴만 바뀐 속성. 원본 카드 데이터는 그대로 둔다.
    private CardType? changedType;
    public CardType Type => changedType ?? _cardData.cardType;
    public void SetType(CardType type)
    {
        changedType = type;
        ApplyAttributeVisual();
        CardDeckController.instance.UpdateCardVisuals(gameObject, _cardData);
    }

    /// <summary>작업 예약으로 다음 턴까지 손에 남는 카드.</summary>
    public bool Reserved { get; set; }
    public void EndReserve()
    {
        Reserved = false;
        changedType = null;
        cost = PlayerManager.instance.GetEffectiveCardCost(_cardData.cost);
        ApplyAttributeVisual();
        SetPreviewState(false);
        CardDeckController.instance.UpdateCardVisuals(gameObject, _cardData);
    }

    private Image contentImage;

    private static Sprite vaccineIllust;
    private static Sprite patchIllust;
    private static Sprite rootIllust;
    private static Sprite specialIllust;
    private static bool illustLoaded = false;

    [SerializeField]
    private int costValue;

    private int positiveStatValue;
    private int negativeStatValue;

    // ī�� ���� �߰�.
    private string description;
    
    public GameObject hoverView; // HoverView ������Ʈ ����
    public GameObject detailView; // Card (�� ��) ������Ʈ ����
    public Button hoverUseBtn;   // ȣ�� ���� ��� ��ư
    public Button detailUseBtn;  // ������ ���� ��� ��ư
    
    public bool IsInPreview { get; private set; } 
    public TextMeshProUGUI hoverUseBtnText;  // HoverView�� UseBtn �Ʒ��� �ִ� �ؽ�Ʈ
    public TextMeshProUGUI detailUseBtnText; // DetailView�� UseBtn �Ʒ��� �ִ� �ؽ�Ʈ
    
    private Transform originalDetailParent;
    private PlayerManager playerManager; // ī�� ����� ���� �ʿ�
    private Coroutine hideHoverCoroutine;

    [HideInInspector] public int currentCoolTime = 0;

    public static event Action OnUseClicked;
    public bool isTemporary = false;
    [HideInInspector] public bool isFakeCard = false;

    public void SetAsFakeCard()
    {
        isFakeCard = true;
        CardDeckController.instance?.ApplyFakeCardVisuals(gameObject);
    }

    public int posValue
    {
        get { return positiveStatValue; }
        set { positiveStatValue = value; }
    }
    
    public int negValue
    {
        get { return negativeStatValue; }
        set { negativeStatValue = value; }
    }
    
    public int cost
    {
        get { return costValue; }
        set { costValue = value; }
    }

    public string desc
    {
        get { return description; } 
        set { description = value; }
    }
    
    private Sprite GetStatIcon(StatType stat)
    {
        if (StatIconManager.Instance == null)
        {
            Debug.LogError("StatIconManager�� ���� ����");
            return null;
        }
        return StatIconManager.Instance.GetIcon(stat);
    }

    private void Awake()
    {
        Loc.Apply(gameObject);
        Transform illustrationRoot = transform.Find("Card");
        if (illustrationRoot == null) illustrationRoot = transform;

        Transform contentTransform = illustrationRoot.Find("Content");
        if (contentTransform != null) contentImage = contentTransform.GetComponent<Image>();

        EnsureIllustLoaded();
    }

    private static void EnsureIllustLoaded()
    {
        if (illustLoaded) return;
        vaccineIllust = Resources.Load<Sprite>("CardIllustrations/Vaccine");
        patchIllust = Resources.Load<Sprite>("CardIllustrations/Patch");
        rootIllust = Resources.Load<Sprite>("CardIllustrations/Root");
        specialIllust = Resources.Load<Sprite>("CardIllustrations/Special");
        illustLoaded = true;
    }

    private void ApplyAttributeVisual()
    {
        if (_cardData == null || contentImage == null) return;

        Sprite illust = GetCardTypeIllust(Type);
        if (illust != null) contentImage.sprite = illust;
    }

    private Sprite GetCardTypeIllust(CardType type)
    {
        switch (type)
        {
            case CardType.Vaccine: return vaccineIllust;
            case CardType.Patch: return patchIllust;
            case CardType.Root: return rootIllust;
            case CardType.Special: return specialIllust;
            default: return null; // 프리팹에 기본으로 지정된 일러스트 유지
        }
    }

    private void Start()
    {
        playerManager = FindObjectOfType<PlayerManager>();

        costValue = PlayerManager.instance != null
            ? PlayerManager.instance.GetEffectiveCardCost(cardData.cost)
            : cardData.cost;
        positiveStatValue = cardData.positiveStatValue;
        negativeStatValue = cardData.negativeStatValue;

        if (hoverView != null) hoverView.SetActive(false);
        if (detailView != null)
        {
            detailView.SetActive(false);
            originalDetailParent = detailView.transform.parent;
        }

        // ? �� ��ư ��� Ŭ�� �� ������ '���' ������ �����ϵ��� ����
        if (hoverUseBtn != null)
        {
            hoverUseBtn.onClick.RemoveAllListeners();
            hoverUseBtn.onClick.AddListener(TogglePreviewState);
        }

        if (detailUseBtn != null)
        {
            detailUseBtn.onClick.RemoveAllListeners();
            detailUseBtn.onClick.AddListener(TogglePreviewState);
        }
        
        SetPreviewState(false);
    }
    
    // PlayerManager���� ī�带 �ְ� �� �� ���¸� ����ȭ���ִ� �Լ�
    public void SetPreviewState(bool state)
    {
        IsInPreview = state;
        string hoverBtnStr = IsInPreview ? Loc.T("취소") : Loc.T("적용");
        string detailBtnStr = IsInPreview ? Loc.T("취소") : Loc.F($"적용 ({cost})");
        if (PlayerManager.instance && PlayerManager.instance.CanPick(this)) hoverBtnStr = detailBtnStr = Loc.T("선택");

        if (hoverUseBtnText != null) hoverUseBtnText.text = hoverBtnStr;
        if (detailUseBtnText != null) detailUseBtnText.text = detailBtnStr;
    }
    
    /// <summary>hoverView의 사용 버튼 클릭 가능 여부를 설정합니다.</summary>
    public void SetHoverUseBtnInteractable(bool interactable)
    {
        if (hoverUseBtn != null) hoverUseBtn.interactable = interactable;
    }

    /// <summary>챕터3 [누수]/[과부하] 봉쇄용 — 이 카드의 사용 버튼(호버·상세)을 모두 잠급니다.</summary>
    public bool IsSealed { get; private set; }
    public void SetSealed(bool isSealed)
    {
        IsSealed = isSealed;
        if (hoverUseBtn  != null) hoverUseBtn.interactable  = !isSealed;
        if (detailUseBtn != null) detailUseBtn.interactable = !isSealed;
    }

    // '����/���' ��ư�� ������ �� ����Ǵ� �Լ�
    public void TogglePreviewState()
    {
        if (PlayerManager.instance == null) return;
        if (PlayerManager.instance.TryPick(this))
        {
            HideDetailView();
            return;
        }

        // 즉시발동 특수 효과 카드는 대기열을 거치지 않고 버튼 클릭 즉시 효과를 적용한다.
        if (cardData.Instant)
        {
            OnUseClicked?.Invoke();
            PlayerManager.instance.UseInstantCard(this, cardData as ISpecialCardEffect);
            HideDetailView();
            return;
        }

        if (!IsInPreview) OnUseClicked?.Invoke();
        
        // �Ŵ����� ��ٱ��Ͽ� �ְų� ��
        PlayerManager.instance.ToggleCardInPreview(this);

        // ���� ��� '����'�� ������ ��ٱ��Ͽ� �� ����(IsInPreview == true)��� ��â �ݱ�
        if (IsInPreview)
        {
            HideDetailView();
        }
    }
    
    // �����͸� �ܺο��� ���Թ޴� �Լ� �߰�
    public void SetCardData(CardObject data)
    {
        this.cardData = data;
        // if (cardData == null) return;
        
        // ���⼭ UI �ؽ�Ʈ(�̸�, �ڽ�Ʈ ��)�� �����ϴ� ������ ȣ���ϼ���.
        // playerManager.UpdateUI();
        CardDeckController.instance.UpdateCardVisuals(gameObject, data);
    }
    
    // ȣ�� �ִϸ��̼� ���
    public void ToggleHover(bool show)
    {
        if (hoverView == null) return;
        
        // ������ �䰡 ���� ���� ���� ȣ�� �� �۵� �� ��
        if (show && detailView != null && detailView.activeSelf) return;

        if (show)
        {
            // ? ���콺�� 0.15�� �ȿ� HoverView�� ������ ���� ������ ����ϰ� ������
            if (hideHoverCoroutine != null)
            {
                StopCoroutine(hideHoverCoroutine);
                hideHoverCoroutine = null;
            }
            hoverView.SetActive(true);
            LiftHover();
        }
        else
        {
            // ? ���콺�� ������ �� ��� ���� �ʰ� 0.15�� ����ϴ� �ڷ�ƾ ����
            if (gameObject.activeInHierarchy)
            {
                hideHoverCoroutine = StartCoroutine(HideHoverDelayed());
            }
        }
    }
    
    // 왼쪽 아래의 필살기 칸과 겹치는 카드는 정보를 그 칸 위로 올리고 맨 앞에 그린다.
    private const float HoverGap = 8f, HoverGrace = .15f, LiftedGrace = .45f;
    private Vector2? hoverHome;
    private bool lifted;

    private void LiftHover()
    {
        var view = (RectTransform)hoverView.transform;
        hoverHome ??= view.anchoredPosition;
        view.anchoredPosition = hoverHome.Value;
        lifted = false;
        RectTransform area = UltimateButton.Area;
        if (area && area.gameObject.activeInHierarchy)
        {
            // 화면 비율과 카드 크기가 달라도 맞도록 필살기 칸의 좌표로 비교한다.
            var corners = new Vector3[4];
            view.GetWorldCorners(corners);
            Vector2 low = area.InverseTransformPoint(corners[0]), high = area.InverseTransformPoint(corners[2]);
            Rect box = area.rect;
            float rise = box.yMax + HoverGap - low.y;
            if (low.x < box.xMax && high.x > box.xMin && high.y > box.yMin && rise > 0)
            {
                lifted = true;
                view.position += area.TransformVector(0, rise, 0);
            }
        }
        if (!hoverView.TryGetComponent(out Canvas front))
        {
            if (!lifted) return;
            front = hoverView.AddComponent<Canvas>();
            hoverView.AddComponent<GraphicRaycaster>();
        }
        front.overrideSorting = lifted;
        if (lifted) front.sortingOrder = GetComponentInParent<Canvas>().rootCanvas.sortingOrder + 1;
    }

    private IEnumerator HideHoverDelayed()
    {
        // 올라간 정보까지 마우스를 옮기는 동안 닫히지 않게 조금 더 기다린다.
        yield return new WaitForSeconds(lifted ? LiftedGrace : HoverGrace);
        hoverView.SetActive(false);
        hideHoverCoroutine = null;
    }

    public void ShowDetailView()
    {
        if (detailView == null || detailView.activeSelf) return;

        ToggleHover(false); // �� â�� ������ ȣ���� ��
        if (lifted && hoverView) hoverView.SetActive(false); // 큰 창 앞에 남지 않게 바로 닫는다.
        detailView.SetActive(true);
        
        // �ϴ� �г�(���̾ƿ� �׷�)�� ������ ���� �ʵ��� ĵ���� �ֻ������ �θ� �̵�
        Canvas rootCanvas = GetComponentInParent<Canvas>().rootCanvas;
        detailView.transform.SetParent(rootCanvas.transform, true);

        RectTransform rt = detailView.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero; // ȭ�� �߾�
        rt.SetAsLastSibling();
        
        Transform useBtnTransform = detailView.transform.Find("UseBtn"); 
        
        // if (useBtnTransform != null)
        // {
        //     Button detailUseBtn = useBtnTransform.GetComponent<Button>();
        //     
        //     // 1. ������ �ô� ī���� UseCard�� ������� �ʵ��� ���� ������ ��� �����ݴϴ�. (�ſ� �߿�?)
        //     detailUseBtn.onClick.RemoveAllListeners();
        //     
        //     // 2. '���� Ŭ���� �� ī��'�� UseCard() �Լ��� ��ư�� �����մϴ�.
        //     detailUseBtn.onClick.AddListener(() => 
        //     {
        //         UseCard(); 
        //         
        //         // �ʿ��ϴٸ� ī�带 ����� �� ������ �並 �ݴ� �ڵ嵵 ���⿡ �� �� �߰��� �� �ֽ��ϴ�.
        //         detailView.SetActive(false);
        //     });
        // }
    }

    /// <summary>열려 있는 카드 창을 모두 닫는다.</summary>
    public static void CloseAll()
    {
        foreach (PlayerCard card in FindObjectsOfType<PlayerCard>())
        {
            if (card.detailView && card.detailView.activeSelf) card.HideDetailView();
            if (card.hoverView) card.hoverView.SetActive(false);
        }
    }

    // 열린 카드 창은 캔버스로 옮겨져 있어 카드와 함께 사라지지 않는다.
    private void OnDestroy()
    {
        if (detailView) Destroy(detailView);
    }

    public void HideDetailView()
    {
        if (detailView != null)
        {
            detailView.transform.SetParent(originalDetailParent, true);
            detailView.SetActive(false);
        }
    }
    
    public void DecreaseCooldown()
    {
        if (currentCoolTime > 0)
        {
            currentCoolTime--;
        }
    }
}
