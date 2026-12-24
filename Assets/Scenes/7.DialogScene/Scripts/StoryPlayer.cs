using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 어느 씬 위에서나 Resources/Story의 CSV 한 장면을 재생한다. 재생 중에는 게임 시간을 멈춘다.
/// 열: Name, Dialog, Left, Right, Bg, Effect, SFX. 그림 칸이 비면 유지하고 '-'이면 치운다.
/// Effect: Shake, Flash, ZoomL, ZoomR, Black, Mail, Notice, Command, Credits.
/// </summary>
public sealed class StoryPlayer : MonoBehaviour
{
    public static bool Playing => current;
    static StoryPlayer current;
    static StoryStyle style;
    static StoryStyle Style => style ? style : style = Resources.Load<StoryStyle>("Story/StoryStyle");

    const float LetterTime = .028f, FadeTime = .3f;
    static readonly Dictionary<string, string> Faces = new()
    {
        ["아이"] = "AI_", ["아카이브"] = "Archive", ["플래시"] = "Flash", ["템포"] = "Tempo",
        ["렌더"] = "Render", ["코어"] = "Core", ["루트킷"] = "Rootkit"
    };

    List<Dictionary<string, object>> rows;
    Action done;
    float resumeScale;
    bool advance, skipping, waitingButton;
    Image back, backNext, left, right, flash;
    RectTransform stage, box;
    GameObject namePlate, hint;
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

    internal static TextMeshProUGUI Label(Transform parent, float size, TextAlignmentOptions align, Color color)
    {
        var text = new GameObject("Text", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        if (Style && Style.font) text.font = Style.font;
        text.fontSize = text.fontSizeMax = size;
        text.fontSizeMin = size * .7f;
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

    internal static Sprite Portrait(string key) =>
        string.IsNullOrEmpty(key) || key == "-" ? null : Resources.Load<Sprite>("Characters/" + key);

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
        Fill(Panel(transform, "Block", Color.black).rectTransform);

        stage = new GameObject("Stage", typeof(RectTransform)).GetComponent<RectTransform>();
        stage.SetParent(transform, false);
        Fill(stage);
        back = Backdrop();
        backNext = Backdrop();
        left = Actor("Left", -505, true);
        right = Actor("Right", 505, false);

        box = new GameObject("Dialog", typeof(RectTransform)).GetComponent<RectTransform>();
        box.SetParent(transform, false);
        Place(box, new Vector2(.5f, 0), new Vector2(0, 172), new Vector2(1640, 300));
        var frame = Panel(box, "Frame", new Color(.78f, .86f, 1f, .95f));
        frame.sprite = Style ? Style.dialogBox : null;
        Fill(frame.rectTransform);
        words = Label(box, 37, TextAlignmentOptions.TopLeft, new Color32(14, 26, 54, 255));
        words.rectTransform.anchorMin = Vector2.zero;
        words.rectTransform.anchorMax = Vector2.one;
        words.rectTransform.offsetMin = new Vector2(78, 42);
        words.rectTransform.offsetMax = new Vector2(-78, -56);
        var plate = Panel(box, "Name", Color.white);
        plate.sprite = Style ? Style.nameBox : null;
        Place(plate.rectTransform, new Vector2(0, 1), new Vector2(190, 18), new Vector2(300, 78));
        namePlate = plate.gameObject;
        speaker = Label(plate.transform, 33, TextAlignmentOptions.Center, new Color32(14, 26, 54, 255));
        Fill(speaker.rectTransform);
        hint = Label(box, 25, TextAlignmentOptions.Right, new Color32(37, 73, 134, 255)).gameObject;
        hint.GetComponent<TMP_Text>().text = "클릭";
        Place((RectTransform)hint.transform, new Vector2(1, 0), new Vector2(-130, 38), new Vector2(160, 34));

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

        var skip = Panel(transform, "Skip", new Color32(16, 30, 60, 214)).gameObject.AddComponent<Button>();
        Place((RectTransform)skip.transform, new Vector2(1, 1), new Vector2(-122, -50), new Vector2(188, 58));
        var skipText = Label(skip.transform, 27, TextAlignmentOptions.Center, Color.white);
        skipText.text = "건너뛰기";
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
        Place(image.rectTransform, new Vector2(.5f, 0), new Vector2(x, 150), new Vector2(860, 860));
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
        string bg = Cell(row, "Bg"), sfx = Cell(row, "SFX");
        SetActor(left, Cell(row, "Left"));
        SetActor(right, Cell(row, "Right"));
        Focus(name);
        if (bg.Length > 0) yield return ChangeBackdrop(bg);
        if (sfx.Length > 0)
        {
            var clip = Resources.Load<AudioClip>("Sounds/" + sfx);
            if (clip) sound.PlayOneShot(clip);
        }
        left.rectTransform.localScale = new Vector3(effect == "ZoomL" ? -1.35f : -1, effect == "ZoomL" ? 1.35f : 1, 1);
        right.rectTransform.localScale = Vector3.one * (effect == "ZoomR" ? 1.35f : 1);
        if (effect == "Shake") Shake();
        if (effect == "Flash") StartCoroutine(Flash());
        if (effect == "Credits") { yield return Credits(); yield break; }
        if (effect is "Mail" or "Notice" or "Command") yield return WaitForButton(effect, name, text);
        if (effect is "Mail" or "Command") yield break;

        box.gameObject.SetActive(text.Length > 0);
        if (text.Length == 0)
        {
            yield return Wait(.7f);
            yield break;
        }
        namePlate.SetActive(name.Length > 0);
        speaker.text = name;
        words.fontStyle = name.Length > 0 ? FontStyles.Normal : FontStyles.Italic;
        words.text = text;
        words.maxVisibleCharacters = 0;
        words.ForceMeshUpdate();
        hint.SetActive(false);
        advance = false;
        int total = words.textInfo.characterCount;
        for (float t = 0; t < total * LetterTime && !advance && !skipping; t += Time.unscaledDeltaTime)
        {
            words.maxVisibleCharacters = Mathf.FloorToInt(t / LetterTime);
            yield return null;
        }
        words.maxVisibleCharacters = int.MaxValue;
        hint.SetActive(true);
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

    static void SetActor(Image actor, string key)
    {
        if (key.Length == 0) return;
        var sprite = Portrait(key);
        if (!sprite && key != "-") Debug.LogWarning($"[Story] 초상 없음: {key}");
        actor.sprite = sprite;
        actor.enabled = sprite;
    }

    // 말하는 쪽만 밝게 둔다. 지문과 주인공의 대사에서는 둘 다 밝다.
    void Focus(string name)
    {
        bool known = Faces.TryGetValue(name, out string prefix);
        bool onLeft = known && left.sprite && left.sprite.name.StartsWith(prefix);
        bool onRight = known && right.sprite && right.sprite.name.StartsWith(prefix);
        Color dim = new(.52f, .56f, .68f, 1);
        left.color = onRight && !onLeft ? dim : Color.white;
        right.color = onLeft && !onRight ? dim : Color.white;
    }

    IEnumerator ChangeBackdrop(string key)
    {
        var sprite = key == "-" ? null : Resources.Load<Sprite>("Backgrounds/" + key);
        if (!sprite && key != "-") Debug.LogWarning($"[Story] 배경 없음: {key}");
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
        specialTitle.text = mail || command ? name : "새 알림   " + name;
        specialBody.text = mail || command ? text : "눌러서 열기";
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
        label.text = name + "   읽음";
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
        roll.text = asset.text;
        roll.rectTransform.pivot = new Vector2(.5f, 1);
        float height = roll.GetPreferredValues(asset.text, 1400, 0).y;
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
