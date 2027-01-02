using UnityEngine;

[CreateAssetMenu(menuName = "Game/Chapter Data")]
public class ChapterData : ScriptableObject
{
    [System.Serializable]
    public class Encounter
    {
        public GameObject[] enemies;
    }

    public int chapterId;
    public int normalStageCount;
    public Encounter[] encounters;
    public string bossSceneName;
    public bool isFinalChapter;
}
