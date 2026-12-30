using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// Knows the scene's camera, so nothing else needs a link to it. The camera signs up by itself.
/// </summary>
public class CameraManager : MonoBehaviour
{
    public static CameraManager Instance { get; private set; }

    private CameraController cameraController;
    private Camera mainCamera;
    private PixelPerfectCamera pixelCamera;

    public CameraController GetCameraController() { return cameraController; }
    public Camera GetMainCamera() { return mainCamera; }
    public PixelPerfectCamera GetPixelCamera() { return pixelCamera; }

    void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    void OnDestroy()
    {
        if (Instance == this) Instance = null;
    }

    public void RegisterCamera(CameraController newController)
    {
        cameraController = newController;
        mainCamera = newController.GetComponent<Camera>();
        pixelCamera = newController.GetComponent<PixelPerfectCamera>();
    }
}
