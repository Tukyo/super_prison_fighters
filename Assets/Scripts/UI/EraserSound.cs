using UnityEngine;

/// <summary>
/// Felt on the board, for as long as it's wiped. Louder and a bit higher the faster the eraser moves, so you hear every stroke.
/// </summary>
public class EraserSound
{
    private AudioSource loop; // Null when nobody is wiping
    private float speed; // 0 to 1, without the jumps between frames

    public void Start(GateConfig config, Vector2 place)
    {
        loop = AudioManager.Instance.StartLoop(config.wipeSound, place);
        speed = 0f;
        if (loop != null) loop.time = Random.Range(0f, Mathf.Max(0f, loop.clip.length - config.wipeTime * 1.2f)); // Never gets to its end
    }

    // Every frame. Pixels is how far it went since the last one
    public void Follow(GateConfig config, Vector2 place, float pixels)
    {
        const float fastest = 1.5f; // Times its average speed
        const float smoothTime = 0.04f; // Seconds

        if (loop == null || Time.deltaTime <= 0f) return;

        float wanted = Mathf.Clamp01(pixels / Time.deltaTime / (config.wipeSpeed * fastest));
        speed = Mathf.Lerp(speed, wanted, 1f - Mathf.Exp(-Time.deltaTime / smoothTime));
        float loudness = Mathf.Lerp(config.wipeLoudness.Min, config.wipeLoudness.Max, speed);
        AudioManager.Instance.SetLoop(loop, place, loudness, Mathf.Lerp(config.wipePitch.Min, config.wipePitch.Max, speed));
    }

    public void Stop(GateConfig config)
    {
        if (loop != null && AudioManager.Instance != null) AudioManager.Instance.StopOne(loop, config.wipeFadeTime);
        loop = null;
    }
}
