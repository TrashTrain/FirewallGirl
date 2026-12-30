using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>덱 구성 화면의 카드 한 칸. 이름, 코스트, 오르는 수치와 내려가는 수치를 보여 준다.</summary>
public sealed class DeckTile : MonoBehaviour, IPointerEnterHandler, IPointerClickHandler
{
    public const float Width = 268, Height = 158;

    internal static readonly Color Ink = new Color32(22, 32, 74, 255), Line = new Color32(184, 196, 226, 255), Blue = new Color32(56, 72, 220, 255),
        HotPaper = new Color32(220, 232, 255, 255), Up = new Color32(226, 78, 58, 255), Down = new Color32(65, 82, 229, 255), Gold = new Color32(255, 214, 92, 255);

    public CardObject Data { get; private set; }

    private Action<DeckTile> hovered, clicked;
    private Image paper;
    private GameObject check;
    private RectTransform title;
    private bool chosen, hot;

    public static DeckTile Create(Transform parent, CardObject data, Action<DeckTile> hovered, Action<DeckTile> clicked)
    {
        Image edge = StoryPlayer.Panel(parent, data.name, Line);
        var tile = edge.gameObject.AddComponent<DeckTile>();
        tile.Data = data;
        tile.hovered = hovered;
        tile.clicked = clicked;
        tile.Build();
        return tile;
    }

    private void Build()
    {
        paper = Box(transform, 0, 0, 0, 0, Color.white);
        paper.rectTransform.anchorMin = Vector2.zero;
        paper.rectTransform.anchorMax = Vector2.one;
        Box(transform, 6, 6, Width - 12, 8, RewardCard.Kind(Data.cardType).color);
        title = Text(transform, Data.Name, 16, 20, Width - 74, 40, 24, Ink, true).rectTransform;
        Cost(transform, Data.cost, Width - 50, 20, 40);
        Stat(66, Data.PositiveName, Data.positiveStatValue, true);
        Stat(108, Data.NegativeName, Data.negativeStatValue, false);

        Image mark = Box(transform, Width - 86, 24, 32, 32, Blue);
        Stroke(mark.transform, new Vector2(-6, -3), 11, -45);
        Stroke(mark.transform, new Vector2(3, 0), 20, 45);
        check = mark.gameObject;
        SetChosen(false);
    }

    private void Stat(float y, string label, int value, bool up)
    {
        Color color = up ? Up : Down;
        Text(transform, up ? "▲" : "▼", 16, y, 26, 40, 18, color);
        Text(transform, label, 44, y, Width - 60 - (value != 0 ? 64 : 0), 40, 24, Ink, true);
        if (value != 0) Text(transform, value.ToString("+#;-#"), Width - 80, y, 64, 40, 30, color, true, TextAlignmentOptions.Right);
    }

    private static void Stroke(Transform parent, Vector2 at, float length, float angle)
    {
        Image line = StoryPlayer.Panel(parent, "Stroke", Color.white);
        line.raycastTarget = false;
        StoryPlayer.Place(line.rectTransform, Vector2.one / 2, at, new Vector2(length, 5));
        line.rectTransform.localEulerAngles = new Vector3(0, 0, angle);
    }

    public void SetChosen(bool value)
    {
        chosen = value;
        check.SetActive(value);
        title.sizeDelta = new Vector2(Width - (value ? 108 : 74), 40);
        Paint();
    }

    private void Paint()
    {
        GetComponent<Image>().color = hot ? Ink : chosen ? Blue : Line;
        paper.color = chosen ? HotPaper : Color.white;
        float line = hot ? 6 : chosen ? 5 : 3;
        paper.rectTransform.offsetMin = new Vector2(line, line);
        paper.rectTransform.offsetMax = new Vector2(-line, -line);
    }

    /// <summary>정보 창에 나온 카드의 테두리를 진하게 한다.</summary>
    public void SetHot(bool value)
    {
        hot = value;
        Paint();
    }

    public void OnPointerEnter(PointerEventData e) => hovered(this);
    public void OnPointerClick(PointerEventData e) => clicked(this);

    // ── 화면을 만드는 도구 ───────────────────────────────────────

    internal static Image Box(Transform parent, float x, float y, float w, float h, Color color)
    {
        Image image = StoryPlayer.Panel(parent, "Box", color);
        image.raycastTarget = false;
        RewardCard.Put(image.rectTransform, x, y, w, h);
        return image;
    }

    internal static TextMeshProUGUI Text(Transform parent, string value, float x, float y, float w, float h, float size, Color color, bool bold = false,
        TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        TextMeshProUGUI text = StoryPlayer.Label(parent, size, align, color);
        text.text = value;
        if (bold) text.fontStyle = FontStyles.Bold;
        RewardCard.Put(text.rectTransform, x, y, w, h);
        return text;
    }

    internal static void Cost(Transform parent, int cost, float x, float y, float size)
    {
        Image back = Box(parent, x, y, size, size, Ink);
        Text(back.transform, cost.ToString(), 0, 0, size, size, size * .7f, Gold, true, TextAlignmentOptions.Center);
    }
}
