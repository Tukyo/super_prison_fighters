using UnityEngine;

/// <summary>
/// The sign at the top of the arena: his weapon and its bullets, what he carries, his blood and his breath. Everyone only sees their own.
/// Its position is its bottom left corner.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PlayerSign : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerSignConfig config;
    [SerializeField] private InventoryConfig inventory;
    [SerializeField] private WeaponRegistry weapons;
    [SerializeField] private PixelText bulletText;
    [SerializeField] private PixelText lightText;
    [SerializeField] private PixelText heavyText;
    [SerializeField] private PixelText toolText;

    // Pixels from the bottom left
    private static readonly RectInt WeaponWindow = new(6, 3, 72, 19);
    private const int GunMiddle = 29; // With a number next to it
    private static readonly Vector2Int LightPlace = new(85, 6);
    private static readonly Vector2Int HeavyPlace = new(113, 6);
    private static readonly Vector2Int ToolPlace = new(147, 6);
    private static readonly Vector2Int TubePlace = new(182, 6);
    private static readonly Vector2Int BatteryPlace = new(251, 6);

    private PixelCanvas canvas;
    private BloodTube tube;
    private SignBattery battery;
    private MeshRenderer meshRenderer;
    private Mesh mesh;
    private PlayerNetworkController player; // Whoever plays on this machine

    private static readonly int PictureID = Shader.PropertyToID("_Picture");

    void Start()
    {
        canvas = new PixelCanvas(config.plate.size);
        tube = new BloodTube(config, TubePlace);
        battery = new SignBattery(config, BatteryPlace);

        meshRenderer = GetComponent<MeshRenderer>();
        MaterialPropertyBlock properties = new();
        properties.SetTexture(PictureID, canvas.GetTexture());
        meshRenderer.SetPropertyBlock(properties);

        CreateMesh();
        Show(false);
    }

    void OnDestroy()
    {
        if (canvas == null) return;

        canvas.Remove();
        Destroy(mesh);
    }

    private void CreateMesh()
    {
        Vector2 size = (Vector2)config.plate.size * PixelScale.UnitsPerPixel;
        mesh = new Mesh { hideFlags = HideFlags.HideAndDontSave };
        mesh.SetVertices(new[] { Vector3.zero, new Vector3(size.x, 0f), new Vector3(0f, size.y), (Vector3)size });
        mesh.SetUVs(0, new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one });
        mesh.SetTriangles(new[] { 0, 2, 1, 1, 2, 3 }, 0);
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }

    private void Show(bool isShown)
    {
        meshRenderer.enabled = isShown;
        bulletText.gameObject.SetActive(isShown);
        lightText.gameObject.SetActive(isShown);
        heavyText.gameObject.SetActive(isShown);
        toolText.gameObject.SetActive(isShown);
    }

    void Update()
    {
        if (player == null) player = PlayerNetworkController.All.Find(other => other.IsPlayedHere());
        if (meshRenderer.enabled != (player != null)) Show(player != null);
        if (player == null) return;

        PlayerMoveState state = player.GetPlayerController().GetMoveState();
        tube.Update(player.GetHealthController().GetHealth() / 100f, state.velocity.x, Time.deltaTime);
        battery.Update(1f - state.exertion);

        WeaponData weapon = weapons.Get(state.weapon.id);
        canvas.Draw(config.plate, 0, 0, 1f);
        DrawWeapon(weapon, state.weapon);
        DrawMagazine(MagazineKind.Light, LightPlace, lightText, weapon, state.inventory);
        DrawMagazine(MagazineKind.Heavy, HeavyPlace, heavyText, weapon, state.inventory);
        DrawTools(state.inventory);
        tube.Draw(canvas);
        battery.Draw(canvas);
        canvas.Upload();
    }

    private void DrawWeapon(WeaponData weapon, WeaponState state)
    {
        bool isGun = weapon.melee == null;
        Vector2Int size = weapon.icon.size;
        int left = isGun ? GunMiddle - size.x / 2 : WeaponWindow.x + (WeaponWindow.width - size.x) / 2;
        canvas.Draw(weapon.icon, left, (config.plate.size.y - size.y) / 2, 1f);

        // One that nobody fired yet still has to be loaded
        int bullets = state.isLoaded ? (state.isChambered ? 1 : 0) + (state.hasMagazine ? state.bullets : 0) : isGun ? weapon.magazine.size : 0;
        bulletText.SetText(isGun ? bullets.ToString() : "");
        bulletText.SetColor(bullets == 0 ? config.emptyTextColor : config.textColor);
    }

    // Its window is empty until he has any
    private void DrawTools(InventoryState carried)
    {
        toolText.SetText(carried.tools > 0 ? carried.tools.ToString() : "");
        if (carried.tools > 0) canvas.Draw(weapons.Get(carried.tool).icon, ToolPlace.x, ToolPlace.y, 1f);
    }

    private void DrawMagazine(MagazineKind kind, Vector2Int place, PixelText text, WeaponData weapon, InventoryState carried)
    {
        int count = carried.Count(kind);
        bool isUsable = count > 0 && weapon.melee == null && weapon.IsReloadable() && weapon.magazine.kind == kind;
        canvas.Draw(inventory.Get(kind).icon, place.x, place.y, isUsable ? 1f : config.dimmed);
        text.SetText(count.ToString());
        text.SetColor(isUsable ? config.textColor : config.dimmedTextColor);
    }
}
