using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>스테이지 화면의 진행. 규칙은 StageMap, 그림은 StageBoard가 맡는다.</summary>
public class StageMgr : MonoBehaviour
{
    public static StageMgr Instance;

    private StageBoard board;
    private bool loading;
    private SpriteRenderer mapActor;

    /// <summary>고른 칸. 아무것도 고르지 않았으면 -1.</summary>
    public int Selected { get; private set; } = -1;
    public static StageMap Map => StageSaveManager.Map;

    // ─── 개발자 단축키: F1~F5 → 각 스테이지 보스씬 직행 ────────
#if UNITY_EDITOR
    private void Update()
    {
        for (int i = 0; i < 5; i++)
        {
            if (!Input.GetKeyDown(KeyCode.F1 + i)) continue;
            ChapterManager.instance.SetChapter(i + 1);
            Load(ChapterManager.instance.GetCurrentChapter().bossSceneName);
            return;
        }
    }
#endif

    private void Start()
    {
        if (Instance == null) Instance = this;
        Application.targetFrameRate = 60;
        QualitySettings.vSyncCount = 0;
        ChapterManager.instance.Initialize();

        if (PlayerStateSaveManager.instance.IsLoadingFromSave)
        {
            RestoreFromSaveFile();
            PlayerStateSaveManager.instance.IsLoadingFromSave = false;
        }

        if (ChapterManager.instance.GetCurrentChapter()?.normalStageCount == 0)
        {
            StoryFlow.Once($"{ChapterManager.instance.CurrentChapterId}_Enter", EnterBoss);
            return;
        }
        if (PlayerManager.instance && PlayerManager.instance.TryGetComponent(out SpriteRenderer actor))
        {
            mapActor = actor;
            mapActor.forceRenderingOff = true;
        }
        board = StageBoard.Create(this);
        AutoSelect();
        board.Refresh(Map.turn > 0);
        PlayStory();
    }

    private void OnDestroy()
    {
        if (mapActor) mapActor.forceRenderingOff = false;
        if (Instance == this) Instance = null;
    }

    private static void PlayStory()
    {
        // 4챕터의 마지막 장면은 중심부에 도착한 장면이므로 출구를 찾았을 때만 보여 준다.
        int step = Map.chapter != 4 ? Map.wins : Map.BossOpen ? StageMap.Goal : Mathf.Min(Map.wins, StageMap.Goal - 1);
        StoryFlow.OnMap(Map.chapter, step);
    }

    private void RestoreFromSaveFile()
    {
        PlayerSaveData save = PlayerStateSaveManager.instance.Load();
        if (save == null)
        {
            Debug.LogWarning("[StageMgr] 세이브 파일 불러오기 실패 — 새 게임 상태 유지");
            return;
        }
        ChapterManager.instance.SetChapter(save.currentChapterId > 0 ? save.currentChapterId : 1);
        StageSaveManager.ResetStage();
        if (save.map != null && save.map.chapter == ChapterManager.instance.CurrentChapterId) StageSaveManager.Map = save.map;
        else if (ChapterManager.instance.GetCurrentChapter().normalStageCount > 0)
        {
            // 지도가 없던 때의 저장은 새 지도에 이긴 횟수만 옮긴다.
            Map.wins = save.clearedStageIds.Count;
            StageSaveManager.Write();
        }
        RunRecord.Restore(save.record);
        PlayerStateSaveManager.instance.SetPendingRestore(save);
    }

    // ── 고르기와 들어가기 ────────────────────────────────────────

    /// <summary>보스에게 갈 수 있는 자리인가. 미로에서는 출구에 서 있어야 한다.</summary>
    public bool AtBoss => Map.BossOpen && (Map.chapter != 4 || Map.rooms[Map.current].kind == RoomKind.Exit);

    public void Select(int room)
    {
        if (loading) return;
        if (Map.chapter == 4 && Map.rooms[room].done && Map.rooms[room] != Map.rooms[Map.current])
        {
            // 지나온 칸은 싸우지 않고 되돌아간다.
            Map.current = room;
            StageSaveManager.Write();
            AutoSelect();
        }
        else if (Map.Choices().Contains(room)) Selected = room;
        else return;
        board.Refresh(false);
    }

    private void AutoSelect()
    {
        List<int> choices = Map.Choices();
        Selected = choices.Count == 1 && !AtBoss ? choices[0] : -1;
    }

    /// <summary>고른 칸으로 들어간다. 보스가 열렸고 고른 칸이 없으면 보스에게 간다.</summary>
    public void Enter()
    {
        if (loading) return;
        if (Selected < 0)
        {
            if (AtBoss) EnterBoss();
            return;
        }
        StageRoom room = Map.rooms[Selected];
        switch (room.kind)
        {
            case RoomKind.Repair:
                int healed = StageRewards.Heal(Map.HealPercent(Selected));
                Pass();
                GameAudio.Play("heal");
                board.Notice(healed > 0 ? Loc.F($"수리를 마쳤습니다. 체력 {healed} 회복") : Loc.T("수리를 마쳤습니다. 체력이 이미 가득합니다."));
                break;
            case RoomKind.Exit:
                Pass();
                PlayStory();
                break;
            default:
                StageSaveManager.CurrentStageIdx = Selected;
                Load("IntegratedScene");
                break;
        }
    }

    /// <summary>싸우지 않는 칸을 끝낸다.</summary>
    private void Pass()
    {
        StageSaveManager.ClearStage(Selected);
        AutoSelect();
        board.Refresh(true);
    }

    public void EnterBoss()
    {
        if (loading || !StageSaveManager.CanEnterBossStage()) return;
        ChapterData chapter = ChapterManager.instance.GetCurrentChapter();
        StoryFlow.Once($"{ChapterManager.instance.CurrentChapterId}_Boss", () => Load(chapter.bossSceneName));
    }

    public void BackToMain() => Load("MainScene");

    private void Load(string scene)
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadScene(scene);
    }
}
