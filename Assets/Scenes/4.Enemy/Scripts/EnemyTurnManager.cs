using System.Collections;
using Unity.VisualScripting;
using UnityEngine;

public class EnemyTurnManager : MonoBehaviour
{
    public static EnemyTurnManager Instance;

    // 플레이어 턴 종료 직후 (적 행동 전) 발행되는 이벤트
    public static event System.Action OnPlayerTurnEnded;

    // 적 턴 종료 후 플레이어 턴 시작 직전에 발행되는 이벤트
    public static event System.Action OnPlayerTurnStarted;

    [SerializeField, Range(1f, 2f)] private float enemyActionDelay = 1.5f;
    private bool _running = false;

    private void Awake()
    {
        Instance = this;
    }

    private void Update()
    {
        if (!_running && !GameManager.PlayerTurn)
        {
            StartEnemyTurn();
        }
    }

    public void StartEnemyTurn()
    {
        // 중복 시작 방지
        if (_running) return;

        // 플레이어 턴일 때만 적 턴 시작 (원하면 유지)
        if (GameManager.PlayerTurn) return;

        _running = true;
        StartCoroutine(CoEnemyTurnSequence());
    }

    private IEnumerator CoEnemyTurnSequence()
    {
        Debug.Log("적 턴 시작");

        // 플레이어 턴 종료 직후 이벤트 발행 (적 행동 전)
        OnPlayerTurnEnded?.Invoke();

        // 현재 살아있는 Virus들 가져오기
        if (VirusSpawn.instance && VirusSpawn.instance.VictoryPending) yield break;
        // 플레이어의 마지막 사격 복귀 후 한 번만 쉰다. 연속 타격과 적 사이에는 적용하지 않는다.
        yield return new WaitForSeconds(enemyActionDelay);
        if (!PlayerManager.instance || PlayerManager.instance.currentHP <= 0) yield break;
        PlayerManager.instance.BeginEnemyTurn();
        var root = BossRootkitZero.Active;
        if (root)
        {
            yield return root.BeforeEnemies();
            if (root.Finished) yield break;
        }
        Virus[] enemies = root && root.TransitionTurn ? System.Array.Empty<Virus>() : FindObjectsOfType<Virus>();

        // 왼쪽부터 행동: spawnNum 기준 정렬
        System.Array.Sort(enemies, (a, b) => a.spawnNum.CompareTo(b.spawnNum));

        // 1) 이번 턴 행동 수행 (아이콘은 이 동안 바뀌지 않음)
        for (int i = 0; i < enemies.Length; i++)
        {
            Virus e = enemies[i];
            if (e == null) continue;
            if (!e.isActiveAndEnabled) continue;
            if (e.virusData != null && e.virusData.HpCnt <= 0) continue;

            if (root && e.virusData.CurHpCnt <= 0) continue;
            PlayerManager.instance.BeginEnemyAction(e);
            yield return e.CoDoOneAction();
            PlayerManager.instance.EndEnemyAction();
            if (VirusSpawn.instance && VirusSpawn.instance.VictoryPending) yield break;
            if ((root && root.Finished) || PlayerManager.instance.currentHP <= 0) yield break;
        }

        // 검역은 모든 행동이 끝난 뒤 피해를 준다.
        bool ticked = false;
        foreach (Virus e in enemies)
        {
            if (!e || !e.isActiveAndEnabled) continue;
            if (e.Quarantine <= 0 || e.virusData.CurHpCnt <= 0) continue;
            e.TickQuarantine();
            ticked = true;
            if (VirusSpawn.instance && VirusSpawn.instance.VictoryPending) yield break;
            if ((root && root.Finished) || PlayerManager.instance.currentHP <= 0) yield break;
        }
        if (ticked) yield return new WaitForSeconds(.4f);

        // 2) 모든 몬스터 행동 종료 후, 다음 행동 아이콘을 "한 번에" 갱신
        for (int i = 0; i < enemies.Length; i++)
        {
            Virus e = enemies[i];
            if (e == null) continue;
            if (!e.isActiveAndEnabled) continue;
            if (e.virusData != null && e.virusData.HpCnt <= 0) continue;

            // Virus에 public으로 만들어둔 함수
            if (e != root) e.RollNextActionAndUpdateIcon();
        }

        // 3) 플레이어 턴 복귀
        if (root)
        {
            yield return root.AfterWaveActions();
            if (root.Finished) yield break;
            root.AfterEnemies();
        }
        PlayerManager.instance.EndEnemyTurn();
        GameManager.PlayerTurn = true;

        _running = false;
        
        PlayerManager.instance.OnTurnEndProcess(); // 디버프 틱/쿨타임 갱신
        PlayerManager.instance.PreparePlayerTurn(); // 코스트 리필 포함
        PlayerManager.instance.ResetTurnDeltaStats();
        PlayerManager.instance.UpdateUI();

        // 플레이어 턴 시작 이벤트 발행 (보스 패시브 등 구독자에게 알림)
        if (root) root.HandReady();
        OnPlayerTurnStarted?.Invoke();

        Debug.Log("적 턴 종료");
    }
    public void InitEnemyIntents()
    {
        StartCoroutine(CoInitEnemyIntents());
    }

    private IEnumerator CoInitEnemyIntents()
    {
        yield return null; // 1프레임 대기 (UI/스폰 안정화)

        Virus[] enemies = FindObjectsOfType<Virus>();
        System.Array.Sort(enemies, (a, b) => a.spawnNum.CompareTo(b.spawnNum));

        foreach (var e in enemies)
        {
            if (e == null) continue;
            if (!e.isActiveAndEnabled) continue;
            if (e.virusData != null && e.virusData.HpCnt <= 0) continue;

            e.RollNextActionAndUpdateIcon();
        }
    }

}
