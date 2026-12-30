using System.Collections;
using UnityEngine;

/// <summary>
/// A pair of dice on the floor of your cell, for a random look.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class DiceRoll : MonoBehaviour
{
    private const int Size = 5; // Pixels
    private const float RollTime = 0.55f; // Seconds
    private const float FaceTime = 0.06f; // Seconds each side shows while they roll
    private const float Height = 15f; // Pixels they jump
    private static readonly Color32 Side = new(222, 214, 196, 255);
    private static readonly Color32 Edge = new(150, 142, 128, 255);
    private static readonly Color32 Dot = new(40, 26, 26, 255);
    private static readonly Vector4 Light = new(0.95f, 1.6f, 0f, 0f);
    private static readonly int LightID = Shader.PropertyToID("_Light");

    private readonly PixelMesh mesh = new();
    private readonly int[] faces = { 5, 2 };

    void OnEnable()
    {
        mesh.Create(GetComponent<MeshFilter>());
        MaterialPropertyBlock block = new();
        block.SetVector(LightID, Light);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
        StartCoroutine(Drop(1f, 0f));
    }

    void OnDisable() { mesh.Remove(); }

    public IEnumerator Roll()
    {
        float nextFace = 0f;
        for (float time = 0f; time < RollTime; time += Time.deltaTime)
        {
            float share = time / RollTime;
            if (time >= nextFace)
            {
                for (int i = 0; i < faces.Length; i++) faces[i] = Random.Range(1, 7);
                nextFace += FaceTime;
            }

            // Up once, then a small bounce
            float jump = share < 0.7f ? Mathf.Sin(share / 0.7f * Mathf.PI) : 0.25f * Mathf.Sin((share - 0.7f) / 0.3f * Mathf.PI);
            Draw(Mathf.RoundToInt(jump * Height), Mathf.RoundToInt(jump * Height * 0.7f));
            yield return null;
        }

        Draw(0, 0);
    }

    public IEnumerator Leave() { return Drop(0f, 1f); }

    // Into view from above, or back out. 1 is out of view
    private IEnumerator Drop(float from, float to)
    {
        const float dropTime = 0.3f; // Seconds
        const float outOfView = 80f; // Pixels
        for (float time = 0f; time < dropTime; time += Time.deltaTime)
        {
            float share = time / dropTime;
            float height = Mathf.Lerp(from, to, share * share) * outOfView;
            Draw(Mathf.RoundToInt(height), Mathf.RoundToInt(height * 1.4f));
            yield return null;
        }

        Draw(Mathf.RoundToInt(to * outOfView * 2f), Mathf.RoundToInt(to * outOfView * 2f));
    }

    private void Draw(int first, int second)
    {
        mesh.Clear();
        DrawDie(new Vector2Int(0, first), faces[0]);
        DrawDie(new Vector2Int(Size + 2, second), faces[1]);
        mesh.Upload();
    }

    private void DrawDie(Vector2Int place, int face)
    {
        mesh.AddBlock(place, new Vector2Int(Size, Size), Side, 1f);
        mesh.AddBlock(place, new Vector2Int(Size, 1), Edge, 1f);
        if (face % 2 == 1) AddDot(place, 2, 2);
        if (face > 1)
        {
            AddDot(place, 1, 3);
            AddDot(place, 3, 1);
        }

        if (face > 3)
        {
            AddDot(place, 1, 1);
            AddDot(place, 3, 3);
        }

        if (face != 6) return;

        AddDot(place, 1, 2);
        AddDot(place, 3, 2);
    }

    private void AddDot(Vector2Int place, int x, int y) { mesh.AddBlock(place + new Vector2Int(x, y), Vector2Int.one, Dot, 1f); }
}
