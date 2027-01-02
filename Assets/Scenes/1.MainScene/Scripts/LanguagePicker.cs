using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 설정 창의 언어, 화면 모드, 해상도 줄과 작업 표시줄 시계 옆의 언어 목록을 만든다.
/// 장면의 글자를 번역하기 전에 만들어야 하므로 MainScreenBG.Awake에서 부른다.
/// </summary>
public sealed class LanguagePicker : MonoBehaviour
{
    private const float RowHeight = 54, ListWidth = 348, RowGap = 115;

    private static readonly string[] Marks = { "한", "EN", "日", "简", "繁" };
    private static readonly Color Ink = new Color32(22, 30, 70, 255), Paper = new Color32(236, 241, 252, 255), Blue = new Color32(56, 72, 220, 255),
        Line = new Color32(190, 200, 226, 255), Sky = new Color32(124, 199, 255, 255), Hot = new Color32(220, 232, 255, 255);

    private TextMeshProUGUI current, mark, mode, size;
    private GameObject list;
    private readonly Image[] rows = new Image[Loc.Names.Length];
    private readonly TextMeshProUGUI[] names = new TextMeshProUGUI[Loc.Names.Length];
    private readonly GameObject[] dots = new GameObject[Loc.Names.Length];

    public static void Create(GameObject owner, RectTransform window, RectTransform screen, RectTransform taskbar)
    {
        var picker = owner.AddComponent<LanguagePicker>();
        picker.BuildRows(window);
        picker.BuildList(screen, taskbar);
        picker.Show();
        Loc.Changed += picker.Show;
        GameScreen.Changed += picker.Show;
    }

    private void OnDestroy()
    {
        Loc.Changed -= Show;
        GameScreen.Changed -= Show;
    }

    // ── 설정 창 ──────────────────────────────────────────────────

    private void BuildRows(RectTransform window)
    {
        // 창을 세 줄만큼 늘리고, 가운데를 기준으로 놓인 소리 조절 칸을 위로 올린다.
        const float extra = 106 + RowGap * 2;
        window.sizeDelta += Vector2.up * extra;
        foreach (RectTransform child in window)
            if (child.anchorMin == Vector2.one * .5f && child.anchorMax == child.anchorMin) child.anchoredPosition += Vector2.up * (extra / 2);

        current = Row(window, 1, "Language", "언어", step => Loc.Set((Loc.Index + step + Loc.Names.Length) % Loc.Names.Length));
        mode = Row(window, 2, "ScreenMode", "화면 모드", _ => GameScreen.SetFull(!GameScreen.Full));
        size = Row(window, 3, "Resolution", "해상도", GameScreen.Step);
    }

    /// <summary>효과음 아래 order번째에, 화살표로 값을 바꾸는 줄을 놓는다. 값을 적을 글자를 돌려준다.</summary>
    private static TextMeshProUGUI Row(RectTransform window, int order, string label, string words, System.Action<int> change)
    {
        var sample = (RectTransform)window.Find("SFX");
        var title = Instantiate(sample.gameObject, window, false).GetComponent<TextMeshProUGUI>();
        title.name = label;
        title.text = words;
        title.rectTransform.anchoredPosition = sample.anchoredPosition + Vector2.down * (RowGap * order);

        Image frame = StoryPlayer.Panel(window, label + "Box", Line);
        StoryPlayer.Place(frame.rectTransform, Vector2.one * .5f, new Vector2(110, title.rectTransform.anchoredPosition.y), new Vector2(440, 54));
        Image paper = StoryPlayer.Panel(frame.transform, "Paper", Color.white);
        StoryPlayer.Place(paper.rectTransform, Vector2.one * .5f, Vector2.zero, new Vector2(436, 50));
        Arrow(frame.transform, "◀", -190, () => change(-1));
        Arrow(frame.transform, "▶", 190, () => change(1));
        TextMeshProUGUI value = Text(frame.transform, 30, Ink, Vector2.zero, new Vector2(300, 48), TextAlignmentOptions.Center);
        value.fontStyle = FontStyles.Bold; // 작은 해상도에서도 또렷하게
        return value;
    }

    private static void Arrow(Transform parent, string shape, float x, UnityEngine.Events.UnityAction press)
    {
        Image back = Pressable(parent, "Arrow", Blue, press);
        StoryPlayer.Place(back.rectTransform, Vector2.one * .5f, new Vector2(x, 0), new Vector2(60, 54));
        Text(back.transform, 24, Color.white, Vector2.zero, new Vector2(60, 54), TextAlignmentOptions.Center).text = shape;
    }

    // ── 작업 표시줄 ──────────────────────────────────────────────

    private void BuildList(RectTransform screen, RectTransform taskbar)
    {
        Image button = Pressable(taskbar, "LanguageButton", Sky, () => Open(!list.activeSelf));
        StoryPlayer.Place(button.rectTransform, new Vector2(1, .5f), new Vector2(-206, 0), new Vector2(76, 42));
        mark = Text(button.transform, 26, Ink, Vector2.zero, new Vector2(72, 42), TextAlignmentOptions.Center);

        // 목록 밖을 누르면 닫히도록 화면을 덮는 투명한 판 위에 목록을 얹는다.
        Image cover = Pressable(screen, "LanguageList", Color.clear, () => Open(false));
        cover.GetComponent<Button>().transition = Selectable.Transition.None;
        cover.rectTransform.anchorMin = Vector2.zero;
        cover.rectTransform.anchorMax = Vector2.one;
        cover.rectTransform.offsetMin = new Vector2(0, taskbar.rect.height);
        cover.rectTransform.offsetMax = Vector2.zero;
        list = cover.gameObject;

        float height = 60 + RowHeight * rows.Length;
        Image edge = StoryPlayer.Panel(cover.transform, "Window", Ink);
        edge.rectTransform.pivot = new Vector2(1, 0);
        StoryPlayer.Place(edge.rectTransform, new Vector2(1, 0), new Vector2(-24, 0), new Vector2(ListWidth, height));
        Image paper = StoryPlayer.Panel(edge.transform, "Paper", Paper);
        StoryPlayer.Place(paper.rectTransform, Vector2.one * .5f, Vector2.zero, new Vector2(ListWidth - 8, height - 8));
        Image bar = StoryPlayer.Panel(edge.transform, "TitleBar", Blue);
        StoryPlayer.Place(bar.rectTransform, new Vector2(.5f, 1), new Vector2(0, -28), new Vector2(ListWidth - 8, 48));
        Text(bar.transform, 26, Color.white, new Vector2(6, 0), new Vector2(ListWidth - 40, 44), TextAlignmentOptions.Left).text = "언어";

        for (int i = 0; i < rows.Length; i++)
        {
            int index = i;
            rows[i] = Pressable(edge.transform, "Row", Paper, () => { Loc.Set(index); Open(false); });
            StoryPlayer.Place(rows[i].rectTransform, new Vector2(.5f, 1), new Vector2(0, -54 - RowHeight * (i + .5f)), new Vector2(ListWidth - 12, RowHeight - 2));
            names[i] = Text(rows[i].transform, 28, Ink, new Vector2(24, 0), new Vector2(ListWidth - 90, RowHeight - 4), TextAlignmentOptions.Left);
            names[i].text = Loc.Names[i];
            Image dot = StoryPlayer.Panel(rows[i].transform, "Dot", Blue);
            dot.raycastTarget = false;
            StoryPlayer.Place(dot.rectTransform, new Vector2(0, .5f), new Vector2(28, 0), new Vector2(14, 14));
            dots[i] = dot.gameObject;
        }
        list.SetActive(false);
    }

    private void Open(bool on) => list.SetActive(on);

    private void Show()
    {
        current.text = Loc.Names[Loc.Index];
        mark.text = Marks[Loc.Index];
        mode.text = Loc.T(GameScreen.Full ? "전체 화면" : "창 모드");
        size.text = $"{GameScreen.Width} × {GameScreen.Height}";
        for (int i = 0; i < rows.Length; i++)
        {
            bool on = i == Loc.Index;
            rows[i].color = on ? Hot : Paper;
            names[i].color = on ? Blue : Ink;
            dots[i].SetActive(on);
        }
    }

    // ── 만들기 ───────────────────────────────────────────────────

    private static Image Pressable(Transform parent, string label, Color color, UnityEngine.Events.UnityAction press)
    {
        Image image = StoryPlayer.Panel(parent, label, color);
        var button = image.gameObject.AddComponent<Button>();
        ColorBlock colors = button.colors;
        colors.highlightedColor = new Color(.88f, .92f, 1);
        colors.selectedColor = Color.white;
        button.colors = colors;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(press);
        return image;
    }

    private static TextMeshProUGUI Text(Transform parent, float size, Color color, Vector2 position, Vector2 box, TextAlignmentOptions align)
    {
        TextMeshProUGUI text = StoryPlayer.Label(parent, size, align, color);
        text.font = TMP_Settings.defaultFontAsset;
        StoryPlayer.Place(text.rectTransform, Vector2.one * .5f, position, box);
        return text;
    }
}
