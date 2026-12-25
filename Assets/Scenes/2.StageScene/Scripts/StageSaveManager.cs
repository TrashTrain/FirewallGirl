using UnityEngine;

/// <summary>진행 중인 챕터의 지도를 보관한다. 저장 파일에는 PlayerStateSaveManager가 같은 지도를 넣는다.</summary>
public static class StageSaveManager
{
    private const string Key = "StageMap";
    private static StageMap map;

    /// <summary>지금 들어간 칸.</summary>
    public static int CurrentStageIdx = 0;

    /// <summary>현재 챕터의 지도. 없으면 새로 만든다.</summary>
    public static StageMap Map
    {
        get
        {
            int chapter = ChapterManager.instance.CurrentChapterId;
            if (map == null || map.chapter != chapter) map = JsonUtility.FromJson<StageMap>(PlayerPrefs.GetString(Key, ""));
            if (map == null || map.chapter != chapter)
            {
                map = StageMap.Create(chapter, Random.Range(1, int.MaxValue / 2));
                Write();
            }
            return map;
        }
        set { map = value; Write(); }
    }

    public static void Write()
    {
        PlayerPrefs.SetString(Key, JsonUtility.ToJson(map));
        PlayerPrefs.Save();
    }

    /// <summary>칸을 끝내고 지도를 다음 상태로 넘긴다.</summary>
    public static void ClearStage(int room)
    {
        // 수리와 출구는 싸우지 않으므로 클리어한 스테이지로 세지 않는다.
        StageRoom cleared = Map.rooms[room];
        if (!cleared.done && cleared.kind is RoomKind.Battle or RoomKind.Elite) RunRecord.Current.stages++;
        Map.Complete(room);
        Write();
    }

    /// <summary>지도를 버린다. 다음에 들어갈 때 새 지도가 만들어진다.</summary>
    public static void ResetStage()
    {
        map = null;
        CurrentStageIdx = 0;
        PlayerPrefs.DeleteKey(Key);
        PlayerPrefs.Save();
    }

    public static bool CanEnterBossStage()
    {
        ChapterData chapter = ChapterManager.instance.GetCurrentChapter();
        return chapter != null && chapter.normalStageCount == 0 || Map.BossOpen;
    }
}
