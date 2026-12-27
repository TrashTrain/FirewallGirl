using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>한 판이 끝났을 때의 화면. 기록을 보여 주고 다음 판으로 가져갈 카드를 고른 뒤 메인 화면으로 간다.</summary>
public sealed class GameOverScreen : MonoBehaviour
{
    public const string SceneName = "GameOverScene";
    const float FadeTime = .8f;

    static readonly Color Blue = new Color32(26, 63, 196, 255), Pale = new Color32(188, 208, 255, 255),
        Gold = new Color32(255, 224, 138, 255), Bar = new Color32(63, 81, 224, 255), Paper = new Color32(247, 248, 255, 255);

    // 승리 화면의 색. 밝은 바탕 위에 쓴다.
    static readonly Color Sky = new Color32(31, 85, 216, 255), Ink = new Color32(23, 48, 110, 255), Sun = new Color32(214, 104, 0, 255);

    [SerializeField] private Sprite lostArt, wonArt, wonBack;

    private sealed class Slot
    {
        public CardObject card;
        public CanvasGroup group;
        public Image frame;
        public GameObject check;
    }

    private readonly List<Slot> slots = new List<Slot>();
    private readonly List<int> picked = new List<int>();
    private List<CardObject> pool;
    private int need, page;
    private int perPage;
    private float cardX, cardY, cardStep;
    private bool ready, leaving;
    private TextMeshProUGUI title, prompt, pageText;
    private Button previous, next;
    private Image black;

    private static bool entering;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Forget() => entering = false;

    // ── 들어오기 ─────────────────────────────────────────────────

    /// <summary>싸움을 멈추고 화면이 검게 닫힌 뒤 결과 씬으로 들어간다. 여러 번 불려도 한 번만 간다.</summary>
    public static void Enter(bool won)
    {
        if (entering) return;
        entering = true;
        if (!won) GameAudio.Play("lose");
        Time.timeScale = 0f;
        RunRecord.Won = won;
        bool tutorial = TutorialManager.instance;
        string[] devices = { "", "HDD", "SSD", "RAM", "GPU", "CPU" };
        int chapter = ChapterManager.instance.CurrentChapterId;
        RunRecord.Place = tutorial ? Loc.T("튜토리얼") : Loc.F($"{chapter}챕터 {devices[Mathf.Clamp(chapter, 0, 5)]}");
        RunRecord.Foe = "";
        foreach (Virus virus in FindObjectsOfType<Virus>())
            // 과열로 터진 오버클럭은 체력이 0이어도 상대로 적는다.
            if (virus.virusData != null && (virus.virusData.CurHpCnt > 0 || RunRecord.Foe == "")) RunRecord.Foe = virus.virusData.VirusName;
        BattleTalk.Clear();

        Canvas canvas = StoryPlayer.CreateCanvas("GameOverFade", 6000);
        DontDestroyOnLoad(canvas.gameObject);
        Image cover = Cover(canvas.transform);
        cover.StartCoroutine(FadeOut(cover, canvas.gameObject));
    }

    private static IEnumerator FadeOut(Image cover, GameObject canvas)
    {
        yield return Fade(cover, 0, 1);
        yield return SceneManager.LoadSceneAsync(SceneName);
        entering = false;
        // 결과 화면도 검은색에서 시작하므로 여기서 치워도 깜빡이지 않는다.
        Destroy(canvas);
    }

    private static IEnumerator Fade(Image cover, float from, float to)
    {
        for (float t = 0; t < FadeTime; t += Mathf.Min(Time.unscaledDeltaTime, .05f))
        {
            cover.color = new Color(0, 0, 0, Mathf.Lerp(from, to, t / FadeTime));
            yield return null;
        }
        cover.color = new Color(0, 0, 0, to);
    }

    private static Image Cover(Transform parent)
    {
        Image image = StoryPlayer.Panel(parent, "Black", Color.clear);
        Stretch(image.rectTransform);
        return image;
    }

    private IEnumerator Start()
    {
        RunRecord record = RunRecord.Current;
        pool = record.Candidates();
        need = Mathf.Min(RunRecord.CarryCount, pool.Count);
        Build(record);
        ShowPage();
        yield return Fade(black, 1, 0);
        black.raycastTarget = false;
        ready = true;
    }

    // ── 고르기와 나가기 ──────────────────────────────────────────

    private void Toggle(int card)
    {
        if (!ready || leaving) return;
        if (!picked.Remove(card))
        {
            // 다 고른 뒤 다른 카드를 누르면 먼저 고른 것과 바꾼다.
            if (picked.Count >= need) picked.RemoveAt(0);
            picked.Add(card);
        }
        Refresh();
    }

    private void Leave()
    {
        if (!ready || leaving || picked.Count < need) return;
        leaving = true;
        if (need > 0) RunRecord.NextCards = picked;
        StartCoroutine(CoLeave());
    }

    private IEnumerator CoLeave()
    {
        black.raycastTarget = true;
        yield return Fade(black, 0, 1);
        Time.timeScale = 1f;
        StageSaveManager.ResetStage();
        SceneManager.LoadScene("MainScene");
    }

    private void Update()
    {
        if (prompt.gameObject.activeSelf) prompt.alpha = .82f + .18f * Mathf.Cos(Time.unscaledTime * 3);
    }

    private void Refresh()
    {
        foreach (Slot slot in slots)
        {
            bool on = picked.Contains(slot.card.cardIndex);
            slot.group.alpha = on || picked.Count < need ? 1 : .6f;
            slot.frame.color = on ? Gold : Bar;
            slot.check.SetActive(on);
        }
        title.text = need == 0 ? Loc.T("이번에는 가져갈 카드가 없습니다.")
            : RunRecord.Won ? Loc.F($"다음 플레이에 가져갈 카드를 {need}장 고르세요 <color=#D66800>({picked.Count} / {need})</color>")
            : Loc.F($"다음 플레이에 복구할 카드를 {need}장 고르세요 <color=#FFE08A>({picked.Count} / {need})</color>");
        prompt.gameObject.SetActive(picked.Count >= need);
    }

    // ── 화면 구성 ────────────────────────────────────────────────

    private void Build(RunRecord record)
    {
        Canvas canvas = StoryPlayer.CreateCanvas("GameOver", 100);
        canvas.transform.SetParent(transform, false);
        Transform root = canvas.transform;
        if (RunRecord.Won) BuildWon(root, record);
        else BuildLost(root, record);
        black = Cover(root);
        black.color = Color.black;
    }

    /// <summary>블루스크린.</summary>
    private void BuildLost(Transform root, RunRecord record)
    {
        (perPage, cardX, cardY, cardStep) = (7, 150, 696, 233);
        Image back = StoryPlayer.Panel(root, "Back", Blue);
        Stretch(back.rectTransform);
        Press(back, Leave);

        Image art = Picture(root, "AI", lostArt);
        art.preserveAspect = true;
        Put(art.rectTransform, 1130, 70, 700, 560);

        Text(root, ":(", 150, 80, 400, 160, 150, Color.white);
        Text(root, Loc.T("방화벽에 문제가 발생하여 게임이 중단되었습니다."), 150, 255, 1000, 60, 44, Color.white);
        string foe = RunRecord.Foe == "" ? "" : Loc.F($"     마지막 상대: {RunRecord.Foe}");
        Text(root, Loc.F($"중지 코드: FIREWALL_GIRL_DOWN     발생 위치: {RunRecord.Place}{foe}"), 150, 325, 1000, 40, 26, Pale);

        Stats(root, record, 150, 412, 62, Color.white, Gold);
        title = Text(root, "", 150, 636, 1000, 42, 28, Color.white);
        previous = Arrow(root, "◀", 84, 800, () => Turn(-1));
        next = Arrow(root, "▶", 1790, 800, () => Turn(1));
        pageText = Text(root, "", 1470, 636, 300, 42, 24, Pale, TextAlignmentOptions.Right);
        prompt = Prompt(root, 1000, Color.white);
    }

    /// <summary>되살아난 컴퓨터의 아침 바탕화면. 엔딩 크레딧이 끝난 뒤에 나온다.</summary>
    private void BuildWon(Transform root, RunRecord record)
    {
        (perPage, cardX, cardY, cardStep) = (5, 160, 652, 226);
        Image back = StoryPlayer.Panel(root, "Back", Color.white);
        back.sprite = wonBack;
        Stretch(back.rectTransform);
        Press(back, Leave);

        // 작업 표시줄 뒤에 선 것처럼 아래를 자른다.
        var frame = new GameObject("AIFrame", typeof(RectTransform), typeof(RectMask2D));
        frame.transform.SetParent(root, false);
        Put((RectTransform)frame.transform, 1270, 130, 640, 884);
        Image art = Picture(frame.transform, "AI", wonArt);
        Put(art.rectTransform, -290, 0, 980 * wonArt.rect.width / wonArt.rect.height, 980);

        Image edge = StoryPlayer.Panel(root, "PanelEdge", Color.white);
        edge.raycastTarget = false;
        Put(edge.rectTransform, 140, 56, 1160, 896);
        Image panel = StoryPlayer.Panel(root, "Panel", new Color32(226, 241, 255, 255));
        panel.raycastTarget = false;
        Put(panel.rectTransform, 144, 60, 1152, 888);

        Text(root, Loc.T("시스템 복구 완료!"), 176, 84, 1080, 110, 92, Sky);
        Text(root, Loc.T("모든 구역이 정상으로 돌아왔습니다. 좋은 아침이에요!"), 180, 206, 1080, 44, 30, Ink);
        Stats(root, record, 180, 296, 68, Ink, Sun);
        title = Text(root, "", 164, 592, 900, 42, 28, Ink);
        previous = Arrow(root, "◀", 88, 756, () => Turn(-1));
        next = Arrow(root, "▶", 1306, 756, () => Turn(1));
        pageText = Text(root, "", 976, 592, 300, 42, 24, Ink, TextAlignmentOptions.Right);
        prompt = Prompt(root, 960, Ink);
    }

    private static Image Picture(Transform parent, string label, Sprite sprite)
    {
        Image image = StoryPlayer.Panel(parent, label, Color.white);
        image.sprite = sprite;
        image.raycastTarget = false;
        return image;
    }

    private static TextMeshProUGUI Prompt(Transform root, float y, Color color) =>
        Text(root, Loc.T("아무곳이나 클릭 시 메인화면으로 이동"), 460, y, 1000, 44, 28, color, TextAlignmentOptions.Center);

    private static void Stats(Transform root, RunRecord record, float x, float y, float step, Color label, Color number)
    {
        (string, int)[] rows = { (Loc.T("처치한 적"), record.kills), (Loc.T("클리어한 스테이지"), record.stages), (Loc.T("획득한 카드"), record.gained.Count) };
        for (int i = 0; i < rows.Length; i++)
        {
            Text(root, rows[i].Item1, x, y + i * step, 400, 56, 34, label);
            Text(root, rows[i].Item2.ToString(), x + 330, y + i * step, 200, 56, 40, number, TextAlignmentOptions.Right);
        }
    }

    private void Turn(int step)
    {
        if (!ready || leaving) return;
        page = Mathf.Clamp(page + step, 0, (pool.Count - 1) / perPage);
        ShowPage();
    }

    private void ShowPage()
    {
        foreach (Slot slot in slots) Destroy(slot.group.gameObject);
        slots.Clear();
        for (int i = page * perPage; i < Mathf.Min(pool.Count, (page + 1) * perPage); i++)
            slots.Add(Card(pool[i], cardX + i % perPage * cardStep));
        int last = Mathf.Max(0, (pool.Count - 1) / perPage);
        previous.gameObject.SetActive(page > 0);
        next.gameObject.SetActive(page < last);
        pageText.text = last > 0 ? $"{page + 1} / {last + 1}" : "";
        black.transform.SetAsLastSibling();
        Refresh();
    }

    private Slot Card(CardObject card, float x)
    {
        Image frame = StoryPlayer.Panel(black.transform.parent, "Card " + card.cardIndex, Bar);
        Put(frame.rectTransform, x, cardY, 216, 284);
        Press(frame, () => Toggle(card.cardIndex));
        Transform root = frame.transform;

        Image bar = StoryPlayer.Panel(root, "Bar", Bar);
        Put(bar.rectTransform, 6, 6, 204, 34);
        bar.raycastTarget = false;
        Text(bar.transform, card.Name, 10, 0, 160, 34, 20, Color.white);
        GameObject check = Text(bar.transform, "V", 174, 0, 24, 34, 24, Gold, TextAlignmentOptions.Center).gameObject;

        Image paper = StoryPlayer.Panel(root, "Paper", Paper);
        Put(paper.rectTransform, 6, 40, 204, 238);
        paper.raycastTarget = false;
        Image window = StoryPlayer.Panel(root, "Picture", Color.white);
        Put(window.rectTransform, 14, 48, 188, 88);
        window.raycastTarget = false;
        window.gameObject.AddComponent<RectMask2D>();
        Sprite illustration = Resources.Load<Sprite>("CardIllustrations/" + card.cardType);
        if (illustration)
        {
            Image picture = StoryPlayer.Panel(window.transform, "Image", Color.white);
            picture.sprite = illustration;
            picture.raycastTarget = false;
            // 세로로 긴 그림에서 눈이 가운데 오도록 잘라 보여 준다.
            float height = 188 * illustration.rect.height / illustration.rect.width;
            Put(picture.rectTransform, 0, -Mathf.Max(0, height - 88) * .47f, 188, height);
        }

        Color ink = new Color32(24, 32, 66, 255);
        Text(root, Loc.F($"{RewardTable.Label(card.rank)} {TypeName(card.cardType)}  코스트 {card.cost}"), 8, 140, 200, 26, 17, ink, TextAlignmentOptions.Center);
        TextMeshProUGUI body = Text(root, card.Summary
            .Replace("{0}", $"<color=#E24E3A>{card.positiveStatValue:+#;-#;0}</color>")
            .Replace("{1}", $"<color=#4152E5>{card.negativeStatValue:+#;-#;0}</color>"), 8, 168, 200, 104, 16, ink, TextAlignmentOptions.Center);
        body.fontStyle = FontStyles.Bold;
        body.enableWordWrapping = true;
        return new Slot { card = card, group = frame.gameObject.AddComponent<CanvasGroup>(), frame = frame, check = check };
    }

    private static string TypeName(CardType type) => type switch
    {
        CardType.Vaccine => Loc.T("백신"), CardType.Patch => Loc.T("패치"), CardType.Root => Loc.T("루트"), _ => Loc.T("특수")
    };

    private static Button Arrow(Transform root, string mark, float x, float y, UnityEngine.Events.UnityAction act)
    {
        Image image = StoryPlayer.Panel(root, "Arrow " + mark, Bar);
        Put(image.rectTransform, x, y, 46, 76);
        Text(image.transform, mark, 0, 0, 46, 76, 28, Color.white, TextAlignmentOptions.Center);
        return Press(image, act);
    }

    private static Button Press(Image image, UnityEngine.Events.UnityAction act)
    {
        Button button = image.gameObject.AddComponent<Button>();
        button.transition = Selectable.Transition.None;
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(act);
        return button;
    }

    private static TextMeshProUGUI Text(Transform parent, string words, float x, float y, float width, float height, float size, Color color,
        TextAlignmentOptions align = TextAlignmentOptions.Left)
    {
        TextMeshProUGUI text = StoryPlayer.Label(parent, size, align, color);
        text.enableWordWrapping = false;
        text.text = words;
        Put(text.rectTransform, x, y, width, height);
        return text;
    }

    /// <summary>왼쪽 위에서 잰 자리에 놓는다.</summary>
    private static void Put(RectTransform rect, float x, float y, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.up;
        rect.anchoredPosition = new Vector2(x, -y);
        rect.sizeDelta = new Vector2(width, height);
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}
