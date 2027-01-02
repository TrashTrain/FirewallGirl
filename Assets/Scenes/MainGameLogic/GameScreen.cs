using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 화면 모드와 해상도. 게임이 켜질 때 저장된 값을 적용하고, 설정 창(LanguagePicker)이 바꾼다.
/// 모든 화면을 16:9에 맞춰 만들었으므로 정해 둔 크기만 고를 수 있다. 비율이 다른 모니터의 전체 화면에는 검은 띠가 생긴다.
/// </summary>
public sealed class GameScreen : MonoBehaviour
{
    private const string FullKey = "ScreenFull", HeightKey = "ScreenHeight";

    // 가장 작은 크기에서도 카드 글자를 읽을 수 있다.
    private static readonly int[] Heights = { 720, 900, 1080, 1440, 2160 };
    private static float settled;

    public static bool Full { get; private set; }
    public static int Height { get; private set; }
    public static int Width => WidthOf(Height);
    public static event Action Changed;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        Changed = null;
        // 실행 인자로 크기를 정했으면 따른다.
        bool forced = Array.IndexOf(Environment.GetCommandLineArgs(), "-screen-width") >= 0;
        Full = forced ? Screen.fullScreen : PlayerPrefs.GetInt(FullKey, 1) == 1;
        Height = Fit(Options(Full), forced ? Screen.height : PlayerPrefs.GetInt(HeightKey, int.MaxValue));
        if (Application.isEditor) return; // 에디터의 크기는 Game 창이 정한다.
        if (!forced) Apply();
        var go = new GameObject("GameScreen");
        DontDestroyOnLoad(go);
        go.AddComponent<GameScreen>();
    }

    /// <summary>화면 모드를 바꾼다. 해상도는 그 모드에서 가장 큰 것으로 맞춘다.</summary>
    public static void SetFull(bool full) => Set(full, int.MaxValue);

    /// <summary>해상도를 목록에서 step만큼 옮긴다. 끝에서는 처음으로 돌아간다.</summary>
    public static void Step(int step)
    {
        List<int> options = Options(Full);
        Set(Full, options[(options.IndexOf(Height) + step + options.Count) % options.Count]);
    }

    private static void Set(bool full, int height)
    {
        Full = full;
        Height = Fit(Options(full), height);
        PlayerPrefs.SetInt(FullKey, full ? 1 : 0);
        PlayerPrefs.SetInt(HeightKey, Height);
        PlayerPrefs.Save();
        Apply();
        Changed?.Invoke();
    }

    private static void Apply()
    {
        settled = Time.realtimeSinceStartup + 1;
        Screen.SetResolution(Width, Height, Full ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
    }

    // Alt+Enter로 바꾼 화면 모드도 설정에 남기고, 창이 모니터보다 커지지 않게 크기를 다시 맞춘다.
    private void Update()
    {
        if (Time.realtimeSinceStartup > settled && Screen.fullScreen != Full) SetFull(Screen.fullScreen);
    }

    private static int WidthOf(int height) => height * 16 / 9;

    /// <summary>이 모니터에 들어가는 크기. 창은 제목 줄이 있어 모니터보다 작아야 한다.</summary>
    private static List<int> Options(bool full)
    {
        int room = full ? 0 : 1, width = Display.main.systemWidth, height = Display.main.systemHeight;
        var options = new List<int>();
        foreach (int each in Heights)
            if (options.Count == 0 || WidthOf(each) + room <= width && each + room <= height) options.Add(each);
        return options;
    }

    private static int Fit(List<int> options, int height)
    {
        int best = options[0];
        foreach (int each in options) if (each <= height) best = each;
        return best;
    }
}
