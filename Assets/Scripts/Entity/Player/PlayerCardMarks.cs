using UnityEngine;

/// <summary>
/// What cards show only to the person who has them: an arrow over whoever won the last round, and a light at the hatch that opens next.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PlayerCardMarks : MonoBehaviour
{
    private readonly PixelMesh mesh = new();
    private bool isReady;
    private bool isEmpty = true;

    void OnDestroy()
    {
        if (isReady) mesh.Remove();
    }

    public void Show(CardConfig config, PlayerNetworkController marked, bool hasHatch, Vector2 mouth, Vector2 way)
    {
        bool hasArrow = marked != null && !marked.GetPlayerController().IsDead();
        if (!hasArrow && !hasHatch && isEmpty) return;

        if (!isReady) mesh.Create(GetComponent<MeshFilter>());
        isReady = true;
        isEmpty = !hasArrow && !hasHatch;
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        mesh.Clear();
        if (hasArrow) DrawArrow(config.snitch, marked.GetPlayerController().GetPixelBody().transform.position);
        if (hasHatch) DrawLight(config.insideMan, mouth, way);
        mesh.Upload();
    }

    // Points down at him, and bobs
    private void DrawArrow(SnitchSettings settings, Vector2 body)
    {
        const int half = 4;

        int bob = Mathf.RoundToInt(Mathf.Sin(Time.time * 6f) * 1.5f);
        Vector2Int tip = Vector2Int.RoundToInt(body / PixelScale.UnitsPerPixel) + Vector2Int.up * (settings.height + bob);
        for (int row = 0; row <= half; row++) mesh.AddBlock(tip + new Vector2Int(-row, row), new Vector2Int(row * 2 + 1, 1), settings.color, 0f);
        mesh.AddBlock(tip + new Vector2Int(-1, half + 1), new Vector2Int(3, 5), settings.color, 0f);
    }

    private void DrawLight(InsideManSettings settings, Vector2 mouth, Vector2 way)
    {
        int size = Mathf.RoundToInt(2f + Mathf.Sin(Time.time * 7f));
        Vector2Int middle = Vector2Int.RoundToInt(mouth / PixelScale.UnitsPerPixel + way * settings.distance);
        for (int row = -size; row <= size; row++)
        {
            int half = size - Mathf.Abs(row);
            mesh.AddBlock(middle + new Vector2Int(-half, row), new Vector2Int(half * 2 + 1, 1), settings.color, 0f);
        }
    }
}
