using UnityEngine;

[CreateAssetMenu(fileName = "PlayerSoundConfig", menuName = "Scriptable Objects/Entity/Player/PlayerSoundConfig")]
public class PlayerSoundConfig : ScriptableObject
{
    [System.Serializable]
    public struct Ground
    {
        public MaterialID surface;
        public MovementSoundData sounds;
    }

    [Header("Grounds")]
    [SerializeField] private Ground[] grounds;
    public MovementSoundData gore; // On top of the ground, when enough of it lies there
    [Range(0f, 1f)] public float underGore = 1f; // How loud the ground still is under it
    public MaterialID[] goreMaterials = { MaterialID.Flesh, MaterialID.Organ };
    public int leastGore = 3; // Pixels under a foot
    [Range(0f, 1f)] public float leastBlood = 0.5f; // How soaked the ground is, as a part of what it can hold

    [Header("Loudness")]
    [Range(0f, 1f)] public float jogging = 0.55f;
    [Range(0f, 1f)] public float sprinting = 1f;
    [Range(0f, 1f)] public float crouching = 0.2f;
    [Range(0f, 1f)] public float jumping = 0.6f;
    [Range(0f, 1f)] public float vaulting = 0.7f;
    // Units per second. Slower is silent, faster is as loud as it gets
    public FloatRange landingSpeeds = new(4f, 24f);
    public FloatRange slidingSpeeds = new(1f, 11f);
    public FloatRange bodyFallSpeeds = new(0.8f, 14f);

    [Header("Sliding")]
    public FloatRange slidePitch = new(0.85f, 1.15f); // Slow to fast
    public float slideFadeTime = 0.12f; // Seconds

    [Header("Finding The Ground")]
    public LayerMask groundLayers;

    public bool IsGore(Vector2 feet, float width)
    {
        MatterManager matter = MatterManager.Instance;
        return matter.CountLying(feet, width, goreMaterials) >= leastGore || matter.GetGroundBlood(feet, width) >= leastBlood;
    }

    // Of whatever is that way. Null when there's nothing, or nobody has sounds for it
    public MovementSoundData FindSounds(Vector2 from, Vector2 way, float pixels)
    {
        RaycastHit2D hit = Physics2D.Raycast(from, way, pixels * PixelScale.UnitsPerPixel, groundLayers);
        return hit.collider != null && hit.collider.TryGetComponent(out Surface surface) ? GetSounds(surface.GetID()) : null;
    }

    private MovementSoundData GetSounds(MaterialID surface)
    {
        foreach (Ground ground in grounds)
        {
            if (ground.surface == surface) return ground.sounds;
        }

        return null;
    }
}
