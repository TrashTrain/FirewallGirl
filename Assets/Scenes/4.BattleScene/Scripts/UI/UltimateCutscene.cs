using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>필살기 컷씬. 어두워진 전투 화면을 사선 띠가 가로지르고 아이가 미끄러져 들어온다. 누르면 건너뛴다.</summary>
public sealed class UltimateCutscene : MonoBehaviour
{
    private const float Length = 1.6f, FlashAt = 1.1f, CloseAt = 1.4f;
    private const float BandWidth = 1960, BandHeight = 750, Rise = 130, Scale = 2.3f;

    private static UltimateCutscene current;
    public static bool Playing => current;

    private float time, resumeScale;
    private AiShotEffects effects;
    private Image dim, flash, muzzle;
    private RectTransform band, art, title, words;
    private CanvasGroup titleGroup, wordsGroup;
    private readonly RectTransform[] lines = new RectTransform[22];

    /// <summary>전투의 시간을 멈추고 끝까지 보여 준다.</summary>
    public static IEnumerator Play(AiShotEffects effects)
    {
        Canvas canvas = StoryPlayer.CreateCanvas("UltimateCutscene", 95);
        // 화면 비율이 달라도 노즐과 이름이 겹치지 않게 전투 UI처럼 너비에 맞춘다.
        canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 0;
        current = canvas.gameObject.AddComponent<UltimateCutscene>();
        current.effects = effects;
        current.resumeScale = Time.timeScale;
        Time.timeScale = 0;
        current.Build();
        GameAudio.Play("special");
        while (current) yield return null;
    }

    private void OnDestroy()
    {
        Time.timeScale = resumeScale;
        if (current == this) current = null;
    }

    private void Build()
    {
        // 아래의 카드와 버튼이 눌리지 않게 화면 전체가 클릭을 받는다.
        dim = StoryPlayer.Panel(transform, "Dim", Color.clear);
        Fill(dim.rectTransform);

        band = (RectTransform)new GameObject("Band", typeof(RectTransform)).transform;
        band.SetParent(transform, false);
        band.anchorMin = new Vector2(0, .5f);
        band.anchorMax = new Vector2(1, .5f);
        band.anchoredPosition = new Vector2(0, -5);
        band.sizeDelta = new Vector2(BandWidth - 1920, BandHeight);

        SlantBand body = Slant("Body", new Color32(65, 82, 229, 255), 0, 0);
        body.gameObject.AddComponent<Mask>();
        float tilt = Mathf.Atan2(Rise, BandWidth) * Mathf.Rad2Deg;
        for (int i = 0; i < lines.Length; i++)
        {
            Image line = StoryPlayer.Panel(body.transform, "Line", new Color32(130, 190, 255, 120));
            line.raycastTarget = false;
            lines[i] = line.rectTransform;
            StoryPlayer.Place(lines[i], Vector2.one * .5f, Vector2.zero, new Vector2(360 + i * 331 % 700, 3 + i % 3));
            lines[i].localRotation = Quaternion.Euler(0, 0, tilt);
        }

        Image girl = StoryPlayer.Panel(body.transform, "Ai", Color.white);
        girl.sprite = UltimateButton.Art;
        girl.raycastTarget = false;
        art = girl.rectTransform;
        art.pivot = new Vector2(0, .5f);
        StoryPlayer.Place(art, new Vector2(0, .5f), Vector2.zero, new Vector2(552, 480) * Scale);
        if (effects && effects.muzzle != null && effects.muzzle.Length > 0)
        {
            // 섬광은 셀 가운데에서 왼쪽 80픽셀에서 시작한다. 그 점을 노즐 끝에 맞춘다.
            muzzle = StoryPlayer.Panel(art, "Muzzle", Color.white);
            muzzle.raycastTarget = false;
            muzzle.enabled = false;
            Vector2 cell = effects.muzzle[0].rect.size;
            muzzle.rectTransform.pivot = new Vector2(.5f - 80 / cell.x, .5f);
            StoryPlayer.Place(muzzle.rectTransform, new Vector2(492f / 552, 1 - 190f / 480), Vector2.zero, cell * 4);
            muzzle.rectTransform.localRotation = Quaternion.Euler(0, 0, 4);
        }
        Slant("Edge top", Color.white, BandHeight - Rise - 10, 0);
        Slant("Edge bottom", Color.white, 0, BandHeight - Rise - 10);

        title = Words(Loc.T("긴급 방수"), 112, Color.white, TextAlignmentOptions.BottomRight, -90, 240, out titleGroup);
        words = Words(Loc.T("최대 수압, 개방!"), 48, new Color32(255, 214, 92, 255), TextAlignmentOptions.TopRight, 100, 130, out wordsGroup);

        flash = StoryPlayer.Panel(transform, "Flash", Color.clear);
        flash.raycastTarget = false;
        Fill(flash.rectTransform);
        Draw();
    }

    // 위아래를 줄이면 같은 기울기의 얇은 띠가 되어 가장자리 선으로도 쓴다.
    private SlantBand Slant(string label, Color color, float bottom, float top)
    {
        var shape = new GameObject(label, typeof(RectTransform)).AddComponent<SlantBand>();
        shape.transform.SetParent(band, false);
        shape.color = color;
        shape.rise = Rise;
        shape.raycastTarget = false;
        Fill(shape.rectTransform);
        shape.rectTransform.offsetMin = new Vector2(0, bottom);
        shape.rectTransform.offsetMax = new Vector2(0, -top);
        return shape;
    }

    private RectTransform Words(string value, float size, Color color, TextAlignmentOptions align, float down, float height, out CanvasGroup group)
    {
        var root = (RectTransform)new GameObject("Words", typeof(RectTransform)).transform;
        root.SetParent(transform, false);
        root.pivot = new Vector2(1, .5f);
        StoryPlayer.Place(root, new Vector2(1, .5f), new Vector2(-60, -down), new Vector2(570, height));
        group = root.gameObject.AddComponent<CanvasGroup>();
        // 두꺼운 남색 테두리는 같은 글자를 여덟 방향으로 깔아 만든다. 도트 글꼴의 모서리가 그대로 남는다.
        float edge = size / 16;
        for (int i = 0; i <= 8; i++)
        {
            TextMeshProUGUI text = StoryPlayer.Label(root, size, align, i < 8 ? new Color32(12, 20, 56, 255) : color);
            text.text = value;
            Fill(text.rectTransform);
            if (i < 8) text.rectTransform.anchoredPosition = Quaternion.Euler(0, 0, i * 45) * Vector2.right * edge;
        }
        return root;
    }

    private static void Fill(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }

    private void Update()
    {
        bool skip = time > 0 && (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space)
            || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape));
        // 잠깐 멈칫해도 장면이 통째로 넘어가지 않게 한 번에 흐르는 시간을 제한한다.
        float before = time;
        time += Mathf.Min(Time.unscaledDeltaTime, .05f);
        if (skip) time = Mathf.Max(time, CloseAt);
        if (before < FlashAt && time >= FlashAt && !skip) GameAudio.Play("shoot");
        if (time >= Length)
        {
            Destroy(gameObject);
            return;
        }
        Draw();
    }

    // start부터 seconds 동안 0에서 1로 간다. 끝으로 갈수록 느려진다.
    private float Ease(float start, float seconds)
    {
        float left = 1 - Mathf.Clamp01((time - start) / seconds);
        return 1 - left * left * left;
    }

    private void Draw()
    {
        float close = Mathf.Clamp01((time - CloseAt) / (Length - CloseAt));
        dim.color = new Color(0, 0, 0, .65f * Mathf.Clamp01(time / .12f) * (1 - close));
        band.localScale = new Vector3(1, Ease(0, .18f) * (1 - close * close), 1);
        art.anchoredPosition = new Vector2(Mathf.Lerp(-1000, 150, Ease(.06f, .3f)) + 30 * Mathf.Max(0, time - .3f), -47);
        for (int i = 0; i < lines.Length; i++)
        {
            // 줄마다 빠르기를 달리해 왼쪽으로 흘려보낸다.
            float x = 1400 - Mathf.Repeat(i * 977 + time * (1900 + i % 5 * 450), 2800);
            lines[i].anchoredPosition = new Vector2(x, (i + .5f) / lines.Length * (BandHeight - Rise) - (BandHeight - Rise) / 2 + x * Rise / BandWidth);
        }
        Slide(title, titleGroup, Ease(.24f, .22f), close);
        Slide(words, wordsGroup, Ease(.42f, .22f), close);

        float shot = time - FlashAt;
        if (muzzle)
        {
            muzzle.enabled = shot >= 0 && close <= 0;
            muzzle.sprite = effects.muzzle[Mathf.Clamp((int)(shot * 15), 0, effects.muzzle.Length - 1)];
        }
        // 쏘는 순간 화면이 한 번 하얗게 번지고, 걷히면 전투로 돌아온다.
        flash.color = new Color(.86f, .95f, 1, .7f * Mathf.Clamp01((shot - .1f) / .12f) * (1 - close));
    }

    private static void Slide(RectTransform rect, CanvasGroup group, float shown, float close)
    {
        group.alpha = shown * (1 - close);
        rect.anchoredPosition = new Vector2(-60 + 420 * (1 - shown), rect.anchoredPosition.y);
    }
}

/// <summary>왼쪽 아래에서 오른쪽 위로 기운 띠.</summary>
public sealed class SlantBand : MaskableGraphic
{
    public float rise;

    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        Rect area = GetPixelAdjustedRect();
        mesh.Clear();
        mesh.AddVert(new Vector3(area.xMin, area.yMin), color, Vector2.zero);
        mesh.AddVert(new Vector3(area.xMin, area.yMax - rise), color, Vector2.up);
        mesh.AddVert(new Vector3(area.xMax, area.yMax), color, Vector2.one);
        mesh.AddVert(new Vector3(area.xMax, area.yMin + rise), color, Vector2.right);
        mesh.AddTriangle(0, 1, 2);
        mesh.AddTriangle(0, 2, 3);
    }
}
