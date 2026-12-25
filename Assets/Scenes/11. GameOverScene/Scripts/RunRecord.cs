using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>한 판의 기록. 새 게임부터 세고 PlayerSaveData에 함께 저장된다.</summary>
[Serializable]
public class RunRecord
{
    public int kills, stages;
    // 전투 보상으로 얻은 카드의 번호. 같은 카드를 또 얻으면 또 들어간다.
    public List<int> gained = new List<int>();
    // 지난 판에서 이어받아 시작한 카드.
    public List<int> carried = new List<int>();

    /// <summary>한 판이 끝날 때 다음 판으로 가져갈 수 있는 카드 수.</summary>
    public const int CarryCount = 2;
    private const string CarryKey = "CarriedCards";

    public static RunRecord Current { get; private set; } = new RunRecord();

    // 결과 화면에 적을 내용.
    public static bool Won;
    public static string Place = "", Foe = "";

    /// <summary>다음 새 게임에서 쓸 카드. 게임 저장과 따로 보관하므로 새 게임을 시작해도 남는다.</summary>
    public static List<int> NextCards
    {
        get => PlayerPrefs.GetString(CarryKey, "").Split(',').Where(id => int.TryParse(id, out _)).Select(int.Parse).ToList();
        set { PlayerPrefs.SetString(CarryKey, string.Join(",", value)); PlayerPrefs.Save(); }
    }

    // 에디터에서 도메인을 다시 읽지 않고 재생해도 지난 재생의 기록이 남지 않게 한다.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void Reset() => Current = new RunRecord { carried = NextCards };

    public static void Restore(RunRecord saved) => Current = saved == null ? new RunRecord() : saved.Copy();

    /// <summary>저장한 뒤에 센 것이 저장에 섞이지 않게 복사한다.</summary>
    public RunRecord Copy() => JsonUtility.FromJson<RunRecord>(JsonUtility.ToJson(this));

    /// <summary>다음 판으로 가져갈 후보. 얻은 카드와 이어받은 카드이며, 처음부터 주는 카드는 넣지 않는다.</summary>
    public List<CardObject> Candidates()
    {
        CardDatabaseManager database = CardDatabaseManager.instance;
        if (!database) return new List<CardObject>();
        // 기록이 없던 때의 저장을 이어 한 판은 가지고 있는 카드에서 찾는다.
        var held = database.masterDeck.Concat(database.bench).Where(card => card && card.rank != AugmentRank.Common).Select(card => card.cardIndex);
        return gained.Concat(carried).Concat(held).Distinct()
            .Select(database.GetCardById).Where(card => card)
            .OrderByDescending(card => card.rank).ThenBy(card => card.cardType).ToList();
    }
}
