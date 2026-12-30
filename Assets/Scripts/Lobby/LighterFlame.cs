using System.Collections;
using UnityEngine;

/// <summary>
/// A lighter that catches on the third try, and lights up whoever holds it.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class LighterFlame : MonoBehaviour
{
    [SerializeField] private ArenaLight glow;

    private static readonly float[] Tries = { 0.05f, 0.16f, 0.05f, 0.13f }; // Seconds on, then off, and so on
    private static readonly Color32 Core = new(255, 236, 150, 255);
    private static readonly Color32 Edge = new(255, 140, 40, 255);

    private readonly PixelMesh mesh = new();

    void OnEnable()
    {
        mesh.Create(GetComponent<MeshFilter>());
        PutOut();
    }

    void OnDisable() { mesh.Remove(); }

    // Pixels from the middle of the world
    public IEnumerator Burn(Vector2 place, float time)
    {
        glow.transform.position = place * PixelScale.UnitsPerPixel;
        Vector2Int pixel = Vector2Int.FloorToInt(place);
        for (int i = 0; i < Tries.Length; i++)
        {
            if (i % 2 == 0) Draw(pixel, 1);
            else PutOut();
            yield return new WaitForSeconds(Tries[i]);
        }

        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            Draw(pixel, 2 + Mathf.FloorToInt(Mathf.PerlinNoise(Time.time * 14f, 0f) * 2.5f));
            yield return null;
        }

        PutOut();
    }

    public void PutOut()
    {
        glow.enabled = false;
        mesh.Clear();
        mesh.Upload();
    }

    private void Draw(Vector2Int place, int height)
    {
        glow.enabled = true;
        glow.SetShare(0.4f + height * 0.2f);
        mesh.Clear();
        for (int y = 0; y < height; y++) mesh.AddBlock(place + new Vector2Int(0, y + 1), Vector2Int.one, y == height - 1 ? Edge : Core, 1f);
        mesh.Upload();
    }
}
