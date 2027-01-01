using UnityEngine;

/// <summary>
/// Chalk that follows whoever writes: a loop scratches for as long as he does, and every stroke starts with a hit.
/// </summary>
public class ChalkSound
{
    private AudioSource loop; // Null when nothing is being written, or someone else already sounds
    private float pitch;
    private int lastStroke;
    private float nextHit; // When there can be one

    /// <summary>
    /// Every frame while he writes. Size is of the letters, and bigger ones sound lower. Share is how loud, from 0 to 1.
    /// </summary>
    public void Follow(HandFontData font, int stroke, Vector2 place, float size, float share)
    {
        float sizePitch = Mathf.Pow(size, -font.sizePitch);
        bool isNew = loop == null;
        if (isNew)
        {
            loop = AudioManager.Instance.StartLoop(font.writeSound, place);
            if (loop == null) return;

            const float latestStart = 0.4f; // Part of the loop, so a word is over before it starts again
            loop.time = Random.Range(0f, loop.clip.length * latestStart);
            pitch = loop.pitch * sizePitch;
        }

        AudioManager.Instance.SetLoop(loop, place, share, pitch);

        bool isHit = isNew || stroke != lastStroke && Time.time >= nextHit;
        if (!isHit) return;

        lastStroke = stroke;
        nextHit = Time.time + font.hitPause.GetRandom();
        AudioManager.Instance.PlayPitched(font.hitSound, place, font.hitLoudness.GetRandom() * share, sizePitch);
    }

    public void Stop(HandFontData font)
    {
        if (loop != null && AudioManager.Instance != null) AudioManager.Instance.StopOne(loop, font.writeFadeTime);
        loop = null;
    }
}
