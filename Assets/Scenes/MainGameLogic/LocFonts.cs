using UnityEngine;

/// <summary>언어마다 모자란 글자를 채우는 글꼴. 순서는 Loc.Codes와 같고, 필요 없는 언어는 비워 둔다.</summary>
public sealed class LocFonts : ScriptableObject
{
    // 갈무리의 정적 글자판에는 한자와 가나가 없다. 일본어는 갈무리 원본에서, 중국어는 퓨전 픽셀에서 채운다.
    public Font[] sources;
}
