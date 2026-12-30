using System.Collections;
using UnityEngine;

/// <summary>
/// Puts your cell out of focus behind your prisoner and the photos. It takes a picture of the room and shows that instead, blurred.
/// </summary>
[RequireComponent(typeof(MeshFilter))]
[RequireComponent(typeof(MeshRenderer))]
public class RoomBlur : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera roomCamera; // Sees everything but him and the menu. Only on for one picture
    [SerializeField] private Renderer[] looseThings; // In front of everything, but part of the room

    private static readonly RectInt Area = new(-291, 6, 200, 116); // Pixels from the middle of the world
    private static readonly int PictureID = Shader.PropertyToID("_Picture");
    private static readonly int AmountID = Shader.PropertyToID("_Amount");

    private RenderTexture picture;
    private Material material;
    private Mesh mesh;
    private float amount;

    void Awake()
    {
        picture = new RenderTexture(Area.width, Area.height, 24, RenderTextureFormat.ARGB32) { filterMode = FilterMode.Point };
        roomCamera.enabled = false;
        roomCamera.targetTexture = picture;
        roomCamera.orthographicSize = Area.height * 0.5f * PixelScale.UnitsPerPixel;
        Vector2 middle = Area.center * PixelScale.UnitsPerPixel;
        roomCamera.transform.position = new Vector3(middle.x, middle.y, -10f);

        CreateMesh();
        material = GetComponent<MeshRenderer>().material;
        material.SetTexture(PictureID, picture);
        SetAmount(0f);
    }

    // The menu can close in the middle of it
    void OnDisable() { SetAmount(0f); }

    void OnDestroy()
    {
        Destroy(mesh);
        Destroy(material);
        roomCamera.targetTexture = null;
        picture.Release();
        Destroy(picture);
    }

    public IEnumerator FadeIn(float time)
    {
        SetAmount(0f);
        roomCamera.Render();
        return Fade(1f, time);
    }

    public IEnumerator FadeOut(float time) { return Fade(0f, time); }

    private IEnumerator Fade(float to, float time)
    {
        float from = amount;
        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            SetAmount(Mathf.SmoothStep(from, to, passed / time));
            yield return null;
        }

        SetAmount(to);
    }

    private void SetAmount(float newAmount)
    {
        amount = newAmount;
        GetComponent<MeshRenderer>().enabled = amount > 0f;
        material.SetFloat(AmountID, amount);
        foreach (Renderer loose in looseThings) loose.enabled = amount == 0f;
    }

    private void CreateMesh()
    {
        Vector3[] corners = new Vector3[4];
        Vector2[] places = new Vector2[4];
        for (int i = 0; i < 4; i++)
        {
            places[i] = new Vector2(i % 2, i / 2);
            corners[i] = (Area.min + Vector2.Scale(places[i], Area.size)) * PixelScale.UnitsPerPixel;
            corners[i] -= transform.position;
        }

        mesh = new Mesh();
        mesh.vertices = corners;
        mesh.uv = places;
        mesh.triangles = new[] { 0, 2, 1, 1, 2, 3 };
        GetComponent<MeshFilter>().sharedMesh = mesh;
    }
}
