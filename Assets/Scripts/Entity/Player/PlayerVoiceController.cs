using UnityEngine;

/// <summary>
/// What comes out of his mouth. Every machine picks it from the hits it sees, so nothing extra is sent.
/// </summary>
public class PlayerVoiceController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerVoiceConfig config;

    private const float LeastHead = 0.5f; // Part of his head that needs flesh on it. A bare skull doesn't scream

    private enum Hurt { None, Light, Heavy }

    private Hurt hurt; // Since the last frame
    private bool hasState; // Knows how he was before
    private bool wasDead;
    private int flinchCount;
    private float lastTime; // When he last made a sound
    private AudioSource speaking;
    private float speakingUntil; // After that, something else may be using it

    public void Initialize()
    {
        hurt = Hurt.None;
        hasState = false;
        lastTime = float.NegativeInfinity;
        speaking = null;
    }

    public void TakeWound(WoundData wound)
    {
        if (wound.depth == 0) return; // Only his hat

        AddHurt(wound.size >= config.heavyWound);
    }

    public void TakeBurn() { AddHurt(true); }

    private void AddHurt(bool isHeavy)
    {
        if (hurt != Hurt.Heavy) hurt = isHeavy ? Hurt.Heavy : Hurt.Light;
    }

    public void UpdateVoice(PlayerMoveState move, PrisonerLook look, PixelBody body)
    {
        bool isDead = move.playerState == PlayerState.Dead;
        if (hasState && move.flinch.count != flinchCount) AddHurt(Mathf.Abs(move.push) >= config.heavyPush);

        bool isDying = hasState && isDead && !wasDead;
        bool isSpeaking = speaking != null && Time.unscaledTime < speakingUntil;
        bool hasMouth = (isDying || isSpeaking || hurt != Hurt.None) && body.GetFleshLeft(BodySegment.Head) >= LeastHead;
        if (!hasMouth) Stop();
        else if (isDying) Say(GetVoice(look).death, config.deathChance, 0f);
        else if (!isDead && hurt == Hurt.Heavy) Say(GetVoice(look).hurtHeavy, config.hurtHeavyChance, config.hurtHeavyPause);
        else if (!isDead && hurt == Hurt.Light) Say(GetVoice(look).hurtLight, config.hurtLightChance, config.hurtLightPause);

        hurt = Hurt.None;
        flinchCount = move.flinch.count;
        wasDead = isDead;
        hasState = true;
    }

    private void Say(SoundID sound, float chance, float pause)
    {
        if (Time.time - lastTime < pause || Random.value >= chance) return;

        Stop();
        lastTime = Time.time;
        speaking = AudioManager.Instance.PlayAt(sound, transform.position, 1f);
        if (speaking != null) speakingUntil = Time.unscaledTime + speaking.clip.length / speaking.pitch;
    }

    private void Stop()
    {
        if (speaking != null && Time.unscaledTime < speakingUntil) AudioManager.Instance.StopOne(speaking, config.cutOffTime);
        speaking = null;
    }

    private VoiceData GetVoice(PrisonerLook look)
    {
        int sum = 0;
        foreach (byte part in look.parts) sum += part;
        return config.voices[sum % config.voices.Length];
    }
}
