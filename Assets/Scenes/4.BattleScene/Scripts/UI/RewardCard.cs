using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>보상 창의 한 줄. 카드 한 장이나 증강 하나를 보여 준다.</summary>
public sealed class RewardCard : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public const float Width = 1328, Height = 212;

    private static readonly Color Ink = new Color32(22, 32, 74, 255), Line = new Color32(184, 196, 226, 255), Hot = new Color32(56, 72, 220, 255),
        HotPaper = new Color32(220, 232, 255, 255);

    private Image edge, paper;
    private Transform content;

    public static RewardCard Create(Transform window, float x, float y)
    {
        Image edge = StoryPlayer.Panel(window, "RewardCard", Line);
        Put(edge.rectTransform, x, y, Width, Height);
        var card = edge.gameObject.AddComponent<RewardCard>();
        card.edge = edge;
        card.paper = StoryPlayer.Panel(edge.transform, "Paper", Color.white);
        card.paper.raycastTarget = false;
        card.paper.rectTransform.anchorMin = Vector2.zero;
        card.paper.rectTransform.anchorMax = Vector2.one;
        card.Paint(false);
        return card;
    }

    public void SetupCardReward(CardObject card)
    {
        Clear();
        (string kind, Color color) = Kind(card.cardType);
        Image icon = StoryPlayer.Panel(content, "Icon", Color.white);
        icon.sprite = Resources.Load<Sprite>("CardIcons/" + card.cardType);
        Put(icon.rectTransform, 32, 42, 128, 128);
        Text(kind, 200, 36, 90, 44, 32, color, true);
        Tag(card.rank, 300, 40);
        Text(card.Name, 200, 96, 390, 64, 42, Ink, true);
        Effects(RewardText.Of(card), 620, 530);
        Text(Loc.T("코스트"), 1190, 48, 110, 36, 24, Ink, true, TextAlignmentOptions.Center);
        Text(card.cost.ToString(), 1190, 88, 110, 76, 56, Ink, true, TextAlignmentOptions.Center);
    }

    public void SetupAugmentCard(AugmentBase augment)
    {
        Clear();
        AugmentIcon.Create(content, augment, 32, 42, 128);
        Tag(augment.rank, 200, 40);
        Text(Loc.T(augment.augmentName), 200, 96, 390, 64, 42, Ink, true);
        Effects(RewardText.Of(augment), 620, 676);
    }

    private void Clear()
    {
        // Destroy는 프레임 끝에 일어나므로 먼저 감춘다.
        if (content) { content.gameObject.SetActive(false); Destroy(content.gameObject); }
        var made = new GameObject("Content", typeof(RectTransform));
        content = made.transform;
        content.SetParent(transform, false);
        Put((RectTransform)content, 0, 0, Width, Height);
        Paint(false);
    }

    private void Effects(List<RewardText.Line> lines, float x, float width)
    {
        float tall = lines.Count == 1 ? 172 : 86;
        for (int i = 0; i < lines.Count; i++)
        {
            RewardText.Line line = lines[i];
            float y = 20 + i * tall;
            Color color = line.up ? new Color32(226, 78, 58, 255) : new Color32(65, 82, 229, 255);
            if (i > 0)
            {
                Image rule = StoryPlayer.Panel(content, "Rule", new Color32(204, 213, 238, 255));
                Put(rule.rectTransform, x, y - 1, width, 2);
            }
            Text(line.up ? "▲" : "▼", x, y, 40, tall, 26, color);
            bool number = line.value != "";
            Text(RewardText.Whole(line.text), x + 48, y + 4, width - 48 - (number ? 116 : 0), tall - 8, 28, Ink, true);
            if (number) Text(line.value, x + width - 110, y, 110, tall, 42, color, true, TextAlignmentOptions.Right);
        }
    }

    private void Tag(AugmentRank rank, float x, float y)
    {
        Image back = StoryPlayer.Panel(content, "Rank", RewardTable.Tint(rank));
        Put(back.rectTransform, x, y, 92, 36);
        TextMeshProUGUI text = Text(RewardTable.Name(rank), x, y, 92, 36, 22, Color.white, true, TextAlignmentOptions.Center);
        text.transform.SetAsLastSibling();
    }

    private TextMeshProUGUI Text(string value, float x, float y, float w, float h, float size, Color color, bool bold = false,
        TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        TextMeshProUGUI text = StoryPlayer.Label(content, size, align, color);
        text.text = value;
        if (bold) text.fontStyle = FontStyles.Bold;
        Put(text.rectTransform, x, y, w, h);
        return text;
    }

    internal static (string name, Color color) Kind(CardType type) => type switch
    {
        CardType.Vaccine => (Loc.T("백신"), new Color32(216, 104, 12, 255)),
        CardType.Patch => (Loc.T("패치"), new Color32(47, 154, 80, 255)),
        CardType.Root => (Loc.T("루트"), new Color32(125, 82, 200, 255)),
        _ => (Loc.T("특수"), new Color32(168, 120, 0, 255)),
    };

    public void OnPointerEnter(PointerEventData e) => Paint(true);
    public void OnPointerExit(PointerEventData e) => Paint(false);

    private void Paint(bool hot)
    {
        edge.color = hot ? Hot : Line;
        paper.color = hot ? HotPaper : Color.white;
        float line = hot ? 5 : 3;
        paper.rectTransform.offsetMin = new Vector2(line, line);
        paper.rectTransform.offsetMax = new Vector2(-line, -line);
    }

    /// <summary>부모의 왼쪽 위를 기준으로 놓는다.</summary>
    internal static void Put(RectTransform rect, float x, float y, float w, float h)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(w, h);
    }
}
