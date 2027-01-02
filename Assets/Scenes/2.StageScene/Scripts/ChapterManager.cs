using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 챕터 진행 상태를 관리하는 순수 C# 싱글톤.
/// MonoBehaviour가 아니므로 씬에 배치할 필요 없이 첫 접근 시 자동 생성된다.
/// </summary>
public class ChapterManager
{
    private static ChapterManager _instance;
    public static ChapterManager instance => _instance ??= new ChapterManager();

    private ChapterData[] _allChapters;

    /// <summary>챕터를 깼을 때 회복하는 비율(최대 체력 기준 %).</summary>
    public const int ChapterHealPercent = 10;

    public int CurrentChapterId { get; private set; } = 1;

    /// <summary>챕터 보스 클리어 후 DeckBuildingScene 진입 시 현재 덱을 사전 선택하도록 DeckManager에 알림.</summary>
    public bool IsChapterTransition { get; set; } = false;

    /// <summary>Resources/Chapters/ 에서 ChapterData를 로드한다. StageMgr.Start()에서 호출.</summary>
    public void Initialize()
    {
        if (_allChapters != null && _allChapters.Length > 0) return;

        _allChapters = Resources.LoadAll<ChapterData>("Chapters");
        System.Array.Sort(_allChapters, (a, b) => a.chapterId.CompareTo(b.chapterId));
        Debug.Log($"[ChapterManager] 챕터 데이터 {_allChapters.Length}개 로드 완료");
    }

    public ChapterData GetCurrentChapter()
    {
        if (_allChapters == null || _allChapters.Length == 0)
        {
            Debug.LogWarning("[ChapterManager] 챕터 데이터가 로드되지 않았습니다. Initialize()를 먼저 호출하세요.");
            return null;
        }

        foreach (ChapterData chapter in _allChapters)
        {
            if (chapter.chapterId == CurrentChapterId)
                return chapter;
        }

        Debug.LogWarning($"[ChapterManager] chapterId={CurrentChapterId}에 해당하는 ChapterData를 찾지 못했습니다.");
        return _allChapters[0];
    }

    /// <summary>세이브 복원 시 챕터를 지정한다.</summary>
    private static void ResetChapterEffects()
    {
        if (LeakDataManager.Current) LeakDataManager.Current.ResetChapter();
        if (GraphicOverloadManager.Current) GraphicOverloadManager.Current.ResetChapter();
    }

    public void SetChapter(int id)
    {
        if (CurrentChapterId != id) ResetChapterEffects();
        CurrentChapterId = id;
        Debug.Log($"[ChapterManager] 챕터 {id}로 복원");
    }

    /// <summary>다음 챕터로 이동하며 스테이지 클리어 데이터를 초기화한다.</summary>
    public void AdvanceChapter()
    {
        ResetChapterEffects();
        if (PlayerManager.instance) PlayerManager.instance.ResetUltimate();
        CurrentChapterId++;
        StageSaveManager.ResetStage();
        IsChapterTransition = true;
        Debug.Log($"[ChapterManager] 챕터 {CurrentChapterId}로 진행");
    }

    /// <summary>새 게임 시작 시 챕터를 1로 초기화한다.</summary>
    public void ResetToChapter1()
    {
        ResetChapterEffects();
        CurrentChapterId = 1;
        IsChapterTransition = false;
        StoryFlow.ResetProgress();
        Debug.Log("[ChapterManager] 새 게임: 챕터 1로 초기화");
    }

    // 연속 사격의 남은 탄이 클리어를 다시 부르는 것을 막는다.
    // 전투 씬마다 새로 생기는 GameManager를 기억하므로 재시도하면 저절로 풀린다.
    private GameManager _clearedBattle;

    /// <summary>보스 처치 후 결말 장면을 보여 주고, 장면이 끝난 뒤에만 진행을 확정한다.</summary>
    public void HandleBossClear()
    {
        if (_clearedBattle && _clearedBattle == GameManager.Instance) return;
        _clearedBattle = GameManager.Instance;
        GameAudio.Play("boss_down");
        if (GameManager.Instance) GameManager.Instance.StartCoroutine(CoBossClear());
        else FinishBossClear();
    }

    private IEnumerator CoBossClear()
    {
        yield return new WaitForSeconds(1.4f); // 보스가 쓰러지는 모습을 보여 준다.
        if (PlayerManager.instance && PlayerManager.instance.currentHP <= 0) yield break;
        ChapterData current = GetCurrentChapter();
        if (current != null && current.isFinalChapter) StoryPlayer.Play("5_Ending", FinishBossClear);
        else
        {
            yield return CoBossReward();
            if (PlayerManager.instance && PlayerManager.instance.currentHP <= 0) yield break;
            StoryFlow.Once($"{CurrentChapterId}_Clear", FinishBossClear);
        }
    }

    private static IEnumerator CoBossReward()
    {
        CardChoicePanel choice = UIManager.Ins ? UIManager.Ins.choicePanel : null;
        if (!choice || !VirusSpawn.instance || !choice.panel.TryGetComponent(out UpDownMgr reward)) yield break;

        VirusSpawn.instance.EndBattle();
        for (float wait = 0; wait < 5 && PlayerManager.instance.ResolvingTurn; wait += Time.deltaTime) yield return null;
        if (PlayerManager.instance.currentHP <= 0) yield break;
        PlayerManager.instance.BattleWon();

        bool done = false;
        reward.SetBossReward(() => done = true);
        choice.ShowPanel();
        while (!done) yield return null;
        choice.panel.SetActive(false);
    }

    /// <summary>최종 챕터이면 게임 클리어, 아니면 다음 챕터 덱 편집으로 이동한다.</summary>
    private void FinishBossClear()
    {
        RunRecord.Current.stages++;
        ChapterData current = GetCurrentChapter();
        if (current != null && current.isFinalChapter)
        {
            if (GameManager.Instance != null)
                GameManager.Instance.GameClear();
            else
                Debug.LogError("[ChapterManager] GameManager.Instance가 null입니다.");
        }
        else
        {
            StageRewards.Heal(ChapterHealPercent);
            AdvanceChapter();
            PlayerStateSaveManager.instance.SaveProgress(pickDeck: true);
            SceneManager.LoadScene("DeckBuildingScene");
        }
    }
}
