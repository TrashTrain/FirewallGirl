using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class VirusSpawn : MonoBehaviour
{
    /// <summary>virusCnt가 0이 되어 보상 흐름이 시작될 때 발행. TutorialManager가 구독.</summary>
    public static event Action OnAllEnemiesDefeated;

    /// <summary>튜토리얼에서 자동 스폰 없이 TutorialManager가 직접 스폰을 제어할 때 true로 설정.</summary>
    [Header("Tutorial Settings")]
    [SerializeField] private bool useChapterEncounters;
    public bool IsNormalStage => useChapterEncounters && !isBossStage;
    public bool VictoryPending { get; private set; }
    public bool autoSpawnOnStart = true;

    /// <summary>true이면 보상(증강체 선택) 패널을 표시하지 않음. 튜토리얼 중간 단계에서 사용.</summary>
    [HideInInspector] public bool suppressReward = false;
    public List<Transform> spawns = new();
    public List<EnemyUIController> enemyUIController = new();

    public GameObject[] prefabVirus;

    // [추가] 보스 스테이지 관련 변수
    [Header("Boss Stage Settings")]
    public bool isBossStage = false; // 현재 씬/스테이지가 보스전인지 체크
    public GameObject bossPrefab;    // 생성할 보스 몬스터 프리팹

    public static VirusSpawn instance;

    public int virusCnt = 0;

    void Start()
    {
        if (instance == null)
        {
            instance = this;
        }
        else
        {
            Destroy(gameObject);
        }

        if (autoSpawnOnStart)
        {
            OnButtonSpawnVirus();
            GetVirusCount();
        }
    }

    // [수정] 특정 프리팹을 지정해서 소환할 수 있도록 매개변수(specificPrefab) 추가
    public void SpawnVirus(int virusIdx, GameObject specificPrefab = null)
    {
        GameObject targetPrefab = specificPrefab;

        // 특정 프리팹이 지정되지 않았다면 기존처럼 랜덤 일반 몬스터 선택
        if (targetPrefab == null)
        {
            int rand = UnityEngine.Random.Range(0, prefabVirus.Length);
            targetPrefab = prefabVirus[rand];
        }

        GameObject virusInstance = Instantiate(targetPrefab, spawns[virusIdx]);
        SortByHeight(spawns.Select(slot => slot.GetComponentInChildren<Virus>())
                           .Where(enemy => enemy).Select(enemy => enemy.GetComponent<SpriteRenderer>()));

        if (virusInstance.TryGetComponent(out Virus virus))
        {
            enemyUIController[virusIdx].panel.SetActive(true);
            virus.enemyUIController = enemyUIController[virusIdx];
            SortStatus();
            virus.InitData();
            if (IsNormalStage) Strengthen(virus.virusData);
            if (virus.enemyUIController.TryGetComponent(out BattleStatusFollow status))
                status.Bind(virus.GetComponent<SpriteRenderer>());
            Debug.Log("virusHP : " + virus.virusData.HpCnt);
            virus.enemyUIController.healthBar.UpdateHPBar(virus.virusData.HpCnt, virus.virusData.HpCnt);
            virus.enemyUIController.atk.text = virus.virusData.AtkDmg.ToString();
            virus.enemyUIController.def.text = virus.virusData.DefCnt.ToString();
            //virus.enemyUIController.hp.text = virus.virusData.ToString();

            virus.enemyUIController.state.UpdateStateImage(virus.NextAction);
            Debug.Log("생성호출: " + targetPrefab.name);
        }
        else
        {
            enemyUIController[virusIdx].panel.SetActive(false);
        }
    }

    /// <summary>
    /// 겹친 적은 화면에서 더 아래에 선 쪽을 앞에 그린다. HUD(0)보다 뒤, 배경(-10)보다 앞에 둔다.
    /// 잔상과 바닥 문양이 본체 바로 뒤(-1)에 깔리므로 두 칸씩 띄운다.
    /// </summary>
    public static void SortByHeight(IEnumerable<SpriteRenderer> bodies)
    {
        int order = -1;
        foreach (var body in bodies.Where(b => b).OrderBy(b => b.transform.position.y).ToList())
        {
            body.sortingOrder = order;
            order = Mathf.Max(order - 2, -9);
        }
    }

    // 상태 UI도 더 아래에 선 적의 것을 앞에 그린다. 위쪽 적의 체력 바가 아래쪽 적의 행동 아이콘을 덮지 않는다.
    void SortStatus()
    {
        var order = Enumerable.Range(0, Mathf.Min(spawns.Count, enemyUIController.Count))
                              .Where(i => spawns[i] && enemyUIController[i])
                              .OrderByDescending(i => spawns[i].position.y).Select(i => enemyUIController[i].transform).ToList();
        if (order.Count == 0 || order.Any(ui => ui.parent != order[0].parent)) return;
        var places = order.Select(ui => ui.GetSiblingIndex()).OrderBy(place => place).ToList();
        for (int i = 0; i < order.Count; i++) order[i].SetSiblingIndex(places[i]);
    }

    // 정예, 감염, 열처럼 지도에서 정해진 만큼 적을 강하게 한다.
    static void Strengthen(VirusData data)
    {
        var map = StageSaveManager.Map;
        int room = StageSaveManager.CurrentStageIdx;
        data.AtkDmg += map.AttackBonus(room);
        data.HpCnt = data.CurHpCnt = Mathf.CeilToInt(data.HpCnt * map.HealthScale(room));
    }

    // 필드에 있는 바이러스 클리어
    public void CleanVirus()
    {
        for (int i = 0; i < spawns.Count; i++)
        {
            if (spawns[i].childCount > 0)
            {
                enemyUIController[i].panel.SetActive(false);
                Destroy(spawns[i].GetChild(0).gameObject);
            }
        }
    }

    /// <summary>혼자 나온 일반 몬스터의 크기. 보스가 부른 몬스터도 이보다 커지지 않는다.</summary>
    public const float AloneSize = 2.9f;

    /// <summary>그림의 긴 변이 limit이 되도록 자리의 배율을 정한다.</summary>
    /// <param name="shrinkOnly">참이면 큰 그림만 줄인다.</param>
    public void FitSlot(int slot, GameObject prefab, float limit, bool shrinkOnly = false)
    {
        var art = prefab.GetComponent<Virus>().virusObjectSO.virusImage;
        if (!art) return;
        Vector2 size = Vector2.Scale(art.bounds.size, prefab.transform.localScale);
        size = Vector2.Scale(size, spawns[slot].parent.lossyScale);
        float scale = limit / Mathf.Max(size.x, size.y);
        spawns[slot].localScale = Vector3.one * (shrinkOnly ? Mathf.Min(1f, scale) : scale);
    }

    // 필드에 랜덤 몬스터 스폰
    void SpawnEncounter()
    {
        ChapterManager.instance.Initialize();
        ChapterData chapter = ChapterManager.instance.GetCurrentChapter();
        // 전투 씬만 따로 연 경우처럼 지도에 없는 칸이면 첫 칸으로 본다.
        if (StageSaveManager.CurrentStageIdx >= StageSaveManager.Map.rooms.Count) StageSaveManager.CurrentStageIdx = 0;
        int index = chapter?.normalStageCount > 0 ? StageSaveManager.Map.Encounter(StageSaveManager.CurrentStageIdx) : 0;
        var stages = chapter?.encounters;
        if (stages == null || index < 0 || index >= stages.Length || stages[index]?.enemies == null)
            throw new InvalidOperationException($"Missing encounter {chapter?.chapterId}-{index + 1}");

        var roster = stages[index].enemies;
        if (roster.Length == 0 || roster.Length > spawns.Count || roster.Length > enemyUIController.Count)
            throw new InvalidOperationException($"Invalid encounter size: {roster.Length}");

        foreach (var ui in enemyUIController) ui.panel.SetActive(false);
        for (int n = 0; n < roster.Length; n++)
        {
            var prefab = roster[n];
            if (!prefab || !prefab.GetComponent<Virus>())
                throw new InvalidOperationException($"Missing enemy at slot {n} of stage {index + 1}");
            int slot = roster.Length == 1 ? 1 : n;
            if (roster.Length == 1)
            {
                Vector3 bottom = (spawns[0].localPosition + spawns[2].localPosition) * .5f;
                spawns[slot].localPosition = Vector3.Lerp(bottom, spawns[slot].localPosition, .52f);
            }
            // Fit the whole sprite inside its own slot. Keep the original scene anchors.
            FitSlot(slot, prefab, roster.Length == 1 ? AloneSize : 2.18f);
            SpawnVirus(slot, prefab);
        }
        GameManager.Instance.enemyCount = roster.Length;
    }

    public void OnButtonSpawnVirus()
    {
        if (IsNormalStage)
        {
            SpawnEncounter();
            return;
        }
        int spawnIdx = spawns.Count;

        // =========================================================
        // 💡 [수정] 보스 스테이지일 경우와 일반 스테이지일 경우 분리
        // =========================================================
        if (isBossStage)
        {
            // 보스 스테이지: 3번째 스폰 위치(인덱스 2)에 보스 1마리만 소환
            if (spawns.Count >= 3 && spawns[2].childCount == 0)
            {
                SpawnVirus(2, bossPrefab); // 2번 인덱스(3번째 칸)에 보스 프리팹 소환
            }
            GameManager.Instance.enemyCount = 1; // 적 숫자는 보스 1마리
        }
        else
        {
            // 일반 스테이지: 기존 로직 그대로 모든 빈 칸에 일반 몬스터 랜덤 소환
            for (int i = 0; i < spawnIdx; i++)
            {
                if (spawns[i].childCount == 0)
                {
                    SpawnVirus(i); // 특정 프리팹을 넘기지 않으면 랜덤 소환됨
                }
            }
            GameManager.Instance.enemyCount = spawnIdx;
        }
    }

    // 몬스터 갯수 세기
    public int GetVirusCount()
    {
        foreach (Transform spawn in spawns)
        {
            virusCnt += spawn.childCount;
        }

        Debug.Log("count : " + virusCnt);
        return virusCnt;
    }

    public int SetDiscountVirusCount()
    {
        return --virusCnt;
    }

    /// <summary>virusCnt를 0으로 리셋. 튜토리얼에서 적을 교체할 때 사용.</summary>
    public void ResetVirusCount() => virusCnt = 0;

    /// <summary>보스를 쓰러뜨려 전투가 끝났음을 알린다. 보상을 고르는 동안 남은 적과 카드가 움직이지 않는다.</summary>
    public void EndBattle() => VictoryPending = true;

    public IEnumerator GetReward()
    {
        if (IsNormalStage)
        {
            if (VictoryPending) yield break;
            VictoryPending = true;
            // Resolve end-of-turn card effects before converting chapter stacks.
            while (PlayerManager.instance.ResolvingTurn) yield return null;
            yield return null;
            if (PlayerManager.instance.currentHP <= 0) yield break;
            PlayerManager.instance.BattleWon();
        }
        OnAllEnemiesDefeated?.Invoke();

        if (suppressReward) yield break;

        // 보스를 먼저 잡고 소환체가 마지막에 쓰러진 경우에도 일반 보상 대신 보스 클리어로 처리한다.
        if (!IsNormalStage && TutorialManager.instance == null)
        {
            ChapterManager.instance.HandleBossClear();
            yield break;
        }

        yield return new WaitForSeconds(1f);
        UIManager.Ins.choicePanel.ShowPanel();
    }
}