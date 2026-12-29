using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class MainScreenBG : MonoBehaviour
{
    public GameObject SettingPanel;
    private bool isSettingPanel = false;

    [SerializeField] private Button resumeBtn;

    [SerializeField] private StartMenu startMenu;

    private void Awake() => startMenu.AddLanguages(gameObject, (RectTransform)SettingPanel.transform.Find("Panel/SettingMenu"));

    private void Start()
    {
        // 읽을 수 없는 저장은 없는 것으로 본다.
        PlayerSaveData save = PlayerStateSaveManager.instance.Load();
        resumeBtn.interactable = save != null;
        startMenu.ShowSave(save);
    }

    public void LoadStageScene()
    {
        SceneLoader.LoadStageScene();
    }

    public void LoadDeckBuildingScene()
    {
        ChapterManager.instance.ResetToChapter1();
        PlayerStateSaveManager.instance.Delete();
        // 이어하기로 지도만 열고 나온 뒤라면 복원을 기다리는 지난 저장이 남아 있다.
        PlayerStateSaveManager.instance.ClearPendingRestore();
        PlayerStateSaveManager.instance.IsLoadingFromSave = false;
        StageSaveManager.ResetStage();
        RunRecord.Reset();
        // 씬을 넘어 남아 있는 아이가 지난 게임의 체력, 능력치, 증강을 새 게임으로 가져가지 않게 한다.
        if (PlayerManager.instance) Destroy(PlayerManager.instance.gameObject);
        // 처음 시작하는 플레이어는 프롤로그와 튜토리얼을 거친다.
        if (StoryFlow.PrologueDone) SceneLoader.LoadDeckBuildingScene();
        else UnityEngine.SceneManagement.SceneManager.LoadScene("PrologueScene");
    }

    public void ResumeButton()
    {
        // 쓰러진 판의 능력치가 남지 않게 아이를 저장에서 새로 만든다.
        if (PlayerManager.instance) Destroy(PlayerManager.instance.gameObject);
        PlayerSaveData save = PlayerStateSaveManager.instance.Load();
        if (save != null && save.pickDeck)
        {
            // 보스를 쓰러뜨린 뒤 덱을 정하기 전에 끈 저장이다.
            PlayerStateSaveManager.instance.IsLoadingFromSave = false;
            save = PlayerStateSaveManager.instance.Resume();
            CardDatabaseManager.Ensure().RestoreDeckFromSave(save.deck, save.bench);
            ChapterManager.instance.IsChapterTransition = true;
            SceneLoader.LoadDeckBuildingScene();
            return;
        }
        PlayerStateSaveManager.instance.IsLoadingFromSave = true;
        SceneLoader.LoadStageScene();
    }

    public void OnSettingPanel()
    {
        if (isSettingPanel)
        {
            isSettingPanel = false;
            SettingPanel.SetActive(isSettingPanel);
        }
        else
        {
            isSettingPanel = true;
            SettingPanel.SetActive(isSettingPanel);
        }
        
    }

    public void ExitButtonClick()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}
