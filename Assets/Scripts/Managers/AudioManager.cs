using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Plays every sound in the game. Ask for one by its ID.
/// </summary>
public class AudioManager : MonoBehaviour
{
    // One sound playing. Used again for another once it's done
    private class Voice
    {
        public AudioSource source;
        public SoundID id;
        public bool isFading;
        public bool isRecord;
    }

    [Header("References")]
    [SerializeField] private SoundRegistry sounds;
    [SerializeField] private AudioConfig config;

    public static AudioManager Instance { get; private set; }

    private readonly List<Voice> voices = new();
    private readonly Dictionary<CollisionSoundData, float> lastCollisions = new(); // When
    private readonly Dictionary<SoundID, int> lastTakes = new(); // So the same take never plays twice in a row

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void Play(SoundID id) { StartVoice(id, 0f, 1f, 1f); }

    // Comes from its side of the screen. Null when nothing plays
    public AudioSource PlayAt(SoundID id, Vector2 place, float loudness) { return StartVoice(id, GetSide(place), loudness, 1f); }

    // Higher for something small, lower for something big, on top of the sound's own random pitch
    public AudioSource PlayPitched(SoundID id, Vector2 place, float loudness, float pitch) { return StartVoice(id, GetSide(place), loudness, pitch); }

    /// <summary>
    /// For anything that hits something. Without a sound of its own it stays silent.
    /// </summary>
    public void PlayCollision(CollisionSoundData data, MaterialID surface, Vector2 place, float speed)
    {
        if (data == null || speed < data.speeds.Min) return;

        lastCollisions.TryGetValue(data, out float last);
        if (Time.unscaledTime - last < data.shortestPause) return;

        SoundID id = System.Array.IndexOf(config.softSurfaces, surface) >= 0 ? data.soft : data.hard;
        if (CountPlaying(data.hard) + CountPlaying(data.soft) >= data.mostAtOnce) return;

        lastCollisions[data] = Time.unscaledTime;
        const float quietest = 0.25f;
        StartVoice(id, GetSide(place), Mathf.Lerp(quietest, 1f, Mathf.InverseLerp(data.speeds.Min, data.speeds.Max, speed)), 1f);
    }

    private float GetSide(Vector2 place)
    {
        CameraController view = CameraManager.Instance.GetCameraController();
        return Mathf.Clamp(view.GetSide(place.x), -1f, 1f) * config.sideAmount;
    }

    private int CountPlaying(SoundID id)
    {
        int count = 0;
        foreach (Voice voice in voices)
        {
            if (voice.id == id && voice.source.isPlaying) count++;
        }

        return count;
    }

    public bool IsPlaying(SoundID id)
    {
        foreach (Voice voice in voices)
        {
            if (voice.id == id && voice.source.isPlaying && !voice.isFading) return true;
        }

        return false;
    }

    // Which beat it's at, with how far into it after the dot. Follows the sound itself, so it's never out of time
    public bool TryGetBeat(SoundID id, out float beat)
    {
        beat = 0f;
        foreach (Voice voice in voices)
        {
            if (voice.id != id || !voice.source.isPlaying || voice.isFading) continue;

            beat = voice.source.time * sounds.Get(id).beatsPerMinute / 60f;
            return sounds.Get(id).beatsPerMinute > 0f;
        }

        return false;
    }

    #region LOOPS
    /// <summary>
    /// For a sound that goes on and changes. Keep what it returns to change or stop it. Null when there's no sound.
    /// </summary>
    public AudioSource StartLoop(SoundID id, Vector2 place)
    {
        return StartVoice(id, GetSide(place), 0f, 1f);
    }

    // The same everywhere, and it doesn't start all at once. Null when there's no sound
    public AudioSource FadeInLoop(SoundID id, float fadeTime)
    {
        AudioSource loop = StartVoice(id, 0f, 1f, 1f);
        if (loop != null) StartCoroutine(FadeIn(voices.Find(other => other.source == loop), fadeTime));
        return loop;
    }

    // Silent until SetLoudness. Null when there's no sound
    public AudioSource StartSilentLoop(SoundID id) { return StartVoice(id, 0f, 0f, 1f); }

    public void SetLoudness(AudioSource loop, float loudness)
    {
        Voice voice = voices.Find(other => other.source == loop);
        SoundData data = sounds.Get(voice.id);
        loop.volume = data.volume * loudness * config.GetVolume(data.category);
    }

    public void SetLoop(AudioSource loop, Vector2 place, float loudness, float pitch)
    {
        Voice voice = voices.Find(other => other.source == loop);
        SoundData data = sounds.Get(voice.id);
        loop.volume = data.volume * loudness * config.GetVolume(data.category);
        loop.panStereo = GetSide(place);
        loop.pitch = pitch;
    }

    // Only this copy of the sound
    public void StopOne(AudioSource source, float fadeTime)
    {
        Voice voice = voices.Find(other => other.source == source);
        if (voice.source.isPlaying && !voice.isFading) StartCoroutine(FadeOut(voice, fadeTime));
    }
    #endregion

    // Null when nothing plays
    private AudioSource StartVoice(SoundID id, float side, float loudness, float pitch)
    {
        if (id == SoundID.None) return null;

        SoundData data = sounds.Get(id);
        if (data == null || data.mostAtOnce > 0 && CountPlaying(id) >= data.mostAtOnce) return null;

        AudioClip clip = PickTake(id, data);
        if (clip == null) return null;

        Voice voice = GetFreeVoice();
        voice.id = id;
        voice.source.clip = clip;
        voice.source.outputAudioMixerGroup = config.GetGroup(data.category);
        voice.source.volume = data.volume * loudness * config.GetVolume(data.category);
        voice.source.pitch = data.pitch.GetRandom() * pitch;
        voice.source.panStereo = side;
        voice.source.loop = data.isLooping;
        voice.isRecord = data.isRecord;
        if (voice.isRecord) StartCoroutine(SpinUp(voice));
        if (data.fadeInTime > 0f) StartCoroutine(FadeIn(voice, data.fadeInTime));
        voice.source.Play();
        return voice.source;
    }

    private AudioClip PickTake(SoundID id, SoundData data)
    {
        if (data.clips.Length == 0) return null;

        int take = Random.Range(0, data.clips.Length);
        bool isRepeated = lastTakes.TryGetValue(id, out int last) && last == take;
        if (isRepeated) take = (take + 1) % data.clips.Length;

        lastTakes[id] = take;
        return data.clips[take];
    }

    // Stops every copy of the sound that is playing
    public void Stop(SoundID id, float fadeTime)
    {
        foreach (Voice voice in voices)
        {
            bool isWanted = voice.id == id && voice.source.isPlaying && !voice.isFading;
            if (isWanted) StartCoroutine(FadeOut(voice, fadeTime));
        }
    }

    private Voice GetFreeVoice()
    {
        foreach (Voice voice in voices)
        {
            if (!voice.source.isPlaying && !voice.isFading) return voice;
        }

        AudioSource source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;

        Voice added = new() { source = source };
        voices.Add(added);
        return added;
    }

    // Quick at first, then it settles
    private IEnumerator SpinUp(Voice voice)
    {
        float fullPitch = voice.source.pitch;
        float time = 0f;
        while (time < config.recordStartTime && !voice.isFading)
        {
            float left = 1f - time / config.recordStartTime;
            voice.source.pitch = fullPitch * (1f - left * left);
            yield return null;
            time += GetStep();
        }

        if (!voice.isFading) voice.source.pitch = fullPitch;
    }

    // Loading a scene takes one very long frame, which would skip all of it
    private static float GetStep() { return Mathf.Min(Time.unscaledDeltaTime, 0.05f); }

    private IEnumerator FadeIn(Voice voice, float fadeTime)
    {
        float fullVolume = voice.source.volume;
        voice.source.volume = 0f;

        float time = 0f;
        while (time < fadeTime)
        {
            yield return null;
            if (voice.isFading) yield break;

            time += GetStep();
            voice.source.volume = fullVolume * Mathf.Clamp01(time / fadeTime);
        }
    }

    // A record only slows down, and goes quiet at the very end
    private IEnumerator FadeOut(Voice voice, float fadeTime)
    {
        const float quietFrom = 0.6f; // Part of the time

        voice.isFading = true;
        float startVolume = voice.source.volume;
        float startPitch = voice.source.pitch;

        float time = 0f;
        while (time < fadeTime)
        {
            time += GetStep();
            float share = Mathf.Clamp01(time / fadeTime);
            if (voice.isRecord) voice.source.pitch = startPitch * (1f - share);
            voice.source.volume = startVolume * (1f - (voice.isRecord ? Mathf.InverseLerp(quietFrom, 1f, share) : share));
            yield return null;
        }

        voice.source.Stop();
        voice.isFading = false;
    }
}
