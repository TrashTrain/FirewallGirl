using System;
using System.Collections.Generic;

[Serializable]
public class PlayerSaveData
{
    public int currentHP;
    public int fullHP;
    public int[] baseStats;
    public List<string> augmentIds = new List<string>();
    public List<CardSaveData> deck = new List<CardSaveData>();
    // 가지고 있지만 이번 챕터의 덱에 넣지 않은 카드.
    public List<CardSaveData> bench = new List<CardSaveData>();
    public StageMap map;
    // 지도가 없던 때의 저장을 읽을 때만 쓴다.
    public List<int> clearedStageIds = new List<int>();
    public int resumeStageIndex;
    public int currentChapterId = 1;
    public int collectedData;
    public int highestCollection;
    public int frameDropStacks;
    public int loopCount;
    public RunRecord record;
}

[Serializable]
public class CardSaveData
{
    public int cardIndex;
    public int positiveStatValue;
    public int negativeStatValue;
    public int cost;
    public int coolTime;
}
