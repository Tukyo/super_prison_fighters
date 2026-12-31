using UnityEngine;

/// <summary>
/// The red line out of every gun someone with the Laser Sight card holds. Everyone sees it.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class PlayerLaserSight : MonoBehaviour
{
    private readonly PixelMesh mesh = new();
    private bool isReady;
    private bool isEmpty;

    public void Initialize()
    {
        if (!isReady) mesh.Create(GetComponent<MeshFilter>());
        isReady = true;
        isEmpty = false;
        Hide();
    }

    void OnDestroy()
    {
        if (isReady) mesh.Remove();
    }

    public void Hide()
    {
        if (isEmpty) return;

        isEmpty = true;
        mesh.Clear();
        mesh.Upload();
    }

    public void Show(LaserSightSettings settings, PlayerNetworkController owner, Vector2 muzzle, Vector2 aim, LayerMask solidLayers)
    {
        isEmpty = false;
        transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        mesh.Clear();

        float length = GetLength(settings.reach, owner, muzzle, aim, solidLayers) / PixelScale.UnitsPerPixel;
        Vector2 start = muzzle / PixelScale.UnitsPerPixel;
        for (float along = Mathf.Repeat(Time.time * settings.flowSpeed, settings.gap); along < length; along += settings.gap)
        {
            mesh.AddBlock(Vector2Int.FloorToInt(start + aim * along), Vector2Int.one, settings.lineColor, 0f);
        }

        mesh.AddBlock(Vector2Int.FloorToInt(start + aim * length) - Vector2Int.one, Vector2Int.one * 2, settings.dotColor, 0f);
        mesh.Upload();
    }

    // Until the first wall or body, as they're drawn here
    private float GetLength(float reach, PlayerNetworkController owner, Vector2 muzzle, Vector2 aim, LayerMask solidLayers)
    {
        RaycastHit2D wall = Physics2D.Raycast(muzzle, aim, reach, solidLayers);
        float length = wall.collider == null ? reach : wall.distance;
        foreach (PlayerNetworkController target in PlayerNetworkController.All)
        {
            PlayerController player = target.GetPlayerController();
            if (target == owner || player.IsDead()) continue;

            PixelBody body = player.GetPixelBody();
            if (body.TryHitPixel(body.GetPose(), muzzle - (Vector2)body.transform.position, aim, length, 1, out float distance, out _, out _)) length = distance;
        }

        return length;
    }
}
