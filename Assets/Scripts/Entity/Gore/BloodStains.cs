using Unity.Mathematics;
using UnityEngine;

/// <summary>
/// The blood in every pixel of the level, and in the loose matter lying in it.
/// </summary>
public class BloodStains
{
    public const int Steps = 256; // Positions and speeds count in this many steps per pixel
    public const int MostTicks = 500; // A drop that hasn't landed by then left the level

    private readonly BloodConfig config;
    private readonly LevelPixels level;
    private readonly byte[] shares; // How full each pixel is, see BloodAmount; the texture is a copy
    private readonly Texture2D texture;
    private bool isChanged;

    private static readonly int StainsID = Shader.PropertyToID("_Stains");
    private static readonly int StainAreaID = Shader.PropertyToID("_StainArea");

    public BloodStains(BloodConfig newConfig, LevelPixels newLevel)
    {
        config = newConfig;
        level = newLevel;
        shares = new byte[level.Count];

        texture = new Texture2D(level.width, level.height, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
        isChanged = true;
        Upload();
        Shader.SetGlobalTexture(StainsID, texture);
        Shader.SetGlobalVector(StainAreaID, new Vector4(level.origin.x, level.origin.y, level.width, level.height));
    }

    public void Remove()
    {
        Shader.SetGlobalVector(StainAreaID, Vector4.zero);
        Object.Destroy(texture);
    }

    /// <summary>
    /// How many ticks a drop flies before it's inside the level.
    /// </summary>
    public float GetFlightTicks(int x, int y, int velocityX, int velocityY, int gravity)
    {
        if (IsSolid(x, y)) return 0f;

        for (int tick = 0; tick < MostTicks; tick++)
        {
            velocityY -= gravity;
            int checks = CountChecks(velocityX, velocityY);
            for (int i = 1; i <= checks; i++)
            {
                if (IsSolid(x + velocityX * i / checks, y + velocityY * i / checks)) return tick + i / (float)checks;
            }

            x += velocityX;
            y += velocityY;
        }

        return MostTicks;
    }

    // At least one per pixel
    public static int CountChecks(int velocityX, int velocityY) { return math.max(math.abs(velocityX), math.abs(velocityY)) / Steps + 1; }

    // Divided by Steps, always rounded down
    private bool IsSolid(int x, int y) { return level.TryGetCell(x >> 8, y >> 8, out int cell) && level.solid[cell]; }

    #region SOAKING
    /// <summary>
    /// Fills the pixel it hit, then pushes on the way it was flying through those already full. The same on every machine. Returns the
    /// last pixel that took some, the only one that can end up with more than it soaks up.
    /// </summary>
    public int Soak(int cell, int velocityX, int velocityY, uint seed, int volume, BloodKind kind)
    {
        int last = cell;
        bool isOnBackdrop = IsBackdrop(cell);
        for (uint step = 0; volume > 0; step++)
        {
            int taken = config.GetTaken(BloodAmount.GetVolume(level.blood[cell]), volume, step, GetCapacity(cell));
            if (taken > 0)
            {
                level.blood[cell] = BloodAmount.Add(level.blood[cell], taken, kind);
                volume -= taken;
                last = cell;
                Refresh(cell);
            }

            Vector2Int way = PushOn(velocityX, velocityY, math.hash(new uint2(seed, step)), config.soakWander);
            int x = cell % level.width + way.x;
            int y = cell / level.width + way.y;
            if (x < 0 || x >= level.width || y < 0 || y >= level.height) continue;

            int next = y * level.width + x;
            bool isPart = isOnBackdrop ? IsBackdrop(next) : level.solid[next] || level.matter[next] != 0;
            if (isPart) cell = next;
        }

        return last;
    }

    // On the underside of the level, with a whole drop more than it soaks up
    public bool CanDrip(int cell)
    {
        int below = cell - level.width;
        bool isUnderside = below >= 0 && level.solid[cell] && !level.solid[below];
        return isUnderside && BloodAmount.GetVolume(level.blood[cell]) >= config.pixelCapacity + config.dropVolume;
    }

    public void TakeDrop(int cell)
    {
        level.blood[cell] = BloodAmount.Add(level.blood[cell], -config.dropVolume, GetKind(cell));
        Refresh(cell);
    }

    public BloodKind GetKind(int cell) { return BloodAmount.GetKind(level.blood[cell]); }

    public void TakeAll(int cell)
    {
        level.blood[cell] = 0;
        Refresh(cell);
    }

    private int GetCapacity(int cell) { return level.solid[cell] || IsBackdrop(cell) ? config.pixelCapacity : config.matterCapacity; }

    private bool IsBackdrop(int cell) { return level.backdrop[cell] && !level.solid[cell] && level.matter[cell] == 0; }

    // One pixel to a side: mostly the way it was flying, sometimes any way
    public static Vector2Int PushOn(int velocityX, int velocityY, uint random, int wander)
    {
        int speedX = math.abs(velocityX);
        int speedY = math.abs(velocityY);
        bool strays = random % 100 < wander;
        uint pick = random >> 8;

        bool isSideways = strays ? (pick & 1) == 0 : pick % (uint)(speedX + speedY + 1) < speedX;
        bool isForward = strays ? (pick & 2) == 0 : (isSideways ? velocityX : velocityY) > 0;
        int step = isForward ? 1 : -1;
        return isSideways ? new Vector2Int(step, 0) : new Vector2Int(0, step);
    }
    #endregion

    #region SHOWING
    public void Refresh(int cell)
    {
        shares[cell] = BloodAmount.GetShare(level.blood[cell], GetCapacity(cell));
        isChanged = true;
    }

    public void Upload()
    {
        if (!isChanged) return;

        isChanged = false;
        texture.SetPixelData(shares, 0);
        texture.Apply(false);
    }

    public void Clear()
    {
        System.Array.Clear(level.blood, 0, level.blood.Length);
        System.Array.Clear(shares, 0, shares.Length);
        isChanged = true;
    }

    public byte[] Pack() { return LevelPixels.Pack(level.blood); }

    public void Unpack(byte[] packed)
    {
        LevelPixels.Unpack(packed, level.blood);
        for (int i = 0; i < shares.Length; i++) Refresh(i);
    }
    #endregion
}
