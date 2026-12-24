using System.Collections.Generic;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using UnityEngine;
using TMPro;

public class StageMgr : MonoBehaviour
{
    public Button BackBtn;
    public Button StageChangeBtn;

    [Header("Boss Stage")]
    public Button bossStageBtn;

    public GameObject[] StageList;
    public Image[] StageImg;
    private Outline StageOutline;

    public int stageCnt = 0;
    public int clearStageCnt = 0;
    public TextMeshProUGUI stageCntTxt;
    public TextMeshProUGUI chapterCntTxt;
    public static StageMgr Instance;

    [Header("Stage Buttons")]
    [SerializeField] private Transform stageButtonContainer;
    private List<Button> StageButtons = new List<Button>();

    private int StageCount = 0;

    GameObject player;

    // ─── 개발자 단축키: F1~F5 → 각 스테이지 보스씬 직행 ────────
    private bool loading;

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

    void Start()
    {
        if (Instance == null)
            Instance = this;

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
            StoryFlow.Once($"{ChapterManager.instance.CurrentChapterId}_Enter", OnInBossStageButton);
            return;
        }
        BuildStageButtons();
        if (PlayerManager.instance && PlayerManager.instance.TryGetComponent(out SpriteRenderer actor))
        {
            mapActor = actor;
            mapActor.forceRenderingOff = true;
        }
        OnViewStageIndex();
        SetStageScene();
        OnViewStageCnt();
        StoryFlow.OnMap(ChapterManager.instance.CurrentChapterId, clearStageCnt);
    }

    private SpriteRenderer mapActor;

    private void OnDestroy()
    {
        if (mapActor) mapActor.forceRenderingOff = false;
        if (Instance == this) Instance = null;
    }

    private void BuildStageButtons()
    {
        StageButtons.Clear();
        ChapterData chapter = ChapterManager.instance.GetCurrentChapter();
        int count = chapter != null ? chapter.normalStageCount : 6;

        int i = 0;
        foreach (Transform child in stageButtonContainer)
        {
            Button btn = child.GetComponent<Button>();
            if (btn == null) continue;
            bool active = i < count;
            child.gameObject.SetActive(active);
            if (active) StageButtons.Add(btn);
            i++;
        }
    }

    private void RestoreFromSaveFile()
    {
        PlayerSaveData saveData = PlayerStateSaveManager.instance.Load();
        if (saveData == null)
        {
            Debug.LogWarning("[StageMgr] 세이브 파일 불러오기 실패 — 새 게임 상태 유지");
            return;
        }

        ChapterManager.instance.SetChapter(saveData.currentChapterId > 0 ? saveData.currentChapterId : 1);

        StageSaveManager.ResetStage();
        StageSaveManager.CurrentStageIdx = saveData.resumeStageIndex;
        foreach (int stageId in saveData.clearedStageIds)
            StageSaveManager.ClearStage(stageId);

        PlayerStateSaveManager.instance.SetPendingRestore(saveData);
        Debug.Log($"[StageMgr] PlayerPrefs 재구성 완료, 복원 예약 (재개 스테이지: {saveData.resumeStageIndex}, 챕터: {saveData.currentChapterId})");
    }

    private void OnViewStageCnt()
    {
        stageCnt = StageButtons.Count - clearStageCnt;
        int chapter = ChapterManager.instance.CurrentChapterId;
        string device = chapter switch { 1 => "HDD", 2 => "SSD", 3 => "RAM", 4 => "GPU", _ => "CPU" };
        var bossLabel = bossStageBtn.GetComponentInChildren<TMP_Text>(true);
        bossLabel.enableAutoSizing = false;
        bossLabel.fontSize = 46;
        var font = bossLabel.font;
        stageCntTxt.enableAutoSizing = chapterCntTxt.enableAutoSizing = false;
        stageCntTxt.font = chapterCntTxt.font = font;
        stageCntTxt.fontSize = 30;
        chapterCntTxt.fontSize = 41;
        stageCntTxt.color = chapterCntTxt.color = new Color32(22, 37, 65, 255);
        chapterCntTxt.text = $"CHAPTER  {chapter:00}    /    {device}";
        stageCntTxt.text = $"클리어   {clearStageCnt} / {StageButtons.Count}";
    }

    public void OnResetStageInfo()
    {
        StageSaveManager.ResetStage();
        clearStageCnt = 0;
        OnViewStageIndex();
        SetStageScene();
        OnViewStageCnt();
    }

    private void OnViewStageIndex()
    {
        for (int i = 0; i < StageButtons.Count; i++)
        {
            StageButtons[i].GetComponent<NomalStage>().stageIdx = i;
        }
    }

    private void SetStageScene()
    {
        clearStageCnt = 0;
        foreach (Button stage in StageButtons)
        {
            int id = stage.GetComponent<NomalStage>().stageIdx;
            bool cleared = StageSaveManager.IsStageCleared(id);
            stage.onClick.RemoveAllListeners();
            stage.interactable = !cleared;
            stage.GetComponent<NomalStage>().ShowState(cleared, bossStageBtn.GetComponentInChildren<TMP_Text>(true).font);
            if (cleared) clearStageCnt++;
            else stage.onClick.AddListener(() => EnterStage(id));
        }

        bool unlocked = StageSaveManager.CanEnterBossStage();
        bossStageBtn.onClick.RemoveAllListeners();
        bossStageBtn.gameObject.SetActive(unlocked);
        bossStageBtn.interactable = unlocked;
        bossStageBtn.image.color = new Color32(192, 35, 60, 255);
        if (unlocked) bossStageBtn.onClick.AddListener(OnInBossStageButton);
    }

    private void EnterStage(int id)
    {
        if (loading || id < 0 || id >= StageButtons.Count || StageSaveManager.IsStageCleared(id)) return;
        StageSaveManager.CurrentStageIdx = id;
        Load("IntegratedScene");
    }

    private void Load(string scene)
    {
        if (loading) return;
        loading = true;
        SceneManager.LoadScene(scene);
    }

    private void StageChangeBtnClick()
    {
        StageCount++;
        player.transform.position = StageList[StageCount].transform.position;

        StageOutline.enabled = !StageOutline.enabled;
    }

    public void BackBtnClick()
    {
        SceneManager.LoadScene("MainScene");
    }

    public void OnInStageButton()
    {
        EnterStage(StageSaveManager.CurrentStageIdx);
    }

    public void OnInBossStageButton()
    {
        ChapterData chapter = ChapterManager.instance.GetCurrentChapter();
        string bossScene = chapter != null ? chapter.bossSceneName : "Stage1BossScene";
        if (loading || !StageSaveManager.CanEnterBossStage()) return;
        StoryFlow.Once($"{ChapterManager.instance.CurrentChapterId}_Boss", () => Load(bossScene));
    }
}
