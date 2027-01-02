using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 덱 구성 화면. 왼쪽에 가진 카드, 오른쪽에 가리킨 카드의 정보, 아래에 덱 열 장을 놓는다.
/// 덱 구성 씬과 튜토리얼이 같은 화면을 쓰도록 실행할 때 만든다.
/// </summary>
public sealed class DeckScreen
{
    private const float DeckHeight = 268, Gap = 6, ListWidth = 1420, InfoWidth = 490, SlotWidth = 154, SlotHeight = 150;
    private static readonly CardType[] Types = { CardType.Vaccine, CardType.Patch, CardType.Root, CardType.Special };
    private static readonly Color Sub = new Color32(86, 98, 136, 255), Blank = new Color32(232, 237, 250, 255), BlankText = new Color32(120, 134, 172, 255);

    private readonly DeckManager deck;
    private readonly Sprite frame;
    private readonly Transform grid;
    private readonly RectTransform list, info, bottom;
    private readonly ScrollRect scroll;
    private readonly Button confirm;
    private readonly TextMeshProUGUI count, need, hint;
    private readonly TextMeshProUGUI[] typeCounts = new TextMeshProUGUI[Types.Length];
    private readonly RawImage art;
    private readonly List<(Image back, TextMeshProUGUI text, Color color)> tabs = new();
    private Transform slots, details;
    private List<DeckTile> tiles;
    private DeckTile shown;

    public DeckScreen(DeckManager deck, Sprite frame)
    {
        this.deck = deck;
        this.frame = frame;
        grid = deck.collectionContainer;
        scroll = grid.GetComponentInParent<ScrollRect>();

        // 위쪽은 화면 높이에 맞춰 늘어나고 아래의 덱은 높이가 일정하다.
        var top = (RectTransform)scroll.transform.parent;
        Hide(top);
        top.anchorMin = Vector2.zero;
        top.anchorMax = Vector2.one;
        top.offsetMin = new Vector2(0, DeckHeight + Gap);
        top.offsetMax = Vector2.zero;
        list = Window(top, Loc.T("가진 카드"), 0, ListWidth, out _);
        info = Window(top, Loc.T("카드 정보"), 1920 - InfoWidth, InfoWidth, out _);
        BuildList();

        art = new GameObject("Art", typeof(RectTransform)).AddComponent<RawImage>();
        art.transform.SetParent(info, false);
        art.raycastTarget = false;
        art.rectTransform.anchorMin = Vector2.zero;
        art.rectTransform.anchorMax = Vector2.one;
        art.rectTransform.offsetMin = new Vector2(20, 510);
        art.rectTransform.offsetMax = new Vector2(-20, -56);
        hint = DeckTile.Text(info, "", 0, 0, 0, 0, 24, DeckTile.Blue, true, TextAlignmentOptions.Center);
        hint.rectTransform.anchorMin = hint.rectTransform.anchorMax = hint.rectTransform.pivot = new Vector2(.5f, 0);
        hint.rectTransform.anchoredPosition = new Vector2(0, 18);
        hint.rectTransform.sizeDelta = new Vector2(InfoWidth - 50, 40);

        var area = (RectTransform)deck.selectedContainer;
        Hide(area);
        if (area.TryGetComponent(out LayoutGroup layout)) layout.enabled = false;
        area.sizeDelta = new Vector2(area.sizeDelta.x, DeckHeight);
        bottom = Window(area, "", 0, 1920, out count);
        // 덱에 든 속성별 장수
        for (int i = 0; i < Types.Length; i++)
        {
            (string name, Color color) = RewardCard.Kind(Types[i]);
            float x = 24 + i * 230;
            DeckTile.Box(bottom, x, 60, 26, 26, color);
            typeCounts[i] = DeckTile.Text(bottom, name, x + 36, 53, 180, 40, 26, DeckTile.Ink, true);
        }
        need = DeckTile.Text(bottom, "", 1652, 96, 244, 40, 24, DeckTile.Up, true, TextAlignmentOptions.Center);

        confirm = FindConfirm();
        var button = (RectTransform)confirm.transform;
        button.anchorMin = button.anchorMax = button.pivot = new Vector2(1, 0);
        button.anchoredPosition = new Vector2(-24, 22);
        button.sizeDelta = new Vector2(244, 90);
        ColorBlock colors = confirm.colors;
        colors.disabledColor = new Color(.55f, .55f, .62f, .8f);
        confirm.colors = colors;
    }

    private Button FindConfirm()
    {
        foreach (Button button in deck.selectedContainer.parent.GetComponentsInChildren<Button>(true))
            for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
                if (button.onClick.GetPersistentMethodName(i) == nameof(DeckManager.OnConfirmClicked)) return button;
        throw new MissingReferenceException("DeckConfirmBtn");
    }

    // 씬에 놓인 예전 창 그림과 제목은 감추고 자리와 입력 제어(CanvasGroup)만 쓴다.
    private static void Hide(RectTransform area)
    {
        if (area.TryGetComponent(out Image image)) image.enabled = false;
        foreach (Transform child in area)
            if (child.GetComponent<TMP_Text>()) child.gameObject.SetActive(false);
    }

    private RectTransform Window(RectTransform parent, string title, float x, float width, out TextMeshProUGUI label)
    {
        Image image = StoryPlayer.Window(parent, "Window", frame);
        image.pixelsPerUnitMultiplier = 1 / 2f; // 도트 한 칸을 두 배로 키운다.
        RectTransform rect = image.rectTransform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = new Vector2(0, 1);
        rect.offsetMin = new Vector2(x, 0);
        rect.offsetMax = new Vector2(x + width, 0);
        label = DeckTile.Text(rect, title, 18, 3, width - 140, 38, 26, Color.white);
        return rect;
    }

    // ── 가진 카드 ────────────────────────────────────────────────

    private void BuildList()
    {
        for (int i = 0; i <= Types.Length; i++)
        {
            int index = i;
            Color color = i == 0 ? DeckTile.Ink : RewardCard.Kind(Types[i - 1]).color;
            Image edge = DeckTile.Box(list, 24 + i * 158, 54, 150, 50, color);
            edge.raycastTarget = true;
            edge.gameObject.AddComponent<Button>().onClick.AddListener(() => { GameAudio.Play("card_pick"); Filter(index); });
            Image back = DeckTile.Box(edge.transform, 3, 3, 144, 44, Color.white);
            tabs.Add((back, DeckTile.Text(edge.transform, "", 6, 3, 138, 44, 24, color, true, TextAlignmentOptions.Center), color));
        }

        var area = (RectTransform)scroll.transform;
        area.SetParent(list, false);
        area.anchorMin = Vector2.zero;
        area.anchorMax = Vector2.one;
        area.offsetMin = new Vector2(24, 14);
        area.offsetMax = new Vector2(-10, -114);
        scroll.viewport.offsetMin = Vector2.zero;
        scroll.viewport.offsetMax = new Vector2(-14, 0);
        scroll.scrollSensitivity = 40;
        scroll.verticalScrollbarVisibility = ScrollRect.ScrollbarVisibility.AutoHide;
        var bar = (RectTransform)scroll.verticalScrollbar.transform;
        bar.sizeDelta = new Vector2(10, 0);

        var cells = grid.GetComponent<GridLayoutGroup>();
        cells.cellSize = new Vector2(DeckTile.Width, DeckTile.Height);
        cells.spacing = new Vector2(8, 10);
        cells.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
        cells.constraintCount = 5;
    }

    public DeckTile AddCard(CardObject data) => DeckTile.Create(grid, data, Show, deck.OnCardClicked);

    public void Begin(List<DeckTile> all, DeckTile first)
    {
        tiles = all;
        for (int i = 0; i < tabs.Count; i++)
        {
            int index = i;
            int have = i == 0 ? all.Count : all.FindAll(tile => tile.Data.cardType == Types[index - 1]).Count;
            tabs[i].text.text = $"{(i == 0 ? Loc.T("전체") : RewardCard.Kind(Types[i - 1]).name)} {have}";
        }
        Filter(0);
        Show(first);
    }

    private void Filter(int index)
    {
        for (int i = 0; i < tabs.Count; i++)
        {
            tabs[i].back.color = i == index ? tabs[i].color : Color.white;
            tabs[i].text.color = i == index ? Color.white : tabs[i].color;
        }
        foreach (DeckTile tile in tiles) tile.gameObject.SetActive(index == 0 || tile.Data.cardType == Types[index - 1]);
        scroll.verticalNormalizedPosition = 1;
    }

    // ── 카드 정보 ────────────────────────────────────────────────

    private void Show(DeckTile tile)
    {
        if (shown) shown.SetHot(false);
        shown = tile;
        tile.SetHot(true);
        CardObject card = tile.Data;

        ShowArt(card.cardType);
        if (details) { details.gameObject.SetActive(false); Object.Destroy(details.gameObject); }
        var made = new GameObject("Details", typeof(RectTransform));
        details = made.transform;
        details.SetParent(info, false);
        var rect = (RectTransform)details;
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(24, 64);
        rect.sizeDelta = new Vector2(InfoWidth - 48, 436);

        const float width = InfoWidth - 48;
        (string name, Color color) = RewardCard.Kind(card.cardType);
        Tag(name, color, 0);
        Tag(RewardTable.Name(card.rank), RewardTable.Tint(card.rank), 112);
        DeckTile.Text(details, Loc.T("코스트"), width - 176, 0, 116, 48, 26, DeckTile.Ink, true, TextAlignmentOptions.Right);
        DeckTile.Cost(details, card.cost, width - 48, 0, 48);
        DeckTile.Text(details, card.Name, 0, 58, width, 60, 40, DeckTile.Ink, true);

        List<RewardText.Line> lines = RewardText.Of(card);
        for (int i = 0; i < lines.Count; i++)
        {
            RewardText.Line line = lines[i];
            float y = 126 + i * 104;
            Color tone = line.up ? DeckTile.Up : DeckTile.Down;
            if (i > 0) DeckTile.Box(details, 0, y - 1, width, 2, DeckTile.Line);
            bool number = line.value != "";
            DeckTile.Text(details, line.up ? "▲" : "▼", 0, y, 34, 104, 24, tone);
            DeckTile.Text(details, RewardText.Whole(line.text), 38, y + 6, width - 38 - (number ? 116 : 0), 92, 28, DeckTile.Ink, true);
            if (number) DeckTile.Text(details, line.value, width - 110, y, 110, 104, 40, tone, true, TextAlignmentOptions.Right);
        }
        DeckTile.Text(details, RewardText.Whole(Loc.T(card.description)), 0, 342, width, 92, 22, Sub, true, TextAlignmentOptions.TopLeft);
        UpdateHint();
    }

    private void Tag(string text, Color color, float x)
    {
        Image back = DeckTile.Box(details, x, 4, 104, 40, color);
        DeckTile.Text(back.transform, text, 4, 0, 96, 40, 24, Color.white, true, TextAlignmentOptions.Center);
    }

    // 세로로 긴 일러스트에서 창의 비율에 맞는 만큼만 잘라 보여 준다. 화면이 낮아 자리가 없으면 감춘다.
    private void ShowArt(CardType type)
    {
        var sprite = Resources.Load<Sprite>("CardIllustrations/" + type);
        Vector2 size = art.rectTransform.rect.size;
        art.enabled = sprite && size.y > 60;
        if (!art.enabled) return;
        Rect from = sprite.textureRect;
        float height = Mathf.Min(from.height, from.width * size.y / size.x), y = from.y + (from.height - height) * .7f;
        art.texture = sprite.texture;
        art.uvRect = new Rect(from.x / sprite.texture.width, y / sprite.texture.height, from.width / sprite.texture.width, height / sprite.texture.height);
    }

    private void UpdateHint() =>
        hint.text = deck.InDeck(shown) ? Loc.T("누르면 덱에서 뺍니다") : deck.Full ? Loc.T("덱이 가득 찼습니다") : Loc.T("누르면 덱에 넣습니다");

    // ── 내 덱 ────────────────────────────────────────────────────

    public void Refresh(List<DeckTile> chosen)
    {
        foreach (DeckTile tile in tiles) tile.SetChosen(chosen.Contains(tile));
        count.text = Loc.F($"내 덱  {chosen.Count} / {deck.maxDeckSize}");
        int left = deck.maxDeckSize - chosen.Count;
        need.text = left > 0 ? Loc.F($"{left}장 더 고르세요") : "";
        confirm.interactable = left == 0;
        for (int i = 0; i < Types.Length; i++)
        {
            int have = chosen.FindAll(tile => tile.Data.cardType == Types[i]).Count;
            typeCounts[i].text = $"{RewardCard.Kind(Types[i]).name} {have}";
            typeCounts[i].color = have > 0 ? DeckTile.Ink : BlankText;
        }

        if (slots) { slots.gameObject.SetActive(false); Object.Destroy(slots.gameObject); }
        slots = new GameObject("Slots", typeof(RectTransform)).transform;
        slots.SetParent(bottom, false);
        RewardCard.Put((RectTransform)slots, 24, 100, 1620, SlotHeight);
        for (int i = 0; i < deck.maxDeckSize; i++) Slot(i, i < chosen.Count ? chosen[i] : null);
        UpdateHint();
    }

    private void Slot(int index, DeckTile tile)
    {
        CardObject card = tile ? tile.Data : null;
        Color color = card ? RewardCard.Kind(card.cardType).color : DeckTile.Line;
        Image edge = DeckTile.Box(slots, index * (SlotWidth + 8), 0, SlotWidth, SlotHeight, color);
        DeckTile.Box(edge.transform, 3, card ? 11 : 3, SlotWidth - 6, SlotHeight - (card ? 14 : 6), card ? Color.white : Blank);
        if (!card)
        {
            DeckTile.Text(edge.transform, Loc.T("빈 칸"), 6, 0, SlotWidth - 12, SlotHeight, 22, BlankText, false, TextAlignmentOptions.Center);
            return;
        }
        DeckTile.Text(edge.transform, RewardText.Whole(card.Name), 8, 14, SlotWidth - 16, 64, 22, DeckTile.Ink, true, TextAlignmentOptions.Center);
        DeckTile.Text(edge.transform, Stat(card.PositiveName, card.positiveStatValue), 6, 82, SlotWidth - 12, 30, 20, DeckTile.Up, true, TextAlignmentOptions.Center);
        DeckTile.Text(edge.transform, Stat(card.NegativeName, card.negativeStatValue), 6, 112, SlotWidth - 12, 30, 20, DeckTile.Down, true, TextAlignmentOptions.Center);

        edge.raycastTarget = true;
        var trigger = edge.gameObject.AddComponent<EventTrigger>();
        On(trigger, EventTriggerType.PointerEnter, () => Show(tile));
        On(trigger, EventTriggerType.PointerClick, () => deck.OnCardClicked(tile));
    }

    private static string Stat(string name, int value) => value == 0 ? name : $"{name} {value:+#;-#}";

    private static void On(EventTrigger trigger, EventTriggerType type, System.Action act)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => act());
        trigger.triggers.Add(entry);
    }
}
