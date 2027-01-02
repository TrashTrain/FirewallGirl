using System;
using System.Collections;
using UnityEngine;

/// <summary>
/// 시나리오가 나오는 시점을 정한다. 본 장면은 PlayerPrefs에 남기며 새 게임에서 지운다.
/// 장면 이름은 Resources/Story/{챕터}_{시점}.csv와 같다.
/// </summary>
public static class StoryFlow
{
    public static readonly string[] Scenes =
    {
        "1_Enter", "1_Boss", "1_Clear",
        "2_Enter", "2_Map1", "2_Boss", "2_Desperate", "2_Clear",
        "3_Enter", "3_Map1", "3_Boss", "3_Clear",
        "4_Enter", "4_Map1", "4_Map2", "4_Map3", "4_Map6", "4_Boss", "4_Clear",
        "5_Enter", "5_Boss", "5_Ambush", "5_Rescue", "5_Render", "5_Ending"
    };
    const string PrologueKey = "Story_PrologueDone";
    static string Key(string id) => "Story_" + id;

    public static bool Seen(string id) => PlayerPrefs.GetInt(Key(id), 0) == 1;

    /// <summary>처음 볼 때만 재생한다. 이미 봤으면 바로 다음 단계로 넘어간다.</summary>
    public static void Once(string id, Action next = null)
    {
        if (Seen(id)) { next?.Invoke(); return; }
        StoryPlayer.Play(id, () =>
        {
            PlayerPrefs.SetInt(Key(id), 1);
            PlayerPrefs.Save();
            next?.Invoke();
        });
    }

    /// <summary>전투 코루틴 안에서 장면이 끝날 때까지 기다린다.</summary>
    public static IEnumerator Co(string id)
    {
        bool finished = false;
        Once(id, () => finished = true);
        while (!finished) yield return null;
    }

    /// <summary>지도에 들어왔을 때. 진입 장면 뒤에 지금 완료 수에 맞는 장면을 이어 보여 준다.</summary>
    public static void OnMap(int chapter, int cleared) =>
        Once($"{chapter}_Enter", () =>
        {
            string id = $"{chapter}_Map{cleared}";
            if (cleared > 0 && Array.IndexOf(Scenes, id) >= 0) Once(id);
        });

    public static void ResetProgress()
    {
        foreach (string id in Scenes) PlayerPrefs.DeleteKey(Key(id));
        PlayerPrefs.Save();
    }

    /// <summary>프롤로그와 튜토리얼을 끝낸 적이 있으면 새 게임에서 덱 구성으로 바로 간다.</summary>
    public static bool PrologueDone
    {
        get => PlayerPrefs.GetInt(PrologueKey, 0) == 1;
        set { PlayerPrefs.SetInt(PrologueKey, value ? 1 : 0); PlayerPrefs.Save(); }
    }
}
