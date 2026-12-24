using TMPro;
using UnityEngine;

/// <summary>Resources/Story/StoryStyle. 대화창에 쓰는 글꼴과 그림을 한곳에서 바꾼다.</summary>
public sealed class StoryStyle : ScriptableObject
{
    public TMP_FontAsset font, talkFont; // 장면은 프롤로그, 전투 중 대사는 튜토리얼 글꼴
    public Sprite dialogBox, nameBox;
}
