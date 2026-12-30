using System;
using System.Collections.Generic;

[Serializable]
public class PlayerSaveData
{
    public int currentHP;
    public int fullHP;
    public int[] baseStats;
    public List<string> augmentIds = new List<string>();
    public List<string> augmentTexts = new List<string>(); // 뽑을 때 정해지는 설명까지 남긴다. augmentIds와 같은 순서.
    public List<CardSaveData> deck = new List<CardSaveData>();
    // 가지고 있지만 이번 챕터의 덱에 넣지 않은 카드.
    public List<CardSaveData> bench = new List<CardSaveData>();
    public StageMap map;
    // 지도가 없던 때의 저장을 읽을 때만 쓴다.
    public List<int> clearedStageIds = new List<int>();
    public int currentChapterId = 1;
    public int collectedData;
    public int highestCollection;
    public int frameDropStacks;
    public int loopCount;
    public int ultimateCharge;
    public RunRecord record;
    // 보스를 쓰러뜨린 직후의 저장. 이어하면 지도 대신 다음 챕터의 덱 구성으로 간다.
    public bool pickDeck;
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
