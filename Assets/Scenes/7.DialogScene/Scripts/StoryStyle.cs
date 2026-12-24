using TMPro;
using UnityEngine;

/// <summary>Resources/Story/StoryStyle. 대화창에 쓰는 글꼴과 그림을 한곳에서 바꾼다.</summary>
public sealed class StoryStyle : ScriptableObject
{
    public TMP_FontAsset font;
    public Sprite dialogBox, nameBox;
}
