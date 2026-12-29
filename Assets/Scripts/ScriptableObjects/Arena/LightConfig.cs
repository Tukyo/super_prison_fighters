using UnityEngine;

[CreateAssetMenu(fileName = "LightConfig", menuName = "Scriptable Objects/Arena/LightConfig")]
public class LightConfig : ScriptableObject
{
    [Header("Shaders")]
    public Shader shadowShader; // How far light gets in every direction
    public Shader lightShader;
    public Shader windowShader;

    [Header("Lamps")]
    public int lampWidth = 12; // Pixels light comes from; wider makes softer shadows
    public float wallGlow = 15f; // Pixels light still reaches into something solid

    [Header("Players")]
    [Range(0f, 1f)] public float playerShadow = 0.6f; // How dark their shadow on the background is

    [Header("Muzzle Flashes")]
    public Color flashColor = new(1f, 0.8f, 0.5f);
    public float flashStrength = 1.6f;
    public int flashRadius = 170; // Pixels
    public float flashDuration = 0.07f;
}
