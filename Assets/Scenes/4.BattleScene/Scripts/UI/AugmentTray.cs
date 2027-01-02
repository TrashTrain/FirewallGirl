using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 획득한 증강. 시작 바에는 먼저 얻은 순서로 다섯 개까지 놓고 더 있으면 "..."을 붙인다.
/// 지도 화면에서는 같은 아이콘을 위쪽 제목 줄에 놓는다.
/// 아이콘이나 옆 손잡이를 누르면 모든 증강을 설명과 함께 보여 주는 서랍이 열린다.
/// </summary>
public sealed class AugmentTray : MonoBehaviour
{
    private const int Shown = 5, Tile = 40, Step = 46;
    private const float BattleLeft = 1396, MapLeft = 1160, DrawerWidth = 640, DrawerTop = 46, DrawerHeight = 974, Row = 132, HandleWidth = 52;

    private static readonly Color Sky = new Color32(96, 200, 255, 255);

    private RectTransform icons, drawer, list;
    private Image cover, tip;
    private TextMeshProUGUI tipText, count, empty;
    private int seen = -1;
    private bool open, onMap;
    private List<AugmentBase> saved;
    private Canvas layer;
    private Coroutine sliding;

    private float Left => onMap ? MapLeft : BattleLeft;

    /// <summary>이어한 직후에는 첫 전투가 시작될 때까지 저장 파일의 증강을 보여 준다.</summary>
    private List<AugmentBase> Owned => saved ?? (PlayerManager.instance ? PlayerManager.instance.activeAugments : None);
    private static readonly List<AugmentBase> None = new();

    public static void Attach(Transform hand) => Attach(hand.GetComponentInParent<Canvas>().rootCanvas.transform, false);
    public static void AttachToMap(Transform canvas) => Attach(canvas, true);

    private static void Attach(Transform canvas, bool map)
    {
        if (canvas.Find("AugmentTray")) return;
        var go = new GameObject("AugmentTray", typeof(RectTransform));
        var root = (RectTransform)go.transform;
        root.SetParent(canvas, false);
        root.anchorMin = Vector2.zero;
        root.anchorMax = Vector2.one;
        root.offsetMin = root.offsetMax = Vector2.zero;
        var tray = go.AddComponent<AugmentTray>();
        tray.onMap = map;
        PlayerSaveData pending = map ? PlayerStateSaveManager.instance.PendingRestoreData : null;
        if (pending != null) tray.saved = PlayerManager.LoadAugments(pending.augmentIds, pending.augmentTexts);
        tray.Build(root);
    }

    /// <summary>전투 표시보다는 위, 보상 창과 일시정지 메뉴보다는 아래에 둔다.</summary>
    private void Raise()
    {
        transform.SetAsLastSibling();
        int below = transform.GetSiblingIndex();
        foreach (string front in new[] { "Menu", "CardChoicePanel", "GameOverPanel" })
        {
            Transform other = transform.parent.Find(front);
            if (other) below = Mathf.Min(below, other.GetSiblingIndex());
        }
        transform.SetSiblingIndex(below);
    }

    private void Build(RectTransform root)
    {
        layer = gameObject.AddComponent<Canvas>();
        gameObject.AddComponent<GraphicRaycaster>();
        icons = Box(root, "Icons");
        icons.anchorMin = icons.anchorMax = icons.pivot = onMap ? Vector2.up : Vector2.zero;
        icons.anchoredPosition = new Vector2(Left, onMap ? -37 : 10);
        icons.sizeDelta = new Vector2(Shown * Step + Tile, Tile);

        cover = StoryPlayer.Panel(root, "Cover", new Color(0, 0, 0, .35f));
        cover.rectTransform.anchorMin = Vector2.zero;
        cover.rectTransform.anchorMax = Vector2.one;
        cover.rectTransform.offsetMin = cover.rectTransform.offsetMax = Vector2.zero;
        Click(cover, Toggle);

        drawer = Box(root, "Drawer");
        drawer.anchorMin = drawer.anchorMax = Vector2.one;
        drawer.pivot = new Vector2(0, 1);
        drawer.anchoredPosition = new Vector2(0, -DrawerTop);
        drawer.sizeDelta = new Vector2(DrawerWidth, DrawerHeight);
        Image back = StoryPlayer.Window(drawer, "Back", Hud.Sprite("Panel"));
        RewardCard.Put(back.rectTransform, 0, 0, DrawerWidth, DrawerHeight);
        Image fill = StoryPlayer.Panel(back.transform, "Fill", new Color32(10, 18, 46, 250));
        fill.raycastTarget = false;
        RewardCard.Put(fill.rectTransform, 4, 20, DrawerWidth - 8, DrawerHeight - 40);

        Text(back.transform, Loc.T("획득한 증강"), 44, 26, 360, 52, 36, Sky).fontStyle = FontStyles.Bold;
        count = Text(back.transform, "", 420, 26, 176, 52, 28, Color.white);
        count.alignment = TextAlignmentOptions.Right;
        empty = Text(back.transform, Loc.T("아직 얻은 증강이 없습니다."), 44, 130, 552, 44, 26, new Color32(170, 190, 230, 255));

        RectTransform view = Box(back.transform, "View");
        RewardCard.Put(view, 28, 92, DrawerWidth - 56, DrawerHeight - 116);
        view.gameObject.AddComponent<RectMask2D>();
        // 빈 곳에서도 휠로 넘길 수 있게 투명한 바탕을 둔다.
        view.gameObject.AddComponent<Image>().color = Color.clear;
        list = Box(view, "List");
        RewardCard.Put(list, 0, 0, DrawerWidth - 56, 0);
        var scroll = view.gameObject.AddComponent<ScrollRect>();
        scroll.content = list;
        scroll.viewport = view;
        scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        scroll.scrollSensitivity = 40;

        Image handle = StoryPlayer.Window(drawer, "Handle", Hud.Sprite("Chip"));
        handle.color = Sky;
        RewardCard.Put(handle.rectTransform, -HandleWidth + 3, 400, HandleWidth, 128);
        Text(handle.transform, Loc.T("증\n강"), 0, 0, HandleWidth, 128, 26, Color.white).alignment = TextAlignmentOptions.Center;
        Click(handle, Toggle);

        tip = StoryPlayer.Window(root, "Tip", Hud.Sprite("Panel"));
        tip.raycastTarget = false;
        tip.rectTransform.anchorMin = tip.rectTransform.anchorMax = onMap ? Vector2.up : Vector2.zero;
        tip.rectTransform.pivot = new Vector2(.5f, onMap ? 1 : 0);
        // 반투명한 판을 겹쳐 뒤의 버튼 글자가 비치지 않게 한다.
        Image under = StoryPlayer.Window(tip.transform, "Under", Hud.Sprite("Panel"));
        under.raycastTarget = false;
        under.rectTransform.anchorMin = Vector2.zero;
        under.rectTransform.anchorMax = Vector2.one;
        under.rectTransform.offsetMin = under.rectTransform.offsetMax = Vector2.zero;
        tipText = StoryPlayer.Label(tip.transform, 24, TextAlignmentOptions.Left, Color.white);
        tipText.enableAutoSizing = false;
        tipText.text = "";
        tip.gameObject.SetActive(false);
        cover.gameObject.SetActive(false);
        Raise();
        Refresh();
    }

    private void Update()
    {
        if (Owned.Count != seen) Refresh();
        // 펼친 채로 전투가 끝나면 보상 창에 자리를 내준다.
        if (open && UIManager.Ins && UIManager.Ins.choicePanel && UIManager.Ins.choicePanel.panel.activeInHierarchy) Toggle();
    }

    private void Refresh()
    {
        List<AugmentBase> owned = Owned;
        seen = owned.Count;
        tip.gameObject.SetActive(false);
        foreach (Transform old in icons) Destroy(old.gameObject);
        foreach (Transform old in list) Destroy(old.gameObject);

        for (int i = 0; i < Mathf.Min(Shown, seen); i++)
        {
            AugmentBase augment = owned[i];
            Image tile = AugmentIcon.Create(icons, augment, i * Step, 0, Tile);
            float middle = Left + i * Step + Tile / 2f;
            Listen(tile, EventTriggerType.PointerEnter, () => ShowTip(augment, middle));
            Listen(tile, EventTriggerType.PointerExit, () => tip.gameObject.SetActive(false));
            Click(tile, Toggle);
        }
        if (seen > Shown)
        {
            Image more = StoryPlayer.Window(icons, "More", Hud.Sprite("Chip"));
            RewardCard.Put(more.rectTransform, Shown * Step, 0, Tile, Tile);
            Text(more.transform, "...", 0, -4, Tile, Tile, 26, Color.white).alignment = TextAlignmentOptions.Center;
            Click(more, Toggle);
        }

        count.text = Loc.F($"{seen}개");
        empty.gameObject.SetActive(seen == 0);
        for (int i = 0; i < seen; i++)
        {
            float y = i * Row;
            if (i > 0)
            {
                Image rule = StoryPlayer.Panel(list, "Rule", new Color(Sky.r, Sky.g, Sky.b, .3f));
                rule.raycastTarget = false;
                RewardCard.Put(rule.rectTransform, 0, y, list.sizeDelta.x, 2);
            }
            AugmentIcon.Create(list, owned[i], 8, y + 14, 104).raycastTarget = false;
            Text(list, $"<b>{Loc.T(owned[i].augmentName)}</b>  <size=22>{RewardTable.Pale(owned[i].rank)}</size>", 130, y + 10, 444, 38, 28, Color.white);
            Text(list, RewardText.Whole(RewardText.Dark(owned[i])), 130, y + 48, 444, 78, 23, Color.white);
        }
        list.sizeDelta = new Vector2(list.sizeDelta.x, seen * Row);
    }

    private void ShowTip(AugmentBase augment, float middle)
    {
        if (open) return;
        tipText.text = $"<b><size=28>{Loc.T(augment.augmentName)}</size></b>  <size=20>{RewardTable.Pale(augment.rank)}</size>\n{RewardText.Whole(RewardText.Dark(augment))}";
        Vector2 size = tipText.GetPreferredValues(tipText.text, 440, 0);
        size.x = Mathf.Min(size.x, 440);
        tipText.rectTransform.sizeDelta = size;
        tip.rectTransform.sizeDelta = size + new Vector2(48, 36);
        tip.rectTransform.anchoredPosition = new Vector2(middle, onMap ? -92 : 70);
        tip.gameObject.SetActive(true);
    }

    private void Toggle()
    {
        open = !open;
        // 나중에 만들어지는 전투 표시가 펼친 서랍을 가리지 않게 한다.
        layer.overrideSorting = open;
        if (open) layer.sortingOrder = layer.rootCanvas.sortingOrder + 1;
        tip.gameObject.SetActive(false);
        cover.gameObject.SetActive(open);
        if (sliding != null) StopCoroutine(sliding);
        sliding = StartCoroutine(Slide(open ? -DrawerWidth : 0));
    }

    private IEnumerator Slide(float goal)
    {
        float from = drawer.anchoredPosition.x;
        for (float t = 0; t < 1; t += Time.unscaledDeltaTime / .2f)
        {
            drawer.anchoredPosition = new Vector2(Mathf.Lerp(from, goal, 1 - (1 - t) * (1 - t)), -DrawerTop);
            yield return null;
        }
        drawer.anchoredPosition = new Vector2(goal, -DrawerTop);
        sliding = null;
    }

    private static RectTransform Box(Transform parent, string label)
    {
        var rect = (RectTransform)new GameObject(label, typeof(RectTransform)).transform;
        rect.SetParent(parent, false);
        return rect;
    }

    private static TextMeshProUGUI Text(Transform parent, string value, float x, float y, float w, float h, float size, Color color)
    {
        TextMeshProUGUI text = StoryPlayer.Label(parent, size, TextAlignmentOptions.Left, color);
        text.text = value;
        RewardCard.Put(text.rectTransform, x, y, w, h);
        return text;
    }

    private static void Click(Image target, System.Action action)
    {
        var button = target.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => action());
    }

    private static void Listen(Image target, EventTriggerType type, System.Action action)
    {
        if (!target.TryGetComponent(out EventTrigger trigger)) trigger = target.gameObject.AddComponent<EventTrigger>();
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }
}
