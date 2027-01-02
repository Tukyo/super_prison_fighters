using UnityEngine;

/// <summary>
/// A place in your cell you can pick, marked by its corners. The one you're on has a whole frame.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class CellSpot : MenuOption
{
    [Header("Settings")]
    [SerializeField] private CellSlot slot;
    [SerializeField] private Vector2Int size;

    private static readonly Color32 Corner = new(150, 152, 150, 255);
    private static readonly Color32 Frame = new(255, 146, 56, 255); // The same as what he wears on the photos
    private static readonly Vector4 Light = new(0.95f, 1.5f, 0f, 0f);
    private static readonly int LightID = Shader.PropertyToID("_Light");

    private readonly PixelMesh mesh = new();

    public CellSlot GetSlot() { return slot; }
    public override Vector2Int GetSize() { return size; }

    // They're close together, so nothing around it counts
    public override bool Contains(Vector2 point)
    {
        Vector2 pixel = (point - (Vector2)transform.position) / PixelScale.UnitsPerPixel;
        return pixel.x >= 0f && pixel.x < size.x && pixel.y >= 0f && pixel.y < size.y;
    }

    void OnEnable()
    {
        mesh.Create(GetComponent<MeshFilter>());
        MaterialPropertyBlock block = new();
        block.SetVector(LightID, Light);
        GetComponent<MeshRenderer>().SetPropertyBlock(block);
        Draw();
    }

    void OnDisable()
    {
        isSelected = false;
        mesh.Remove();
    }

    protected override void ShowSelected()
    {
        if (isActiveAndEnabled) Draw();
    }

    protected override void ShowPressed() { }

    private void Draw()
    {
        mesh.Clear();
        Vector2Int length = isSelected ? size : new Vector2Int(2, 2);
        Color32 color = isSelected ? Frame : Corner;
        for (int i = 0; i < 4; i++)
        {
            bool isRight = i % 2 == 1;
            bool isTop = i / 2 == 1;
            Vector2Int across = new(isRight ? size.x - length.x : 0, isTop ? size.y - 1 : 0);
            Vector2Int up = new(isRight ? size.x - 1 : 0, isTop ? size.y - length.y : 0);
            mesh.AddBlock(across, new Vector2Int(length.x, 1), color, 1f);
            mesh.AddBlock(up, new Vector2Int(1, length.y), color, 1f);
        }

        mesh.Upload();
    }
}
