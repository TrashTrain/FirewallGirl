using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 배경음과 효과음. 게임이 켜질 때 스스로 만들어져 씬을 넘어 남는다.
/// 배경음은 씬, 챕터, 시나리오에 따라 고르고 Resources/Sounds/Music에서 읽는다.
/// 효과음은 GameAudio.Play("이름")으로 부르며 Resources/Sounds/Sfx에서 읽는다.
/// </summary>
public sealed class GameAudio : MonoBehaviour
{
    private const float FadeTime = .8f, SettleTime = .2f, RepeatGap = .05f, DefaultVolume = .8f;
    private static readonly string[] Knobs = { "Master", "BGM", "SFX" };

    private static GameAudio current;
    private static SoundBank bank;
    private static readonly Dictionary<string, AudioClip> clips = new();
    private static readonly Dictionary<string, float> lastPlayed = new();

    private AudioSource front, back, effects;
    private string track = "", wanted = "";
    private float wantedSince, frontLevel, backLevel;
    private readonly List<RaycastResult> hits = new();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Boot()
    {
        clips.Clear();
        lastPlayed.Clear();
        Cue = null;
        bank = Resources.Load<SoundBank>("Sounds/SoundBank");
        var go = new GameObject("GameAudio");
        DontDestroyOnLoad(go);
        current = go.AddComponent<GameAudio>();
    }

    private void Awake()
    {
        front = Source(bank.music, true);
        back = Source(bank.music, true);
        effects = Source(bank.effects, false);
    }

    // 믹서는 첫 프레임이 지나야 값을 받는다.
    private IEnumerator Start()
    {
        yield return null;
        foreach (string knob in Knobs) Apply(knob, Volume(knob));
    }

    private AudioSource Source(UnityEngine.Audio.AudioMixerGroup group, bool loop)
    {
        var source = gameObject.AddComponent<AudioSource>();
        source.outputAudioMixerGroup = group;
        source.loop = loop;
        source.playOnAwake = false;
        return source;
    }

    // ── 음량 ─────────────────────────────────────────────────────

    /// <summary>설정 창의 슬라이더 값(0~1). knob은 믹서에 공개한 이름이다.</summary>
    public static float Volume(string knob) => PlayerPrefs.GetFloat("Volume_" + knob, DefaultVolume);

    public static void SetVolume(string knob, float value)
    {
        PlayerPrefs.SetFloat("Volume_" + knob, value);
        Apply(knob, value);
    }

    private static void Apply(string knob, float value) =>
        bank.music.audioMixer.SetFloat(knob, Mathf.Log10(Mathf.Max(value, .0001f)) * 20);

    // ── 효과음 ───────────────────────────────────────────────────

    /// <summary>효과음을 한 번 낸다. 여러 적이 한꺼번에 부른 같은 소리는 한 번만 난다.</summary>
    public static void Play(string sound, float volume = 1)
    {
        if (!current) return;
        if (lastPlayed.TryGetValue(sound, out float last) && Time.unscaledTime - last < RepeatGap) return;
        lastPlayed[sound] = Time.unscaledTime;
        AudioClip clip = Clip("Sfx/" + sound);
        if (clip) current.effects.PlayOneShot(clip, volume);
    }

    /// <summary>시나리오가 직접 만든 재생기도 효과음 음량을 따르게 한다.</summary>
    public static void Route(AudioSource source)
    {
        if (source && bank) source.outputAudioMixerGroup = bank.effects;
    }

    private static AudioClip Clip(string path)
    {
        if (clips.TryGetValue(path, out AudioClip clip) && clip) return clip;
        clip = Resources.Load<AudioClip>("Sounds/" + path);
        if (!clip) Debug.LogWarning("[GameAudio] 소리 없음: " + path);
        return clips[path] = clip;
    }

    // 버튼마다 연결하지 않고, 눌린 자리의 맨 앞 버튼을 찾아 소리를 낸다.
    private void ClickSound()
    {
        if (!Input.GetMouseButtonDown(0) || !EventSystem.current) return;
        hits.Clear();
        EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = Input.mousePosition }, hits);
        if (hits.Count == 0) return;
        var button = hits[0].gameObject.GetComponentInParent<Button>();
        if (button && button.IsInteractable()) Play("click");
    }

    // ── 배경음 ───────────────────────────────────────────────────

    /// <summary>대화 장면이 지금 줄에서 고른 곡. 대본의 Music 칸에서 온다. null이면 나오던 곡을 잇고, 빈 글자면 소리를 끈다.</summary>
    public static string Cue;

    /// <summary>대본의 Music 칸을 읽는다. 비어 있으면 앞의 곡을 잇고 '-'이면 끈다.</summary>
    public static void Follow(string cell)
    {
        if (cell.Length > 0) Cue = cell == "-" ? "" : cell;
    }

    /// <summary>지금 나와야 하는 곡. null이면 나오던 곡을 잇는다.</summary>
    private static string Track()
    {
        string scene = SceneManager.GetActiveScene().name;
        int chapter = Mathf.Clamp(ChapterManager.instance.CurrentChapterId, 1, 5);
        bool boss = scene.EndsWith("BossScene");
        if (StoryPlayer.Playing) return Cue;
        if (boss) return chapter == 5 ? "final" : "boss";
        return scene switch
        {
            "MainScene" => "title",
            "PrologueScene" => Cue,
            "TutorialScene" => "battle1",
            "DeckBuildingScene" or "StageScene" => "map",
            "IntegratedScene" => "battle" + Mathf.Min(chapter, 4),
            "GameOverScene" => RunRecord.Won ? "ending" : "gameover",
            _ => null
        };
    }

    private void Update()
    {
        ClickSound();
        string next = Track() ?? track;
        if (next != wanted)
        {
            wanted = next;
            wantedSince = Time.unscaledTime;
        }
        // 장면이 끝나고 씬이 바뀌는 사이에 다른 곡이 잠깐 끼지 않게 조금 기다린다.
        if (wanted != track && Time.unscaledTime - wantedSince >= SettleTime) Change(wanted);

        bool quiet = StoryPlayer.Playing || VirusSpawn.instance && VirusSpawn.instance.VictoryPending;
        float step = Time.unscaledDeltaTime / FadeTime;
        frontLevel = Mathf.MoveTowards(frontLevel, quiet ? .55f : 1, step);
        backLevel = Mathf.MoveTowards(backLevel, 0, step);
        front.volume = frontLevel;
        back.volume = backLevel;
        if (backLevel <= 0 && back.isPlaying) back.Stop();
    }

    private void Change(string next)
    {
        track = next;
        (front, back) = (back, front);
        (frontLevel, backLevel) = (0, frontLevel);
        front.clip = next.Length > 0 ? Clip("Music/" + next) : null;
        front.volume = 0;
        if (front.clip) front.Play();
    }
}
