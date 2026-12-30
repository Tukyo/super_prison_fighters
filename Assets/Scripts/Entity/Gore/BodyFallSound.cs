using UnityEngine;

/// <summary>
/// Someone who died hitting the ground, and again whenever he falls down from somewhere. Loose arms and legs don't have one.
/// </summary>
public class BodyFallSound : MonoBehaviour
{
    [SerializeField] private PlayerSoundConfig config;

    private const float GroundReach = 26f; // Pixels under his middle
    private const float SampleTime = 0.05f; // Seconds. He moves in physics steps, so from one frame to the next says nothing
    private const float StopShare = 0.5f; // Of his falling speed. Slower than that, something stopped him
    private const float Pause = 0.6f; // Seconds until he can be heard falling again
    private const float Quietest = 0.4f;

    private Vector2 lastPlace;
    private float sampledFor = -1f; // Below 0 before the first one
    private float fallSpeed; // The fastest since he last lay still
    private float quietUntil;

    public void UpdateFall(Vector2 place)
    {
        if (sampledFor < 0f)
        {
            lastPlace = place;
            sampledFor = 0f;
        }

        sampledFor += Time.deltaTime;
        if (sampledFor < SampleTime) return;

        float speed = (lastPlace.y - place.y) / sampledFor;
        lastPlace = place;
        sampledFor = 0f;
        fallSpeed = Mathf.Max(fallSpeed, speed);
        if (speed < fallSpeed * StopShare) Stop(place);
    }

    private void Stop(Vector2 place)
    {
        float speed = fallSpeed;
        fallSpeed = 0f;
        if (speed < config.bodyFallSpeeds.Min || Time.time < quietUntil) return;

        MovementSoundData ground = config.FindSounds(place, Vector2.down, GroundReach);
        if (ground == null) return; // Only slowed down in the air

        quietUntil = Time.time + Pause;
        float share = Mathf.InverseLerp(config.bodyFallSpeeds.Min, config.bodyFallSpeeds.Max, speed);
        AudioManager.Instance.PlayAt(ground.bodyFall, place, Mathf.Lerp(Quietest, 1f, share));
    }
}
