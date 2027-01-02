using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 화면에 나오는 글자의 번역. 한국어 원문이 열쇠이고, 번역이 없으면 원문을 그대로 쓴다.
/// 번역은 Resources/Localization/Strings.csv에 있다. 만드는 방법은 ConceptArt/Localization/README.md에 적었다.
/// </summary>
public static class Loc
{
    public static readonly string[] Codes = { "ko", "en", "ja", "zh-Hans", "zh-Hant" };
    /// <summary>언어를 고르는 화면에 쓰는, 그 언어로 적은 이름.</summary>
    public static readonly string[] Names = { "한국어", "English", "日本語", "简体中文", "繁體中文" };

    private const string SaveKey = "Language";

    private static readonly Dictionary<string, string> table = new();
    private static readonly TMP_FontAsset[] made = new TMP_FontAsset[5];

    public static int Index { get; private set; }
    public static bool Korean => Index == 0;
    public static bool English => Index == 1;
    /// <summary>띄어쓰기 없이 줄을 바꾸는 언어.</summary>
    public static bool Unspaced => Index >= 2;
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Begin()
    {
        Changed = null;
        Array.Clear(made, 0, made.Length);
        int saved = Array.IndexOf(Codes, PlayerPrefs.GetString(SaveKey, ""));
        Load(saved >= 0 ? saved : FromSystem());
        SceneManager.sceneLoaded -= OnScene;
        SceneManager.sceneLoaded += OnScene;
        Application.quitting -= DropFonts;
        Application.quitting += DropFonts;
    }

    // 에디터가 장면을 다시 불러오지 않고 시작하면 첫 장면은 sceneLoaded를 거치지 않는다. 이미 붙은 글자는 건너뛴다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void ApplyFirst()
    {
        for (int i = 0; i < SceneManager.sceneCount; i++) OnScene(SceneManager.GetSceneAt(i), LoadSceneMode.Single);
    }

    private static int FromSystem() => Application.systemLanguage switch
    {
        SystemLanguage.Korean => 0,
        SystemLanguage.Japanese => 2,
        SystemLanguage.ChineseTraditional => 4,
        SystemLanguage.Chinese or SystemLanguage.ChineseSimplified => 3,
        _ => 1
    };

    public static void Set(int index)
    {
        PlayerPrefs.SetString(SaveKey, Codes[index]);
        PlayerPrefs.Save();
        if (index == Index) return;
        Load(index);
        foreach (var label in Resources.FindObjectsOfTypeAll<LocLabel>()) label.Refresh();
        Changed?.Invoke();
    }

    // ── 번역 ─────────────────────────────────────────────────────

    /// <summary>글자를 지금 언어로 바꾼다. 앞뒤 공백은 그대로 둔다.</summary>
    public static string T(string text)
    {
        if (Korean || string.IsNullOrEmpty(text)) return text;
        string key = text.Replace("\r", "").Trim();
        if (!table.TryGetValue(key, out string found)) return text;
        int lead = 0, tail = text.Length;
        while (lead < text.Length && char.IsWhiteSpace(text[lead])) lead++;
        while (tail > lead && char.IsWhiteSpace(text[tail - 1])) tail--;
        return text.Substring(0, lead) + found + text.Substring(tail);
    }

    /// <summary>수치가 들어가는 글자. 원문의 {} 자리가 {0}, {1}로 번역표에 들어간다.</summary>
    public static string F(FormattableString text) => string.Format(T(text.Format), text.GetArguments());

    // ── 글꼴과 장면에 저장된 글자 ────────────────────────────────

    /// <summary>한자와 가나가 섞인 글자는 도트 글꼴 하나로 맞춘다. 나눔고딕은 한자가 일부만 있어 획이 뒤섞인다.</summary>
    public static TMP_FontAsset Font(TMP_FontAsset font) =>
        Unspaced && font && font.atlasPopulationMode == AtlasPopulationMode.Dynamic ? TMP_Settings.defaultFontAsset : font;

    /// <summary>프리팹이나 장면에 적힌 글자를 번역하고, 길어진 문장이 칸을 넘지 않게 한다.</summary>
    public static void Apply(GameObject root)
    {
        foreach (var text in root.GetComponentsInChildren<TMP_Text>(true))
            if (!text.GetComponent<LocLabel>()) text.gameObject.AddComponent<LocLabel>().Bind(text);
    }

    private static void OnScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects()) Apply(root);
    }

    private static void Load(int index)
    {
        Index = index;
        table.Clear();
        if (index > 0)
        {
            var asset = Resources.Load<TextAsset>("Localization/Strings");
            var rows = asset ? ReadCsv(asset.text) : new List<List<string>>();
            for (int i = 1; i < rows.Count; i++)
                if (rows[i].Count > index && rows[i][index] != "") table[rows[i][0]] = rows[i][index];
            if (rows.Count == 0) Debug.LogError("[Loc] 번역표가 없습니다");
        }
        SetFonts();
    }

    /// <summary>지금 언어의 글꼴을 먼저 찾게 하고, 언어 이름에 필요한 나머지를 뒤에 둔다.</summary>
    private static void SetFonts()
    {
        var list = TMP_Settings.fallbackFontAssets;
        var fonts = Resources.Load<LocFonts>("Localization/Fonts");
        if (list == null || !fonts) { Debug.LogError("[Loc] 글꼴 목록이 없습니다"); return; }
        list.RemoveAll(font => !font || Array.IndexOf(made, font) >= 0);
        if (fonts.sources[Index]) AddFont(Index);
        for (int i = 0; i < fonts.sources.Length; i++) if (i != Index && fonts.sources[i]) AddFont(i);

        void AddFont(int i)
        {
            if (!made[i])
            {
                made[i] = TMP_FontAsset.CreateFontAsset(fonts.sources[i], 56, 6, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 2048);
                made[i].name = fonts.sources[i].name;
            }
            list.Add(made[i]);
        }
    }

    // 실행 중에 만든 글꼴이 에디터의 TMP 설정에 남지 않게 한다.
    private static void DropFonts() => TMP_Settings.fallbackFontAssets?.RemoveAll(font => !font || Array.IndexOf(made, font) >= 0);

    /// <summary>따옴표 안의 쉼표와 줄바꿈을 지키는 CSV 읽기.</summary>
    private static List<List<string>> ReadCsv(string text)
    {
        var rows = new List<List<string>>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false;
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (quoted)
            {
                if (c != '"') { if (c != '\r') cell.Append(c); }
                else if (i + 1 < text.Length && text[i + 1] == '"') { cell.Append('"'); i++; }
                else quoted = false;
            }
            else if (c == '"') quoted = true;
            else if (c == ',') { row.Add(cell.ToString()); cell.Clear(); }
            else if (c == '\n') { row.Add(cell.ToString()); cell.Clear(); rows.Add(row); row = new List<string>(); }
            else if (c != '\r') cell.Append(c);
        }
        if (cell.Length > 0 || row.Count > 0) { row.Add(cell.ToString()); rows.Add(row); }
        return rows;
    }
}
