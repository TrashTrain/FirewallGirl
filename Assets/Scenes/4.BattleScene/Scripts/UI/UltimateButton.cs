using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>왼쪽 아래, 턴 종료 버튼과 같은 높이에 놓는 필살기 게이지. 다 차면 누를 수 있다.</summary>
public sealed class UltimateButton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    private const string HintKey = "UltimateHint"; // 처음 다 찼을 때의 안내를 보여 주었는지
    private const float Left = 24, Top = 910, Width = 340, Height = 84, Bar = 244, HintTime = 6;
    private static readonly Color Sky = new Color32(96, 200, 255, 255), Gold = new Color32(255, 214, 92, 255),
        Empty = new Color32(52, 62, 150, 255);

    /// <summary>전투 화면에 떠 있는 게이지 칸. 카드 정보가 이 칸을 피해 올라간다.</summary>
    public static RectTransform Area { get; private set; }

    private Button button;
    private Image frame, bar;
    private TextMeshProUGUI state, tipText;
    private Image tip;
    private float shown;
    private bool hovering;
    private Coroutine hint;

    /// <summary>조합 칸 바로 위에 겹쳐, 보상 창과 메뉴보다는 아래에 둔다.</summary>
    public static void Attach(Transform panel)
    {
        if (TutorialManager.instance) return;
        Transform canvas = panel.GetComponentInParent<Canvas>().rootCanvas.transform;
        while (panel.parent != canvas) panel = panel.parent;
        Image frame = StoryPlayer.Window(canvas, "Ultimate", Hud.Sprite("Chip"));
        frame.transform.SetSiblingIndex(panel.GetSiblingIndex() + 1);
        // 턴 종료 버튼처럼 화면 가운데를 기준으로 놓아 비율이 달라도 높이가 맞는다.
        frame.rectTransform.pivot = new Vector2(0, 1);
        StoryPlayer.Place(frame.rectTransform, new Vector2(0, .5f), new Vector2(Left, 540 - Top), new Vector2(Width, Height));
        frame.gameObject.AddComponent<UltimateButton>().Build(frame);
    }

    /// <summary>아이의 일러스트. 메인 화면 오른쪽과 같은 그림이다.</summary>
    internal static Sprite Art => Resources.Load<Sprite>("Characters/AI_Transform");

    private void Build(Image back)
    {
        frame = back;
        Area = back.rectTransform;
        button = gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(() => PlayerManager.instance.UseUltimate());

        Image plate = Box("Plate", new Color32(65, 82, 229, 255), 8, 8, 68, 68);
        Sprite art = Art;
        float unit = art.rect.height / 480;
        Image face = Box("Face", Color.white, 8, 8, 68, 68);
        face.sprite = Sprite.Create(art.texture, new Rect(215 * unit, 250 * unit, 110 * unit, 110 * unit), Vector2.one * .5f, 100, 0, SpriteMeshType.FullRect);
        face.transform.SetSiblingIndex(plate.transform.GetSiblingIndex() + 1);

        Text(Loc.T("긴급 방수"), 84, 8, 134, 40, 26, TextAlignmentOptions.Left);
        state = Text("", 220, 8, 106, 40, 22, TextAlignmentOptions.Right);
        Box("Empty", Empty, 82, 52, Bar, 20);
        bar = Box("Charge", Sky, 82, 52, 0, 20);

        tip = StoryPlayer.Window(transform, "Tip", Hud.Sprite("Panel"));
        tip.raycastTarget = false;
        tip.rectTransform.pivot = Vector2.zero;
        Image under = StoryPlayer.Window(tip.transform, "Under", Hud.Sprite("Panel"));
        under.raycastTarget = false;
        under.rectTransform.anchorMin = Vector2.zero;
        under.rectTransform.anchorMax = Vector2.one;
        under.rectTransform.offsetMin = under.rectTransform.offsetMax = Vector2.zero;
        tipText = StoryPlayer.Label(tip.transform, 24, TextAlignmentOptions.Left, Color.white);
        tipText.enableAutoSizing = false;
        tip.gameObject.SetActive(false);

        shown = PlayerManager.instance.UltimateCharge;
        Refresh();
    }

    private void Update() => Refresh();

    private void Refresh()
    {
        PlayerManager player = PlayerManager.instance;
        if (!player) return;
        shown = Mathf.MoveTowards(shown, player.UltimateCharge, 120 * Time.unscaledDeltaTime);
        bool ready = player.UltimateReady;
        button.interactable = ready;
        bar.rectTransform.sizeDelta = new Vector2(Bar * shown / PlayerManager.UltimateFull, 20);
        // 다 차면 금빛으로 천천히 밝아졌다 어두워진다.
        Color tint = ready ? Color.Lerp(Gold, Color.white, .25f - .25f * Mathf.Cos(Time.unscaledTime * 4)) : Sky;
        frame.color = bar.color = tint;
        state.color = ready ? Gold : Color.white;
        state.text = ready ? Loc.T("사용 가능") : $"{player.UltimateCharge}%";
        if (ready && hint == null && PlayerPrefs.GetInt(HintKey) == 0) hint = StartCoroutine(Hint());
        bool open = hovering || hint != null;
        if (tip.gameObject.activeSelf != open) tip.gameObject.SetActive(open);
        if (open) ShowTip(player, ready);
    }

    private IEnumerator Hint()
    {
        PlayerPrefs.SetInt(HintKey, 1);
        for (float t = 0; t < HintTime && PlayerManager.instance.UltimateReady; t += Time.unscaledDeltaTime) yield return null;
        hint = null;
    }

    private void ShowTip(PlayerManager player, bool ready)
    {
        // 보스가 능력치를 가리는 동안에는 지금 피해도 알려 주지 않는다.
        bool hidden = BossUnrendered.GraphicChangeLevel >= 1 || CombinationPanel.Current && CombinationPanel.Current.Obscured;
        string now = hidden ? "???" : player.UltimateDamage.ToString();
        string text = $"<b><size=28>{Loc.T("긴급 방수")}</size></b>\n" +
            Loc.F($"모든 적에게 방어력을 무시하고 <color=#FF8A76>{PlayerManager.UltimateBase} + 공격력의 {PlayerManager.UltimateRate}배</color> 피해 (지금 {now})") + "\n" +
            Loc.F($"<color=#8FB0FF>다음 턴 코스트 -{PlayerManager.UltimateCostLoss}</color>") +
            "\n<size=21><color=#FFD65C>" + (ready ? Loc.T("눌러서 사용합니다.") : Loc.T("카드를 조합하거나 적을 쓰러뜨리면 찹니다.")) + "</color></size>";
        text = RewardText.Whole(text);
        if (tipText.text == text) return;
        tipText.text = text;
        Vector2 size = tipText.GetPreferredValues(text, 440, 0);
        size.x = Mathf.Min(size.x, 440);
        tipText.rectTransform.sizeDelta = size;
        StoryPlayer.Place(tip.rectTransform, new Vector2(0, 1), new Vector2(0, 8), size + new Vector2(48, 36));
    }

    public void OnPointerEnter(PointerEventData _) => hovering = true;
    public void OnPointerExit(PointerEventData _) => hovering = false;

    private Image Box(string label, Color color, float x, float y, float width, float height)
    {
        Image box = StoryPlayer.Panel(transform, label, color);
        box.raycastTarget = false;
        RewardCard.Put(box.rectTransform, x, y, width, height);
        return box;
    }

    private TextMeshProUGUI Text(string value, float x, float y, float width, float height, float size, TextAlignmentOptions align)
    {
        TextMeshProUGUI text = StoryPlayer.Label(transform, size, align, Color.white);
        text.text = value;
        text.enableWordWrapping = false;
        RewardCard.Put(text.rectTransform, x, y, width, height);
        return text;
    }
}
