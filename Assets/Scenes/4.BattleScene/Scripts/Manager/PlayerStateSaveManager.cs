using System;
using System.IO;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 플레이어 상태(스탯·증강체·덱)를 JSON 파일로 저장/불러오기하는 순수 C# 싱글톤.
/// MonoBehaviour가 아니므로 씬에 배치할 필요 없이 첫 접근 시 자동 생성된다.
/// </summary>
public class PlayerStateSaveManager
{
    private static PlayerStateSaveManager _instance;
    public static PlayerStateSaveManager instance => _instance ??= new PlayerStateSaveManager();

    private const string SaveFileName = "player_save.json";

    private static string SavePath => Application.persistentDataPath + "/" + SaveFileName;

    public PlayerSaveData StageEntrySnapshot { get; private set; }
    public bool IsLoadingFromSave { get; set; }
    public PlayerSaveData PendingRestoreData { get; private set; }
    public void SetPendingRestore(PlayerSaveData data) => PendingRestoreData = data;
    public void ClearPendingRestore()                  => PendingRestoreData = null;

    // ─── 파일 입출력 ───────────────────────────────────────────────────────────

    public void Save(PlayerSaveData data)
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);
            File.WriteAllText(SavePath, json);
            Debug.Log("[PlayerStateSaveManager] 저장 완료: " + SavePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[PlayerStateSaveManager] 저장 실패: " + e.Message);
        }
    }

    public PlayerSaveData Load()
    {
        try
        {
            if (!File.Exists(SavePath)) return null;
            string json = File.ReadAllText(SavePath);
            return JsonUtility.FromJson<PlayerSaveData>(json);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[PlayerStateSaveManager] 불러오기 실패: " + e.Message);
            return null;
        }
    }

    public bool Exists() => File.Exists(SavePath);

    public void Delete()
    {
        try
        {
            if (File.Exists(SavePath)) File.Delete(SavePath);
        }
        catch (Exception e)
        {
            Debug.LogWarning("[PlayerStateSaveManager] 삭제 실패: " + e.Message);
        }
    }

    // ─── 스냅샷 / 저장 데이터 생성 ────────────────────────────────────────────

    /// <summary>현재 PlayerManager 상태를 스테이지 진입 시점 스냅샷으로 기록한다.</summary>
    public void TakeSnapshot()
    {
        StageEntrySnapshot = BuildSaveData(StageSaveManager.CurrentStageIdx);
        Debug.Log("[PlayerStateSaveManager] 스냅샷 저장 (스테이지 " + StageSaveManager.CurrentStageIdx + ")");
    }

    /// <summary>현재 상태를 기반으로 PlayerSaveData를 생성한다.</summary>
    public PlayerSaveData BuildSaveData(int resumeStageIndex)
    {
        PlayerManager pm = PlayerManager.instance;
        if (pm == null) return null;

        var data = new PlayerSaveData
        {
            currentHP = pm.currentHP,
            fullHP = pm.MaxHP,
            baseStats = pm.GetBaseStats(),
            loopCount = pm.loopCount,
            record = RunRecord.Current.Copy(),
            resumeStageIndex = resumeStageIndex,
            currentChapterId = ChapterManager.instance.CurrentChapterId
        };

        // 저장한 뒤 지도가 바뀌어도 스냅샷은 그대로 남도록 복사한다. CPU는 지도가 없다.
        if (ChapterManager.instance.GetCurrentChapter()?.normalStageCount > 0)
            data.map = JsonUtility.FromJson<StageMap>(JsonUtility.ToJson(StageSaveManager.Map));

        // 증강체 ID 수집 (파일명 기반, " (Clone)" 제거)
        foreach (var aug in pm.activeAugments)
        {
            string id = aug.name.Replace("(Clone)", "").Trim();
            data.augmentIds.Add(id);
        }

        // 카드 덱 수집 (PlayerManager.masterDeck의 현재 스탯)
        if (data.currentChapterId == 3 && LeakDataManager.Current)
        {
            data.collectedData = LeakDataManager.Current.CollectStacks;
            data.highestCollection = LeakDataManager.Current.HighestCollection;
        }
        if (data.currentChapterId == 4 && GraphicOverloadManager.Current)
            data.frameDropStacks = GraphicOverloadManager.Current.FrameDropStacks;

        // 증강체가 변경한 덱은 전투 진입 때 만든 복사본보다 최신이다.
        var deck = CardDatabaseManager.instance ? CardDatabaseManager.instance.GetCurrentDeck() : pm.masterDeck;
        foreach (var card in deck) data.deck.Add(ToSave(card));
        if (CardDatabaseManager.instance)
            foreach (var card in CardDatabaseManager.instance.bench) data.bench.Add(ToSave(card));

        return data;
    }

    private static CardSaveData ToSave(CardObject card) => new CardSaveData
    {
        cardIndex = card.cardIndex,
        positiveStatValue = card.positiveStatValue,
        negativeStatValue = card.negativeStatValue,
        cost = card.cost,
        coolTime = card.coolTime
    };
}
