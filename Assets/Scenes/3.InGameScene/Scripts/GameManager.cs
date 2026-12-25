using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class GameManager : MonoBehaviour
{
    static public bool PlayerTurn = false;
    static public GameManager Instance = null;

    public int enemyCount = 0;
    

   // private bool checkTurn;
    void Awake()
    {
        Instance = this;
        PlayerTurn = true;
        Virus.OnBossDeath += HandleBossDeathEvent;
    }

    private void OnDestroy()
    {
        Virus.OnBossDeath -= HandleBossDeathEvent;
    }

    private void HandleBossDeathEvent()
    {
        ChapterManager.instance.HandleBossClear();
    }

    private void Start()
    {
        if (PlayerManager.instance != null)
        {
            PlayerSaveData pending = PlayerStateSaveManager.instance.PendingRestoreData;
            if (pending != null)
            {
                // 이어하기 경로: 스탯·증강체·덱 복원
                if (pending.currentChapterId == 3)
                    LeakDataManager.Instance.Restore(pending.collectedData, pending.highestCollection);
                if (pending.currentChapterId == 4)
                    GraphicOverloadManager.Instance.Restore(pending.frameDropStacks);
                PlayerManager.instance.RestoreFromSave(pending);
                PlayerManager.instance.RestoreAugments(pending.augmentIds);

                if (CardDatabaseManager.instance == null)
                {
                    // DeckBuildingScene을 거치지 않으므로 CDM이 없음 — 동적 생성
                    // AddComponent 즉시 Awake()가 실행되어 카드 딕셔너리가 채워짐
                    var go = new GameObject("CardDatabaseManager");
                    go.AddComponent<CardDatabaseManager>();
                }
                CardDatabaseManager.instance.RestoreDeckFromSave(pending.deck, pending.bench);
                PlayerStateSaveManager.instance.ClearPendingRestore();
            }

            // 이어하기/일반 경로 공통: Start()에서 실행하므로 handContainer·PlayerStatusUI 재연결 완료 보장
            PlayerManager.instance.InitializeBattleDeck();
            PlayerManager.instance.OnTurnEndProcess();
            PlayerManager.instance.currentCost = PlayerManager.instance.TotalCost;
        }

        if (EnemyTurnManager.Instance != null)
        {
            EnemyTurnManager.Instance.InitEnemyIntents();
        }

        // 튜토리얼 중에는 TutorialManager가 타이밍을 제어하므로 자동 드로우를 건너뜀
        if (PlayerManager.instance != null && TutorialManager.instance == null)
        {
            PlayerManager.instance.PreparePlayerTurn();
            ChapterBattleUI.Attach(FindObjectOfType<VirusSpawn>());
            PlayerManager.instance.UpdateUI();
        }
    }
    public void OnTrunButtonClick()
    {
        // true -> PlayerTurn���� �ٲٱ�
        //if (PlayerTurn)
        //{
        //    Debug.Log("�� �ѱ�� ����");
        //    PlayerTurn = !PlayerTurn;
        //    SequenceTurn.instance.SetResetSequenceCheck();

        //}
        if (!PlayerTurn) return; // �̹� �����̸� ����
        
        // �÷��̾� �� ����
        PlayerManager.instance.StartPlayerTurn();

        // EnemyTurnManager.Instance.StartEnemyTurn();
    }

    public void GameOver() => GameOverScreen.Enter(false);

    public void GameClear() => GameOverScreen.Enter(true);

    public void QuitGame()
    {
        // 스테이지 진입 시점 스냅샷으로 저장 (진행 중 변화는 버리고 직전 상태 보존)
        PlayerSaveData snapshot = PlayerStateSaveManager.instance.StageEntrySnapshot;
        if (snapshot != null)
        {
            PlayerStateSaveManager.instance.Save(snapshot);
        }
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }
}

// ���̷��� SO ������ ����
public class VirusSOData
{
    public List<VirusObjectSO> virusObjectList;

}
