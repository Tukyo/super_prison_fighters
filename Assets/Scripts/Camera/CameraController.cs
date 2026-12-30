using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Everything the camera does. Reach it through CameraManager.
/// </summary>
[RequireComponent(typeof(Camera))]
[RequireComponent(typeof(PixelPerfectCamera))]
public class CameraController : MonoBehaviour
{
    private const int Width = 960; // Pixels you see without zooming in
    private const int Height = 540;

    private Camera view;
    private PixelPerfectCamera pixelCamera;
    private Vector3 place; // Where it is without shaking
    private float shakeSize; // Pixels, 0 when it's still
    private float shakeTime;
    private float shakenAt;
    private float shownZoom = 1f;

    void Start()
    {
        place = transform.position;
        view = GetComponent<Camera>();
        pixelCamera = GetComponent<PixelPerfectCamera>();
        CameraManager.Instance.RegisterCamera(this);
    }

    void FixedUpdate()
    {
        if (shakeSize == 0f) return;

        int size = Mathf.FloorToInt(shakeSize * Mathf.Exp((shakenAt - Time.time) / shakeTime));
        if (size == 0) shakeSize = 0f;

        Vector3 offset = new(Random.Range(-size, size + 1), Random.Range(-size, size + 1), 0f);
        transform.position = place + offset * PixelScale.UnitsPerPixel;
    }

    /// <summary>
    /// Cuts to another spot. The center is in pixels from the middle of the world, and pixels only stay square when the
    /// screen divides evenly: 2, 4, 6, 7.5 or 10.
    /// </summary>
    public void SetView(Vector2 center, float zoom)
    {
        shownZoom = zoom;
        Place(center);
        pixelCamera.enabled = true;
        pixelCamera.refResolutionX = Mathf.FloorToInt(Width / zoom / 2f) * 2; // It only works with even sizes
        pixelCamera.refResolutionY = Mathf.FloorToInt(Height / zoom / 2f) * 2;
    }

    /// <summary>
    /// For between two views, every frame. Any zoom works, but pixels are only square again after SetView.
    /// </summary>
    public void SetViewBetween(Vector2 center, float zoom)
    {
        Place(center);
        pixelCamera.enabled = false;
        view.orthographicSize = Height * 0.5f / zoom * PixelScale.UnitsPerPixel;
    }

    public IEnumerator MoveView(Vector2 center, float zoom, float time)
    {
        Vector2 from = (Vector2)place / PixelScale.UnitsPerPixel;
        float fromZoom = shownZoom;
        for (float passed = 0f; passed < time; passed += Time.deltaTime)
        {
            float share = Mathf.SmoothStep(0f, 1f, passed / time);
            SetViewBetween(Vector2.Lerp(from, center, share), Mathf.Lerp(fromZoom, zoom, share));
            yield return null;
        }

        SetView(center, zoom);
    }

    private void Place(Vector2 center)
    {
        shakeSize = 0f;
        place = new Vector3(center.x * PixelScale.UnitsPerPixel, center.y * PixelScale.UnitsPerPixel, place.z);
        transform.position = place;
    }

    // The picture is centred on screen at a whole-number zoom, so this stays right when there are black borders
    public Vector2 GetWorldPoint(Vector2 onScreen)
    {
        Vector2 fromCenter = onScreen - new Vector2(Screen.width, Screen.height) * 0.5f;
        return (Vector2)transform.position + fromCenter / (pixelCamera.pixelRatio * pixelCamera.assetsPPU);
    }

    // -1 is the left edge of the screen, 1 the right one
    public float GetSide(float x) { return (x - place.x) / (Width * 0.5f / shownZoom * PixelScale.UnitsPerPixel); }

    // The size is in pixels. After the time, about a third of it is left
    public void Shake(int size, float time)
    {
        shakeSize = size;
        shakeTime = time;
        shakenAt = Time.time;
    }
}
