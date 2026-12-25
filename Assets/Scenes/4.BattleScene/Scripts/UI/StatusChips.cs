using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>상태 하나. count는 남은 턴이나 스택 수이며 0이면 숫자를 붙이지 않는다.</summary>
public struct StatusInfo
{
    public Sprite icon;
    public string text;
    public bool isBuff;
    public int count;
    public StatusInfo(Sprite icon, string text, bool isBuff, int count = 0)
    {
        this.icon = icon; this.text = text; this.isBuff = isBuff; this.count = count;
    }
}

/// <summary>체력 바 아래에 상태마다 칸 하나씩을 놓는다. 가리키면 설명이 나온다.</summary>
public sealed class StatusChips : MonoBehaviour
{
    private const float Size = 50, Gap = 6, TipWidth = 340;
    private static readonly Color Buff = new Color32(96, 190, 255, 255), Debuff = new Color32(255, 120, 104, 255);

    private sealed class Chip
    {
        public RectTransform root;
        public Image frame, icon, badge;
        public TextMeshProUGUI count;
        public StatusInfo info;
    }

    private readonly List<Chip> chips = new();
    private RectTransform row;
    private Image tip;
    private TextMeshProUGUI tipText;
    private Sprite defaultBuff, defaultDebuff;
    private Chip pointed;

    public static StatusChips Attach(Transform healthBar, Sprite buff, Sprite debuff)
    {
        var go = new GameObject("Status chips", typeof(RectTransform));
        go.transform.SetParent(healthBar, false);
        var chips = go.AddComponent<StatusChips>();
        chips.row = (RectTransform)go.transform;
        chips.row.anchorMin = chips.row.anchorMax = chips.row.pivot = new Vector2(0, .5f);
        chips.row.anchoredPosition = new Vector2(0, -44);
        chips.row.sizeDelta = Vector2.zero;
        chips.defaultBuff = buff;
        chips.defaultDebuff = debuff;
        return chips;
    }

    public void Show(List<StatusInfo> states)
    {
        while (chips.Count < states.Count) chips.Add(Create());
        for (int i = 0; i < chips.Count; i++)
        {
            var chip = chips[i];
            bool on = i < states.Count;
            if (!on && pointed == chip) Leave();
            chip.root.gameObject.SetActive(on);
            if (!on) continue;
            var info = chip.info = states[i];
            chip.root.anchoredPosition = new Vector2(Size / 2 + i * (Size + Gap), 0);
            chip.frame.color = info.isBuff ? Buff : Debuff;
            chip.icon.sprite = info.icon ? info.icon : info.isBuff ? defaultBuff : defaultDebuff;
            chip.badge.gameObject.SetActive(info.count > 0);
            chip.badge.color = info.isBuff ? new Color32(46, 120, 220, 255) : new Color32(206, 62, 46, 255);
            chip.count.text = info.count.ToString();
            if (pointed == chip) Point(chip);
        }
    }

    private Chip Create()
    {
        var chip = new Chip { frame = StoryPlayer.Window(row, "Status", Hud.Sprite("Chip")) };
        chip.root = chip.frame.rectTransform;
        chip.root.sizeDelta = new Vector2(Size, Size);
        chip.icon = StoryPlayer.Panel(chip.root, "Icon", Color.white);
        chip.icon.raycastTarget = false;
        chip.icon.preserveAspect = true;
        chip.icon.rectTransform.sizeDelta = new Vector2(Size - 14, Size - 14);
        chip.badge = StoryPlayer.Panel(chip.root, "Badge", Color.white);
        chip.badge.raycastTarget = false;
        StoryPlayer.Place(chip.badge.rectTransform, new Vector2(1, 0), new Vector2(-7, 5), new Vector2(26, 24));
        chip.count = StoryPlayer.Label(chip.badge.transform, 20, TextAlignmentOptions.Center, Color.white);
        chip.count.rectTransform.sizeDelta = new Vector2(26, 24);
        var trigger = chip.root.gameObject.AddComponent<EventTrigger>();
        Listen(trigger, EventTriggerType.PointerEnter, () => Point(chip));
        Listen(trigger, EventTriggerType.PointerExit, Leave);
        return chip;
    }

    private static void Listen(EventTrigger trigger, EventTriggerType type, System.Action action)
    {
        var entry = new EventTrigger.Entry { eventID = type };
        entry.callback.AddListener(_ => action());
        trigger.triggers.Add(entry);
    }

    private void Point(Chip chip)
    {
        pointed = chip;
        if (!tip)
        {
            tip = StoryPlayer.Window(row, "Tip", Hud.Sprite("Panel"));
            tip.raycastTarget = false;
            tip.rectTransform.pivot = new Vector2(0, 1);
            tipText = StoryPlayer.Label(tip.transform, 22, TextAlignmentOptions.Center, Color.white);
            tipText.enableAutoSizing = false;
        }
        tipText.text = chip.info.text;
        Vector2 size = tipText.GetPreferredValues(chip.info.text, TipWidth, 0);
        size.x = Mathf.Min(size.x, TipWidth);
        tipText.rectTransform.sizeDelta = size;
        // 화면 오른쪽 끝에 있는 적의 설명은 왼쪽으로 당긴다.
        var screen = (RectTransform)GetComponentInParent<Canvas>().rootCanvas.transform;
        float x = chip.root.anchoredPosition.x - Size / 2, right = screen.InverseTransformPoint(row.TransformPoint(new Vector3(x + size.x + 44, 0))).x;
        x -= Mathf.Max(0, right - screen.rect.xMax + 16);
        StoryPlayer.Place(tip.rectTransform, new Vector2(0, .5f), new Vector2(x, -Size / 2 - 10), size + new Vector2(44, 28));
        tip.transform.SetAsLastSibling();
        tip.gameObject.SetActive(true);
    }

    private void Leave()
    {
        pointed = null;
        if (tip) tip.gameObject.SetActive(false);
    }

    private void OnDisable() => Leave();
}
