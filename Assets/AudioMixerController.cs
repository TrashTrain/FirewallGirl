using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class AudioMixerController : MonoBehaviour
{
    [SerializeField] private Slider m_MusicMasterSlider;
    [SerializeField] private Slider m_MusicBGMSlider;
    [SerializeField] private Slider m_MusicSFXSlider;

    private void Awake()
    {
        m_MusicMasterSlider.SetValueWithoutNotify(GameAudio.Volume("Master"));
        m_MusicBGMSlider.SetValueWithoutNotify(GameAudio.Volume("BGM"));
        m_MusicSFXSlider.SetValueWithoutNotify(GameAudio.Volume("SFX"));
        m_MusicMasterSlider.onValueChanged.AddListener(SetMasterVolume);
        m_MusicBGMSlider.onValueChanged.AddListener(SetMusicVolume);
        m_MusicSFXSlider.onValueChanged.AddListener(SetSFXVolume);
    }

    public void SetMasterVolume(float volume)
    {
        GameAudio.SetVolume("Master", volume);
    }

    public void SetMusicVolume(float volume)
    {
        GameAudio.SetVolume("BGM", volume);
    }

    public void SetSFXVolume(float volume)
    {
        GameAudio.SetVolume("SFX", volume);
    }
}