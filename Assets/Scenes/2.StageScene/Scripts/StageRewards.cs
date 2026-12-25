using UnityEngine;

/// <summary>칸을 끝냈을 때의 회복과 저장. 이어하기 직후에는 플레이어가 아직 없으므로 복원을 기다리는 데이터를 고친다.</summary>
public static class StageRewards
{
    public static int Heal(int percent)
    {
        if (percent <= 0) return 0;
        PlayerSaveData pending = PlayerStateSaveManager.instance.PendingRestoreData;
        PlayerManager player = PlayerManager.instance;
        int now, max;
        if (pending != null) (now, max) = (pending.currentHP, pending.fullHP);
        else if (player) (now, max) = (player.currentHP, player.MaxHP);
        else return 0;
        int healed = Mathf.Clamp(Mathf.CeilToInt(max * percent * .01f), 0, Mathf.Max(0, max - now));
        if (pending != null) pending.currentHP += healed;
        else player.currentHP += healed;
        return healed;
    }

    public static void SaveProgress()
    {
        var store = PlayerStateSaveManager.instance;
        PlayerSaveData data = store.PendingRestoreData;
        if (data != null)
        {
            data.map = StageSaveManager.Map;
            data.record = RunRecord.Current.Copy();
        }
        else data = store.BuildSaveData(StageSaveManager.CurrentStageIdx);
        if (data != null) store.Save(data);
    }
}
