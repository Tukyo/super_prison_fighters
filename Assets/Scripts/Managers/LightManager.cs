using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// Works out where light gets to, once per frame for the whole arena. For every lamp it first finds how far light travels in each
/// direction, stopped by the level and by players, and then lights every pixel that is closer than that.
/// </summary>
public class LightManager : MonoBehaviour
{
    public static LightManager Instance { get; private set; }

    [Header("References")]
    [SerializeField] private LightConfig config;

    private const int MostLights = 32; // These match the shaders
    private const int RaysPerLight = 5;
    private const int Directions = 1024;
    private const int MostWindows = 64;

    private struct Flash
    {
        public Vector2 position;
        public float endsAt;
    }

    private struct Glow
    {
        public Vector2 position;
        public int radius;
        public Color color;
    }

    private LevelPixels level;
    private Texture2D solidTexture;
    private byte[] solid; // What stops light: the level, and any LightWall
    private int shownWalls = -1;
    private RenderTexture playerMask;
    private RenderTexture reach;
    private RenderTexture lit; // With the players' shadows, for the background
    private RenderTexture litOpen; // Without, for everything players shouldn't darken
    private Material shadowMaterial;
    private Material lightMaterial;
    private Material windowMaterial;
    private readonly Vector4[] windows = new Vector4[MostWindows];
    private CommandBuffer commands;
    private readonly RenderTargetIdentifier[] targets = new RenderTargetIdentifier[2];
    private readonly List<Flash> flashes = new();
    private readonly List<Glow> glows = new(); // Only for the next frame
    private readonly Vector4[] places = new Vector4[MostLights]; // Pixel in the arena, radius, 1 for a lamp
    private readonly Vector4[] colors = new Vector4[MostLights];

    private static readonly int AreaID = Shader.PropertyToID("_LightArea");
    private static readonly int LitID = Shader.PropertyToID("_LampLight");
    private static readonly int LitOpenID = Shader.PropertyToID("_LampLightOpen");
    private static readonly int SolidID = Shader.PropertyToID("_LightSolid");
    private static readonly int PlayersID = Shader.PropertyToID("_LightPlayers");
    private static readonly int ReachID = Shader.PropertyToID("_LightReach");
    private static readonly int PlacesID = Shader.PropertyToID("_LightPlaces");
    private static readonly int ColorsID = Shader.PropertyToID("_LightColors");
    private static readonly int WindowsID = Shader.PropertyToID("_WindowPlaces");
    private static readonly int BeamID = Shader.PropertyToID("_WindowBeam");
    private static readonly int ThroughID = Shader.PropertyToID("_WindowThrough");
    private static readonly int SettingsID = Shader.PropertyToID("_LightSettings");

    void Awake()
    {
        Instance = this;
        level = LevelManager.GetPixels();

        solid = new byte[level.Count];
        solidTexture = new Texture2D(level.width, level.height, TextureFormat.R8, false, true) { filterMode = FilterMode.Point };
        MarkWalls();

        playerMask = Create(level.width, level.height, RenderTextureFormat.R8);
        reach = Create(Directions, MostLights * RaysPerLight, RenderTextureFormat.RGHalf);
        lit = Create(level.width, level.height, RenderTextureFormat.ARGBHalf);
        litOpen = Create(level.width, level.height, RenderTextureFormat.ARGBHalf);
        targets[0] = lit;
        targets[1] = litOpen;

        shadowMaterial = new Material(config.shadowShader);
        lightMaterial = new Material(config.lightShader);
        windowMaterial = new Material(config.windowShader);
        commands = new CommandBuffer { name = "Arena Light" };

        Shader.SetGlobalVector(AreaID, new Vector4(level.origin.x, level.origin.y, level.width, level.height));
        Shader.SetGlobalTexture(SolidID, solidTexture);
        Shader.SetGlobalTexture(PlayersID, playerMask);
        Shader.SetGlobalTexture(ReachID, reach);
        Shader.SetGlobalTexture(LitID, lit);
        Shader.SetGlobalTexture(LitOpenID, litOpen);
        RenderPipelineManager.beginCameraRendering += Draw;
    }

    void OnDestroy()
    {
        RenderPipelineManager.beginCameraRendering -= Draw;
        if (Instance == this) Instance = null;
        playerMask.Release();
        reach.Release();
        lit.Release();
        litOpen.Release();
        commands.Release();
        Destroy(solidTexture);
        Destroy(shadowMaterial);
        Destroy(lightMaterial);
        Destroy(windowMaterial);
    }

    private static RenderTexture Create(int width, int height, RenderTextureFormat format)
    {
        RenderTexture texture = new(width, height, 0, format, RenderTextureReadWrite.Linear) { filterMode = FilterMode.Point };
        texture.Create();
        return texture;
    }

    private void MarkWalls()
    {
        shownWalls = LightWall.Version;
        for (int i = 0; i < solid.Length; i++) solid[i] = level.solid[i] ? byte.MaxValue : (byte)0;
        foreach (LightWall wall in LightWall.All) MarkWall(wall.GetArea());

        solidTexture.SetPixelData(solid, 0);
        solidTexture.Apply(false);
    }

    private void MarkWall(RectInt area)
    {
        foreach (Vector2Int pixel in area.allPositionsWithin)
        {
            if (level.TryGetCell(pixel.x, pixel.y, out int cell)) solid[cell] = byte.MaxValue;
        }
    }

    // Only for show, so every machine lights its own
    public void AddFlash(Vector2 position) { flashes.Add(new Flash { position = position, endsAt = Time.time + config.flashDuration }); }

    // The same, for something that shines every frame
    public void AddGlow(Vector2 position, int radius, Color color) { glows.Add(new Glow { position = position, radius = radius, color = color }); }

    private void Draw(ScriptableRenderContext context, Camera drawn)
    {
        if (drawn != CameraManager.Instance.GetMainCamera()) return;

        if (shownWalls != LightWall.Version) MarkWalls();

        int count = ListLights();
        commands.Clear();
        MaskPlayers();

        commands.SetGlobalVectorArray(PlacesID, places);
        commands.SetGlobalVectorArray(ColorsID, colors);
        commands.SetGlobalVector(SettingsID, new Vector4(config.lampWidth, config.wallGlow, config.playerShadow, count));
        commands.SetRenderTarget(reach);
        commands.DrawProcedural(Matrix4x4.identity, shadowMaterial, 0, MeshTopology.Triangles, 3);
        commands.SetRenderTarget(targets, lit);
        commands.ClearRenderTarget(false, true, Color.clear);
        if (count > 0) commands.DrawProcedural(Matrix4x4.identity, lightMaterial, 0, MeshTopology.Triangles, 6, count);
        DrawWindows();

        context.ExecuteCommandBuffer(commands);
        context.Submit();
    }

    private void DrawWindows()
    {
        int count = Mathf.Min(ArenaWindow.All.Count, MostWindows);
        if (count == 0) return;

        for (int i = 0; i < count; i++)
        {
            Vector3 place = ArenaWindow.All[i].GetPlace();
            windows[i] = new Vector4(place.x - level.origin.x, place.y - level.origin.y, place.z, 0f);
        }

        commands.SetGlobalVectorArray(WindowsID, windows);
        commands.SetGlobalVector(BeamID, SkyManager.Instance.WindowBeam);
        commands.SetGlobalFloat(ThroughID, SkyManager.Instance.GetThroughBars());
        commands.DrawProcedural(Matrix4x4.identity, windowMaterial, 0, MeshTopology.Triangles, 6, count);
    }

    private int ListLights()
    {
        int count = 0;
        foreach (ArenaLight lamp in ArenaLight.All)
        {
            if (count < MostLights) AddLight(count++, lamp.transform.position, lamp.GetRadius(), lamp.GetColor() * SkyManager.Instance.LampStrength, !lamp.IsAllAround());
        }

        flashes.RemoveAll(flash => Time.time >= flash.endsAt);
        foreach (Flash flash in flashes)
        {
            float left = (flash.endsAt - Time.time) / config.flashDuration;
            if (count < MostLights) AddLight(count++, flash.position, config.flashRadius, config.flashColor * (config.flashStrength * left), false);
        }

        foreach (Glow glow in glows)
        {
            if (count < MostLights) AddLight(count++, glow.position, glow.radius, glow.color, false);
        }

        glows.Clear();

        return count;
    }

    private void AddLight(int index, Vector2 position, int radius, Color color, bool isLamp)
    {
        Vector2 pixel = position / PixelScale.UnitsPerPixel - level.origin;
        places[index] = new Vector4(pixel.x, pixel.y, radius, isLamp ? 1f : 0f);
        colors[index] = color;
    }

    // The outlines of everyone alive, from the same shader that draws them
    private void MaskPlayers()
    {
        Vector2 size = new Vector2(level.width, level.height) * PixelScale.UnitsPerPixel;
        Vector2 from = (Vector2)level.origin * PixelScale.UnitsPerPixel;
        commands.SetRenderTarget(playerMask);
        commands.ClearRenderTarget(false, true, Color.clear);
        commands.SetViewProjectionMatrices(Matrix4x4.identity, Matrix4x4.Ortho(from.x, from.x + size.x, from.y, from.y + size.y, -100f, 100f));

        foreach (PlayerNetworkController player in PlayerNetworkController.All)
        {
            PixelBody body = player.GetPlayerController().GetPixelBody();
            if (body.IsVisible()) commands.DrawRenderer(body.GetRenderer(), body.GetRenderer().sharedMaterial, 0, PixelBody.MaskPass);
        }
    }
}
