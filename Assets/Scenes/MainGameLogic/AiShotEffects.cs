using UnityEngine;

/// <summary>전투 씬에서 공유하는 아이의 사격 이펙트 시트.</summary>
public sealed class AiShotEffects : ScriptableObject
{
    public Sprite[] muzzle;
    public Sprite[] impact;
}
