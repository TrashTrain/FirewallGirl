using TMPro;
using UnityEngine;
using UnityEngine.UI;

// 일반 전투의 위치와 챕터 누적 효과를 표시한다. 보스전은 누적 효과만 이어받는다.
public sealed class ChapterBattleUI : MonoBehaviour
{
    VirusSpawn spawn;
    TextMeshProUGUI title, detail;
    int chapter;

    public static void Attach(VirusSpawn source)
    {
        if (!source) return;
        int id = ChapterManager.instance.CurrentChapterId;
        if (!source.IsNormalStage && (!source.isBossStage || (id != 3 && id != 4))) return;
        if (id == 3)
        {
            LeakDataManager.Instance.EnsureEffectsRegistered();
            LeakDataManager.Instance.HandlePlayerTurnStarted();
        }
        if (id == 4) GraphicOverloadManager.Instance.EnsureEffectsRegistered();
        var hud = source.gameObject.AddComponent<ChapterBattleUI>();
        hud.spawn = source;
        hud.chapter = id;
    }

    void Start()
    {
        var canvas = spawn.enemyUIController[0].GetComponentInParent<Canvas>(true).rootCanvas;
        var bar = new GameObject("Chapter status", typeof(RectTransform), typeof(Image));
        var area = (RectTransform)bar.transform;
        area.SetParent(canvas.transform, false);
        area.pivot = area.anchorMin = area.anchorMax = new Vector2(.5f, 1);
        area.anchoredPosition = new Vector2(0, -58);
        area.sizeDelta = new Vector2(750, 88);
        var image = bar.GetComponent<Image>();
        image.sprite = Hud.Sprite("Panel");
        image.type = Image.Type.Sliced;
        image.raycastTarget = false;
        title = Label(area, -22, 27);
        title.color = new Color32(141, 224, 255, 255);
        detail = Label(area, -63, 21);
        LeakDataManager.OnStateChanged += Refresh;
        GraphicOverloadManager.OnStateChanged += Refresh;
        PlayerManager.OnHandRefreshed += Refresh;
        VirusSpawn.OnAllEnemiesDefeated += Finish;
        Refresh();
    }

    static TextMeshProUGUI Label(Transform parent, int y, int size)
    {
        var text = new GameObject("Label", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(.5f, 1);
        text.rectTransform.anchoredPosition = new Vector2(0, y);
        text.rectTransform.sizeDelta = new Vector2(732, 38);
        text.alignment = TextAlignmentOptions.Center;
        text.font = StoryPlayer.Style.font;
        text.fontSize = text.fontSizeMax = size;
        text.fontSizeMin = 15;
        text.enableAutoSizing = true;
        text.raycastTarget = false;
        return text;
    }

    void Refresh()
    {
        if (!title || !spawn || spawn.VictoryPending) return;
        string stage = spawn.IsNormalStage ? StageName() : "";
        if (chapter == 3)
        {
            var ram = LeakDataManager.Instance;
            int sealedCount = 0;
            foreach (var card in PlayerManager.instance.Hand) if (card && card.IsSealed) sealedCount++;
            title.text = Loc.F($"{stage}   누수 {ram.LeakStacks}/5    데이터 수집 {ram.CollectStacks}") +
                (sealedCount > 0 ? Loc.F($"    봉인 {sealedCount}장") : "");
            detail.text = Loc.T("백신으로 수집   ") + Milestones(LeakDataManager.MilestoneThresholds, ram.HighestCollection,
                Loc.T("공격 +2"), Loc.T("방어 +2"), Loc.T("코스트 +1"), Loc.T("드로우 +1"));
        }
        else if (chapter == 4)
        {
            var gpu = GraphicOverloadManager.Instance;
            title.text = Loc.F($"{stage}   그래픽 과부하 {gpu.OverloadStacks}    프레임 드랍 {gpu.FrameDropStacks}");
            detail.text = Loc.T("긍정 조합으로 과부하 -2   ") + Milestones(GraphicOverloadManager.MilestoneThresholds,
                gpu.FrameDropStacks, Loc.T("정지"), Loc.T("정지 강화"), Loc.T("노이즈"), Loc.T("최대"));
        }
        else
        {
            title.text = stage + (chapter == 1 ? "     HDD" : "     SSD");
            detail.text = chapter == 1 ? Loc.T("공격과 카드는 앞쪽 적부터 노립니다. 적을 눌러 고르세요.") :
                Loc.T("적의 행동 아이콘을 확인하세요. 랜섬웨어의 요구에는 코스트 3 이상을 사용하세요.");
        }
    }

    string StageName()
    {
        var map = StageSaveManager.Map;
        int room = StageSaveManager.CurrentStageIdx, attack = map.AttackBonus(room);
        return $"STAGE  {chapter}-{map.wins + 1}" + (map.rooms[room].kind == RoomKind.Elite ? Loc.T("  정예") : "") + (attack > 0 ? Loc.F($"  적 공격력 +{attack}") : "");
    }

    static string Milestones(int[] thresholds, int value, params string[] names)
    {
        string result = "";
        for (int i = 0; i < thresholds.Length; i++)
        {
            string color = value >= thresholds[i] ? "#FFCD72" : "#BDC9DC";
            result += $"  <color={color}>{thresholds[i]} {names[i]}</color>";
        }
        return result;
    }

    void Finish()
    {
        if (chapter == 3) LeakDataManager.Instance.FinishEncounter();
        if (title) title.transform.parent.gameObject.SetActive(false);
    }

    void OnDestroy()
    {
        LeakDataManager.OnStateChanged -= Refresh;
        GraphicOverloadManager.OnStateChanged -= Refresh;
        PlayerManager.OnHandRefreshed -= Refresh;
        VirusSpawn.OnAllEnemiesDefeated -= Finish;
    }
}
