using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Shows everyone roughly what he carries. It hangs on his hip, on whole pixels, and is only for show.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PlayerBelt : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PixelBody pixelBody;

    [Header("Look")]
    [SerializeField] private Color32 topColor = new(24, 18, 16, 255);
    [SerializeField] private Color32 bottomColor = new(58, 42, 30, 255);
    [SerializeField] private Vector2 hip = new(13f, 24f); // On the body's canvas, where the middle of the belt is
    [SerializeField] private int width = 8; // Pixels
    [SerializeField] private int[] slots = { 2, -1, -4, -7 }; // Pixels forward from the middle: two light ones, then two heavy ones

    [SerializeField] private int[] toolSlots = { -6, 3, -10, 7 }; // Clipped on above the belt

    private readonly PixelMesh mesh = new();
    private readonly List<Vector2Int> cells = new();
    private readonly List<Color32> colors = new();
    private MeshRenderer meshRenderer;
    private InventoryState shownState;
    private float shownFacing;
    private bool isDrawn;

    public void Initialize()
    {
        meshRenderer = GetComponent<MeshRenderer>();
        mesh.Create(GetComponent<MeshFilter>());
        isDrawn = false;
    }

    void OnDestroy()
    {
        if (meshRenderer != null) mesh.Remove(); // Otherwise he never spawned
    }

    public void UpdateLook(InventoryState state, InventoryConfig config, WeaponRegistry weapons, bool isDead)
    {
        bool isEmpty = state.lightMagazines + state.heavyMagazines + state.tools == 0;
        meshRenderer.enabled = !isDead && !isEmpty;
        if (!meshRenderer.enabled) return;

        PixelPose pose = pixelBody.GetPose();
        if (!isDrawn || !state.IsSame(shownState) || pose.facing != shownFacing) Draw(state, config, weapons, pose.facing);

        Vector2 place = (Vector2)pixelBody.transform.position + PixelBody.GetDrawnPoint(BodySegment.Torso, hip, pose);
        transform.position = (Vector2)Vector2Int.RoundToInt(place / PixelScale.UnitsPerPixel) * PixelScale.UnitsPerPixel;
    }

    private void Draw(InventoryState state, InventoryConfig config, WeaponRegistry weapons, float facing)
    {
        isDrawn = true;
        shownState = state;
        shownFacing = facing;

        mesh.Clear();
        mesh.AddBlock(new Vector2Int(-width / 2, -1), new Vector2Int(width, 1), bottomColor, 0f);
        mesh.AddBlock(new Vector2Int(-width / 2, 0), new Vector2Int(width, 1), topColor, 0f);
        Hang(MagazineKind.Light, 0, state, config);
        Hang(MagazineKind.Heavy, 2, state, config);
        for (int i = 0; i < state.tools; i++) ClipTool(weapons.Get(state.tool).tool.look.belt, state.GetToolPaint(i), toolSlots[i]);
        mesh.Upload();
    }

    private void Hang(MagazineKind kind, int firstSlot, InventoryState state, InventoryConfig config)
    {
        int count = state.Count(kind);
        LoosePieceData piece = config.Get(kind).beltPiece;
        if (count > 0) HangPiece(piece, slots[firstSlot]);
        if (count >= config.secondOnBelt) HangPiece(piece, slots[firstSlot + 1]);
    }

    private void ClipTool(ItemLookData look, uint paint, int forward)
    {
        look.ListPixels(false, true, paint, cells, colors);
        for (int i = 0; i < cells.Count; i++)
        {
            int x = forward + cells[i].x;
            if (shownFacing < 0f) x = -1 - x;
            mesh.AddBlock(new Vector2Int(x, cells[i].y - 1), Vector2Int.one, colors[i], 0f);
        }
    }

    // Its top is level with the belt
    private void HangPiece(LoosePieceData piece, int forward)
    {
        for (int i = 0; i < piece.pixels.Length; i++)
        {
            if (piece.pixels[i].a == 0) continue;

            int x = forward + i % piece.size.x;
            if (shownFacing < 0f) x = -1 - x;
            mesh.AddBlock(new Vector2Int(x, i / piece.size.x - piece.size.y + 1), Vector2Int.one, piece.pixels[i], 0f);
        }
    }
}
