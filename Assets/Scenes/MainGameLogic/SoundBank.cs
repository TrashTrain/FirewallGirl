using UnityEngine;
using UnityEngine.Audio;

/// <summary>GameAudio가 소리를 보낼 믹서 그룹. Resources/Sounds/SoundBank에 하나만 둔다.</summary>
public sealed class SoundBank : ScriptableObject
{
    public AudioMixerGroup music, effects;
}
