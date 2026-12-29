using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 어느 씬 위에서나 Resources/Story의 CSV 한 장면을 재생한다. 재생 중에는 게임 시간을 멈춘다.
/// 열: Name, Dialog, Left, Right, Bg, Effect, SFX, Music. 그림과 배경음 칸이 비면 유지하고 '-'이면 치운다.
/// Effect: Shake, Flash, ZoomL, ZoomR, Black, Mail, Notice, Command, Credits.
/// Memory는 그 줄만 회색 회상으로 보여 주고, Move는 화면을 어둡게 했다가 새 배경에서 흔들며 연다.
/// </summary>
public sealed class StoryPlayer : MonoBehaviour
{
    public static bool Playing => current;
    public static string CurrentId { get; private set; } = "";
    static StoryPlayer current;
    static StoryStyle style;
    internal static StoryStyle Style => style ? style : style = Resources.Load<StoryStyle>("Story/StoryStyle");

    /// <summary>플레이어 자신. 대사에 이름 칸을 띄우지 않는다.</summary>
    internal const string User = "사용자";
    const float LetterTime = .035f, FadeTime = .3f;
    static readonly Dictionary<string, string> Faces = new()
    {
        ["아이"] = "AI_", ["아카이브"] = "Archive", ["플래시"] = "Flash", ["템포"] = "Tempo",
        ["렌더"] = "Render", ["코어"] = "Core", ["루트킷"] = "Rootkit"
    };

    List<Dictionary<string, object>> rows;
    Action done;
    float resumeScale;
    bool advance, skipping, waitingButton, inMemory;
    Image back, backNext, left, right, flash;
    RectTransform stage, box;
    GameObject namePlate, nextMark;
    TextMeshProUGUI speaker, words;
    Button special;
    TextMeshProUGUI specialTitle, specialBody;
    RectTransform notices;
    AudioSource sound;
    Coroutine shaking;

    public static void Play(string id, Action onDone)
    {
        var asset = Resources.Load<TextAsset>("Story/" + id);
        if (!asset || current)
        {
            Debug.LogWarning(current ? $"[Story] 재생 중이라 {id}를 건너뜀" : $"[Story] {id} 없음");
            onDone?.Invoke();
            return;
        }
        BattleTalk.Clear();
        CurrentId = id;
        GameAudio.Cue = null;
        var canvas = CreateCanvas("Story " + id, 5000);
        DontDestroyOnLoad(canvas.gameObject);
        current = canvas.gameObject.AddComponent<StoryPlayer>();
        current.rows = CSVReader.Read("Story/" + id);
        current.done = onDone;
        current.resumeScale = Time.timeScale;
        Time.timeScale = 0f;
        current.Build();
        current.StartCoroutine(current.Run());
    }

    // ── 화면 구성 ────────────────────────────────────────────────

    internal static Canvas CreateCanvas(string label, int order)
    {
        var go = new GameObject(label, typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        var canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = order;
        var scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = .5f;
        return canvas;
    }

    internal static Image Panel(Transform parent, string label, Color color)
    {
        var image = new GameObject(label, typeof(RectTransform)).AddComponent<Image>();
        image.transform.SetParent(parent, false);
        image.color = color;
        return image;
    }

    /// <summary>모서리를 유지한 채 늘어나는 창 그림.</summary>
    internal static Image Window(Transform parent, string label, Sprite sprite)
    {
        var image = Panel(parent, label, Color.white);
        image.sprite = sprite;
        image.type = Image.Type.Sliced;
        return image;
    }

    internal static TextMeshProUGUI Label(Transform parent, float size, TextAlignmentOptions align, Color color)
    {
        var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        if (Style && Style.font) text.font = Loc.Font(Style.font);
        text.fontSize = text.fontSizeMax = size;
        text.fontSizeMin = size * (Loc.Korean ? .7f : .5f);
        text.enableAutoSizing = true;
        text.alignment = align;
        text.color = color;
        text.raycastTarget = false;
        return text;
    }

    internal static void Place(RectTransform rect, Vector2 anchor, Vector2 position, Vector2 size)
    {
        rect.anchorMin = rect.anchorMax = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;
    }

    internal static Sprite Portrait(string key)
    {
        if (string.IsNullOrEmpty(key) || key == "-") return null;
        var sprite = Resources.Load<Sprite>("Characters/" + key);
        // 아이의 표정은 프롤로그, 튜토리얼과 같은 허벅지까지의 그림(552x480)이다. 여기서는 관리자처럼 상반신만 쓴다.
        if (!sprite || !key.StartsWith("AI_")) return sprite;
        if (busts.TryGetValue(key, out var bust) && bust) return bust;
        float unit = sprite.rect.height / 480f;
        bust = Sprite.Create(sprite.texture, new Rect(105 * unit, 36 * unit, 340 * unit, 400 * unit), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect);
        bust.name = sprite.name; // Focus가 이름으로 말하는 사람을 찾는다
        return busts[key] = bust;
    }

    // 아이와 관리자는 화면 바닥까지 이어지고, 전신이 나오는 보스는 대화창 뒤에 선다.
    static (float y, float height) Stand(Image actor) =>
        actor.sprite && (actor.sprite.name.StartsWith("Boss_") || actor.sprite.name.StartsWith("Rootkit")) ? (150, 860) : (0, 1011);

    static readonly Dictionary<string, Sprite> busts = new();

    static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    void Build()
    {
        if (!FindObjectOfType<EventSystem>())
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule)).transform.SetParent(transform);
        sound = gameObject.AddComponent<AudioSource>();
        GameAudio.Route(sound);
        Fill(Panel(transform, "Block", Color.black).rectTransform);

        stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
        stage.SetParent(transform, false);
        Fill(stage);
        back = Backdrop();
        backNext = Backdrop();
        left = Actor("Left", -505, true);
        right = Actor("Right", 505, false);

        // 프롤로그(Dialog.prefab)와 같은 자리, 크기, 글꼴을 쓴다. 이름표는 상자 뒤에 깔린다.
        box = new GameObject("Dialog", typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(transform, false);
        Place(box, new Vector2(.5f, 0), new Vector2(0, 145), new Vector2(1240, 210));
        var plate = Window(box, "Name", Style.nameBox);
        Place(plate.rectTransform, new Vector2(.5f, .5f), new Vector2(-505, 124), new Vector2(190, 46));
        namePlate = plate.gameObject;
        speaker = Label(plate.transform, 28, TextAlignmentOptions.Center, Style.ink);
        Place(speaker.rectTransform, new Vector2(.5f, .5f), new Vector2(5, 0), new Vector2(164, 38));
        Fill(Window(box, "Frame", Style.dialogBox).rectTransform);
        words = Label(box, 32, TextAlignmentOptions.TopLeft, Style.ink);
        Place(words.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -11), new Vector2(1152, 144));
        var mark = Panel(box, "Next", Color.white);
        mark.sprite = Style.nextMark;
        Place(mark.rectTransform, new Vector2(1, 0), new Vector2(-50, 35), new Vector2(26, 16));
        nextMark = mark.gameObject;

        speaker.fontStyle = words.fontStyle = FontStyles.Bold; // 획이 가는 글꼴이라 밝은 창에서 흐려 보인다
        box.gameObject.SetActive(false);

        special = Panel(transform, "Special", new Color32(245, 249, 255, 250)).gameObject.AddComponent<Button>();
        special.onClick.AddListener(() => { if (waitingButton) advance = true; });
        specialTitle = Label(special.transform, 34, TextAlignmentOptions.TopLeft, new Color32(22, 62, 122, 255));
        specialBody = Label(special.transform, 29, TextAlignmentOptions.TopLeft, new Color32(32, 41, 60, 255));
        special.gameObject.SetActive(false);
        notices = new GameObject("Notices", typeof(RectTransform)).GetComponent<RectTransform>();
        notices.SetParent(transform, false);
        Fill(notices);

        flash = Panel(transform, "Flash", Color.clear);
        flash.raycastTarget = false;
        Fill(flash.rectTransform);

        var skip = Window(transform, "Skip", Style.nameBox).gameObject.AddComponent<Button>();
        Place((RectTransform)skip.transform, new Vector2(1, 1), new Vector2(-112, -46), new Vector2(168, 48));
        var skipText = Label(skip.transform, 26, TextAlignmentOptions.Center, Style.ink);
        skipText.text = Loc.T("건너뛰기");
        skipText.fontStyle = FontStyles.Bold;
        Fill(skipText.rectTransform);
        skip.onClick.AddListener(() => skipping = true);
    }

    Image Backdrop()
    {
        var image = Panel(stage, "Backdrop", Color.clear);
        image.raycastTarget = false;
        // 흔들려도 가장자리가 드러나지 않도록 조금 넓게 깐다.
        Fill(image.rectTransform);
        image.rectTransform.offsetMin = new Vector2(-30, -30);
        image.rectTransform.offsetMax = new Vector2(30, 30);
        return image;
    }

    Image Actor(string label, float x, bool flip)
    {
        var image = Panel(stage, label, Color.white);
        image.raycastTarget = false;
        image.preserveAspect = true;
        image.rectTransform.pivot = new Vector2(.5f, 0);
        Place(image.rectTransform, new Vector2(.5f, 0), new Vector2(x, 0), new Vector2(1011, 1011));
        image.rectTransform.localScale = new Vector3(flip ? -1 : 1, 1, 1);
        image.enabled = false;
        return image;
    }

    // ── 진행 ─────────────────────────────────────────────────────

    void Update()
    {
        if (waitingButton) return;
        if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) advance = true;
        else if (Input.GetMouseButtonDown(0) && !skipping) advance = true;
    }

    static string Cell(Dictionary<string, object> row, string key) =>
        row.TryGetValue(key, out object value) ? value.ToString() : "";

    IEnumerator Run()
    {
        yield return null; // 장면을 연 클릭이 첫 대사를 넘기지 않게 한다.
        advance = false;
        foreach (var row in rows)
        {
            if (skipping) break;
            yield return Show(row);
        }
        // 다음 씬으로 넘어갈 때 이전 화면이 비치지 않도록 덮은 채로 끝낸다.
        box.gameObject.SetActive(false);
        for (float t = 0; t < FadeTime; t += Time.unscaledDeltaTime)
        {
            flash.color = new Color(0, 0, 0, t / FadeTime);
            yield return null;
        }
        Time.timeScale = resumeScale;
        current = null;
        Destroy(gameObject);
        done?.Invoke();
    }

    IEnumerator Show(Dictionary<string, object> row)
    {
        string name = Cell(row, "Name"), text = Cell(row, "Dialog"), effect = Cell(row, "Effect");
        string shownName = Loc.T(name);
        text = Loc.T(text);
        string bg = Cell(row, "Bg"), sfx = Cell(row, "SFX");
        GameAudio.Follow(Cell(row, "Music"));
        bool memory = effect == "Memory", cut = memory || inMemory || effect == "Move";
        Color cover = memory || inMemory ? Color.white : Color.black;
        if (cut)
        {
            yield return Cover(cover, 0, 1);
            box.gameObject.SetActive(false); // 가린 사이에 앞 대사를 치운다.
        }
        SetActor(left, Cell(row, "Left"));
        SetActor(right, Cell(row, "Right"));
        Focus(name);
        if (cut)
        {
            SetMemory(memory);
            if (bg.Length > 0) SetBackdrop(bg);
            yield return Cover(cover, 1, 0);
        }
        else if (bg.Length > 0) yield return ChangeBackdrop(bg);
        if (sfx.Length > 0)
        {
            var clip = Resources.Load<AudioClip>("Sounds/" + sfx);
            if (clip) sound.PlayOneShot(clip);
        }
        Zoom(left, effect == "ZoomL", -1);
        Zoom(right, effect == "ZoomR", 1);
        if (effect is "Shake" or "Move") Shake();
        if (effect == "Flash") StartCoroutine(Flash());
        if (effect == "Credits") { yield return Credits(); yield break; }
        if (effect is "Mail" or "Notice" or "Command") yield return WaitForButton(effect, shownName, text);
        if (effect is "Mail" or "Command") yield break;

        box.gameObject.SetActive(text.Length > 0);
        if (text.Length == 0)
        {
            yield return Wait(.7f);
            yield break;
        }
        namePlate.SetActive(name.Length > 0 && name != User);
        nextMark.SetActive(false);
        GameAudio.Play("page");
        speaker.text = shownName;
        words.text = text;
        words.maxVisibleCharacters = 0;
        words.ForceMeshUpdate();
        advance = false;
        int total = words.textInfo.characterCount;
        for (float t = 0; t < total * LetterTime && !advance && !skipping; t += Time.unscaledDeltaTime)
        {
            words.maxVisibleCharacters = Mathf.FloorToInt(t / LetterTime);
            yield return null;
        }
        words.maxVisibleCharacters = int.MaxValue;
        nextMark.SetActive(true);
        advance = false;
        yield return null;
        while (!advance && !skipping) yield return null;
        advance = false;
    }

    IEnumerator Wait(float seconds)
    {
        advance = false;
        for (float t = 0; t < seconds && !advance && !skipping; t += Time.unscaledDeltaTime) yield return null;
        advance = false;
    }

    // 발밑을 기준으로 커지므로, 머리가 화면 위로 잘리지 않게 그만큼 내린다.
    static void Zoom(Image actor, bool on, int facing)
    {
        float scale = on ? 1.35f : 1;
        var (y, height) = Stand(actor);
        var rect = actor.rectTransform;
        rect.localScale = new Vector3(scale * facing, scale, 1);
        rect.anchoredPosition = new Vector2(rect.anchoredPosition.x, y - (on ? .28f * height : 0));
    }

    static void SetActor(Image actor, string key)
    {
        if (key.Length == 0) return;
        var sprite = Portrait(key);
        if (!sprite && key != "-") Debug.LogWarning($"[Story] 초상 없음: {key}");
        actor.sprite = sprite;
        actor.enabled = sprite;
        // 폭이 넓은 그림도 키가 줄지 않게 높이를 기준으로 맞춘다.
        if (sprite) actor.rectTransform.sizeDelta = new Vector2(sprite.rect.width / sprite.rect.height, 1) * Stand(actor).height;
    }

    // 말하는 쪽만 밝게 둔다. 지문과 사용자의 대사에서는 둘 다 밝다.
    void Focus(string name)
    {
        bool known = Faces.TryGetValue(name, out string prefix);
        bool onLeft = known && left.sprite && left.sprite.name.StartsWith(prefix);
        bool onRight = known && right.sprite && right.sprite.name.StartsWith(prefix);
        Color dim = new(.52f, .56f, .68f, 1);
        left.color = onRight && !onLeft ? dim : Color.white;
        right.color = onLeft && !onRight ? dim : Color.white;
    }

    static Sprite Background(string key)
    {
        var sprite = key == "-" ? null : Resources.Load<Sprite>("Backgrounds/" + key);
        if (!sprite && key != "-") Debug.LogWarning($"[Story] 배경 없음: {key}");
        return sprite;
    }

    void SetBackdrop(string key)
    {
        back.sprite = Background(key);
        back.color = back.sprite ? Color.white : Color.black;
    }

    /// <summary>화면 전체를 한 색으로 덮거나 걷는다.</summary>
    IEnumerator Cover(Color color, float from, float to)
    {
        for (float t = 0; t < FadeTime && !skipping; t += Time.unscaledDeltaTime)
        {
            color.a = Mathf.Lerp(from, to, t / FadeTime);
            flash.color = color;
            yield return null;
        }
        color.a = to;
        flash.color = color;
    }

    // 회상은 배경과 인물만 회색으로 바꾸고 대화창은 그대로 둔다.
    void SetMemory(bool on)
    {
        inMemory = on;
        var gray = on ? Resources.Load<Material>("Story/Memory") : null;
        back.material = left.material = right.material = gray;
    }

    IEnumerator ChangeBackdrop(string key)
    {
        var sprite = Background(key);
        backNext.sprite = sprite;
        Color target = sprite ? Color.white : Color.black;
        for (float t = 0; t < FadeTime && !skipping; t += Time.unscaledDeltaTime)
        {
            backNext.color = new Color(target.r, target.g, target.b, t / FadeTime);
            yield return null;
        }
        back.sprite = sprite;
        back.color = target;
        backNext.color = Color.clear;
    }

    void Shake()
    {
        if (shaking != null) StopCoroutine(shaking);
        shaking = StartCoroutine(CoShake());
    }

    IEnumerator CoShake()
    {
        for (float t = 0; t < .45f; t += Time.unscaledDeltaTime)
        {
            stage.anchoredPosition = UnityEngine.Random.insideUnitCircle * (24f * (1 - t / .45f));
            yield return null;
        }
        stage.anchoredPosition = Vector2.zero;
    }

    IEnumerator Flash()
    {
        for (float t = 0; t < .5f; t += Time.unscaledDeltaTime)
        {
            flash.color = new Color(1, 1, 1, .9f * (1 - t / .5f));
            yield return null;
        }
        flash.color = Color.clear;
    }

    // 메일, 알림, 마지막 명령은 플레이어가 직접 눌러야 넘어간다.
    IEnumerator WaitForButton(string kind, string name, string text)
    {
        box.gameObject.SetActive(false);
        var rect = (RectTransform)special.transform;
        bool command = kind == "Command", mail = kind == "Mail";
        special.image.color = command ? new Color32(196, 150, 34, 255) : new Color32(245, 249, 255, 250);
        if (mail) Place(rect, new Vector2(.5f, .5f), new Vector2(0, 90), new Vector2(900, 420));
        else if (command) Place(rect, new Vector2(.5f, .5f), new Vector2(0, -60), new Vector2(620, 150));
        else Place(rect, new Vector2(1, 0), new Vector2(-300, 130), new Vector2(520, 120));
        Color ink = command ? Color.white : new Color32(22, 62, 122, 255);
        specialTitle.color = ink;
        specialTitle.text = mail || command ? name : Loc.T("새 알림   ") + name;
        specialBody.text = mail || command ? text : Loc.T("눌러서 열기");
        specialBody.color = command ? Color.white : new Color32(32, 41, 60, 255);
        Place(specialTitle.rectTransform, new Vector2(.5f, 1), new Vector2(0, -42), new Vector2(rect.sizeDelta.x - 60, 48));
        Place(specialBody.rectTransform, new Vector2(.5f, .5f), new Vector2(0, mail ? -30 : -24), new Vector2(rect.sizeDelta.x - 60, mail ? 290 : 46));
        special.gameObject.SetActive(true);
        waitingButton = true;
        advance = false;
        while (!advance && !skipping)
        {
            float pulse = 1 + .018f * Mathf.Sin(Time.unscaledTime * 5);
            rect.localScale = Vector3.one * (mail ? 1 : pulse);
            if (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)) advance = true;
            yield return null;
        }
        waitingButton = advance = false;
        special.gameObject.SetActive(false);
        if (kind == "Notice") StackNotice(name);
        yield return null;
    }

    // 열어 본 알림은 오른쪽 위에 쌓아 누가 연락했는지 남긴다.
    void StackNotice(string name)
    {
        var card = Panel(notices, name, new Color32(245, 249, 255, 226));
        card.raycastTarget = false;
        Place(card.rectTransform, new Vector2(1, 1), new Vector2(-214, -126 - 66 * (notices.childCount - 1)), new Vector2(372, 58));
        var label = Label(card.transform, 26, TextAlignmentOptions.Center, new Color32(22, 62, 122, 255));
        label.text = name + Loc.T("   읽음");
        Fill(label.rectTransform);
    }

    IEnumerator Credits()
    {
        box.gameObject.SetActive(false);
        left.enabled = right.enabled = false;
        foreach (Transform card in notices) Destroy(card.gameObject);
        yield return ChangeBackdrop("-");
        var asset = Resources.Load<TextAsset>("Story/Credits");
        if (!asset) yield break;
        var roll = Label(stage, 38, TextAlignmentOptions.Top, Color.white);
        roll.enableAutoSizing = false;
        roll.text = Loc.T(asset.text);
        roll.rectTransform.pivot = new Vector2(.5f, 1);
        float height = roll.GetPreferredValues(roll.text, 1400, 0).y;
        Place(roll.rectTransform, new Vector2(.5f, 0), Vector2.zero, new Vector2(1400, height));
        float end = height + 1080;
        for (float y = 0; y < end && !skipping; y += Time.unscaledDeltaTime * (Input.GetMouseButton(0) || Input.GetKey(KeyCode.Space) ? 420 : 110))
        {
            roll.rectTransform.anchoredPosition = new Vector2(0, y);
            yield return null;
        }
        Destroy(roll.gameObject);
        advance = false;
    }

    void OnDestroy()
    {
        // 재생 도중 에디터에서 멈추거나 오브젝트가 지워져도 시간이 멈춘 채 남지 않게 한다.
        if (current != this) return;
        current = null;
        Time.timeScale = resumeScale;
    }
}
