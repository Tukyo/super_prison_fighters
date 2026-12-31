using UnityEngine;

/// <summary>
/// One card on the board, drawn by its shader. Whoever holds it moves and turns it.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class CardView : MonoBehaviour
{
    public static readonly Vector2Int Size = new(140, 188); // Pixels, tape included. The shader has the same
    private const float Reach = 200f; // Pixels from its middle that a big, turned card with its shadow can cover

    private static readonly int DrawingID = Shader.PropertyToID("_Drawing");
    private static readonly int TurnID = Shader.PropertyToID("_Turn");
    private static readonly int MiddleID = Shader.PropertyToID("_Middle");
    private static readonly int LiftID = Shader.PropertyToID("_Lift");

    private Material material;
    private Mesh mesh;
    private Texture2D drawing;

    // Everything in pixels from the middle of the board's screen, and degrees
    public Vector2 Place { get; set; }
    public Vector2 Tilt { get; set; } // -1 to 1 each way
    public float Roll { get; set; }
    public float Scale { get; set; } = 1f;
    public float Lift { get; set; }

    public void Create(CardData data)
    {
        MeshRenderer meshRenderer = GetComponent<MeshRenderer>();
        material = meshRenderer.material;
        CreateMesh();

        Color32[] shown = new Color32[Size.x * Size.y];
        for (int i = 0; i < shown.Length; i++)
        {
            if (data.pixels[i] > 0) shown[i] = data.colors[data.pixels[i] - 1];
        }

        drawing = new Texture2D(Size.x, Size.y, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point, hideFlags = HideFlags.HideAndDontSave };
        drawing.SetPixels32(shown);
        drawing.Apply(false);
        material.SetTexture(DrawingID, drawing);
    }

    private void CreateMesh()
    {
        const float reach = Reach * PixelScale.UnitsPerPixel;

        mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(new[] { new Vector3(-reach, -reach), new Vector3(reach, -reach), new Vector3(-reach, reach), new Vector3(reach, reach) });
        mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    void OnDestroy()
    {
        Destroy(material);
        Destroy(mesh);
        Destroy(drawing);
    }

    public void SetOrder(int order) { GetComponent<MeshRenderer>().sortingOrder = order; }

    // Where the board's own screen is, so it stays on whole pixels
    public void Show()
    {
        const float sideways = 0.24f; // Radians at the most
        const float upward = 0.18f;

        Vector2 snapped = new(Mathf.Round(Place.x), Mathf.Round(Place.y));
        transform.localPosition = snapped * PixelScale.UnitsPerPixel;
        material.SetVector(MiddleID, snapped);
        material.SetVector(TurnID, new Vector4(Tilt.x * sideways, Tilt.y * upward, Roll * Mathf.Deg2Rad, Scale));
        material.SetFloat(LiftID, Mathf.Round(Lift));
    }

    public bool IsUnder(Vector2 point)
    {
        Vector2 away = point - Place;
        return Mathf.Abs(away.x) < Size.x * 0.5f && Mathf.Abs(away.y) < Size.y * 0.5f;
    }
}
