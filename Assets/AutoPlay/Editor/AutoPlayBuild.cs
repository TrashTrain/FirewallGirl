using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>진행 확인용 자동 재생 빌드. 제품 이름을 따로 써서 본 게임의 저장과 섞이지 않는다.</summary>
public static class AutoPlayBuild
{
    [MenuItem("FirewallGirl/자동 진행 빌드")]
    public static void Build() => Run();

    public static void BuildFromCommandLine() => EditorApplication.Exit(Run() ? 0 : 1);

    static bool Run()
    {
        string product = PlayerSettings.productName;
        var mode = PlayerSettings.fullScreenMode;
        bool background = PlayerSettings.runInBackground, resize = PlayerSettings.resizableWindow;
        try
        {
            PlayerSettings.productName = "FirewallGirl_AutoPlay";
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.runInBackground = PlayerSettings.resizableWindow = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                locationPathName = "Builds/FirewallGirl_AutoPlay/FirewallGirl_AutoPlay.exe",
                target = BuildTarget.StandaloneWindows64,
                extraScriptingDefines = new[] { "AUTOPLAY" }
            });
            Debug.Log("AUTOBUILD " + report.summary.result + " errors " + report.summary.totalErrors);
            return report.summary.result == BuildResult.Succeeded;
        }
        finally
        {
            PlayerSettings.productName = product;
            PlayerSettings.fullScreenMode = mode;
            PlayerSettings.runInBackground = background;
            PlayerSettings.resizableWindow = resize;
        }
    }
}
