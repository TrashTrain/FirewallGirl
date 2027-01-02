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

    // ─── 저장 데이터 생성 ─────────────────────────────────────────────────────

    /// <summary>
    /// 전투에서 이겨 보상까지 받았을 때와 챕터의 덱을 정했을 때 저장한다.
    /// 전투 도중에는 저장하지 않으므로, 이어하면 마지막으로 이긴 전투 다음으로 돌아온다.
    /// </summary>
    public void SaveProgress(bool pickDeck = false)
    {
        PlayerSaveData data = BuildSaveData();
        data.pickDeck = pickDeck;
        Save(data);
        // 이어하기로 덱을 짠 뒤에는 새로 정한 덱을 첫 전투에서 되살린다.
        if (PendingRestoreData != null) PendingRestoreData = data;
    }

    /// <summary>저장한 챕터, 지도, 기록을 되돌린다. 아이는 첫 전투에서 만들어지므로 그때까지 기다린다. 저장이 없으면 null.</summary>
    public PlayerSaveData Resume()
    {
        PlayerSaveData save = Load();
        if (save == null) return null;
        ChapterManager.instance.Initialize();
        ChapterManager.instance.SetChapter(save.currentChapterId > 0 ? save.currentChapterId : 1);
        StageSaveManager.ResetStage();
        if (save.map != null && save.map.chapter == ChapterManager.instance.CurrentChapterId) StageSaveManager.Map = save.map;
        else if (ChapterManager.instance.GetCurrentChapter().normalStageCount > 0)
        {
            // 지도가 없던 때의 저장은 새 지도에 이긴 횟수만 옮긴다.
            StageSaveManager.Map.wins = save.clearedStageIds.Count;
            StageSaveManager.Write();
        }
        RunRecord.Restore(save.record);
        SetPendingRestore(save);
        return save;
    }

    private PlayerSaveData BuildSaveData()
    {
        PlayerManager pm = PlayerManager.instance;
        PlayerSaveData waiting = PendingRestoreData;
        var data = new PlayerSaveData
        {
            record = RunRecord.Current.Copy(),
            currentChapterId = ChapterManager.instance.CurrentChapterId
        };

        // 새 게임의 첫 챕터에서는 아이가 첫 전투 때 만들어진다. 비워 두면 이어할 때 기본 능력치로 시작한다.
        if (waiting != null)
        {
            data.currentHP = waiting.currentHP;
            data.fullHP = waiting.fullHP;
            data.baseStats = waiting.baseStats;
            data.loopCount = waiting.loopCount;
            data.ultimateCharge = waiting.ultimateCharge;
            data.augmentIds = waiting.augmentIds;
            data.augmentTexts = waiting.augmentTexts;
        }
        else if (pm)
        {
            data.currentHP = pm.currentHP;
            data.fullHP = pm.MaxHP;
            data.baseStats = pm.GetBaseStats();
            data.loopCount = pm.loopCount;
            data.ultimateCharge = pm.UltimateCharge;
            // 증강체 ID 수집 (파일명 기반, " (Clone)" 제거)
            foreach (var aug in pm.activeAugments)
            {
                data.augmentIds.Add(aug.name.Replace("(Clone)", "").Trim());
                data.augmentTexts.Add(aug.description);
            }
        }

        // 저장한 뒤 지도가 바뀌어도 저장은 그대로 남도록 복사한다. CPU는 지도가 없다.
        if (ChapterManager.instance.GetCurrentChapter()?.normalStageCount > 0)
            data.map = JsonUtility.FromJson<StageMap>(JsonUtility.ToJson(StageSaveManager.Map));

        if (data.currentChapterId == 3 && LeakDataManager.Current)
        {
            data.collectedData = LeakDataManager.Current.CollectStacks;
            data.highestCollection = LeakDataManager.Current.HighestCollection;
        }
        if (data.currentChapterId == 4 && GraphicOverloadManager.Current)
            data.frameDropStacks = GraphicOverloadManager.Current.FrameDropStacks;

        foreach (var card in CardDatabaseManager.instance.GetCurrentDeck()) data.deck.Add(ToSave(card));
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
