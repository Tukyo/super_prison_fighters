using Unity.Netcode;
using UnityEngine;

/// <summary>
/// The name above a player. Every machine shows it by itself, and it's gone while he's dead. Dummies have none.
/// </summary>
public class PlayerNameController : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerLookConfig config;
    [SerializeField] private PixelText label; // Off until there's a name to show

    private const float FeetBelow = 22.5f; // Pixels from the body's centre
    private const int LetterHeight = 5; // Pixels
    private const float SinkSpeed = 150f; // Pixels per second, when he crouches or stands up

    private ulong ownerId;
    private bool hasName;
    private string shownName;
    private float shownHeight; // Pixels from his feet to the top of his head

    public void Initialize()
    {
        ownerId = GetComponent<NetworkObject>().OwnerClientId;
        hasName = GetComponent<PlayerDummyController>() == null;
        shownHeight = 0f;
        LobbyPlayer.OnChanged -= ShowName;
        LobbyPlayer.OnChanged += ShowName;
        ShowName();
    }

    public string GetName() { return shownName; }

    void OnDestroy() { LobbyPlayer.OnChanged -= ShowName; }

    // An arena started directly has no lobby, so nobody has picked a name
    private void ShowName()
    {
        shownName = "P" + (ownerId + 1);
        foreach (LobbyPlayer player in LobbyPlayer.All)
        {
            if (player.OwnerClientId == ownerId) shownName = player.GetShownName();
        }

        label.SetText(shownName);
    }

    /// <summary>
    /// The center is where the body is drawn, the height is how tall he is now, in pixels.
    /// </summary>
    public void UpdateName(Vector2 center, float height, bool isAlive)
    {
        bool isShown = hasName && isAlive;
        if (isShown)
        {
            bool isNew = !label.gameObject.activeSelf;
            shownHeight = isNew ? height : Mathf.MoveTowards(shownHeight, height, SinkSpeed * Time.deltaTime);
            Place(center / PixelScale.UnitsPerPixel);
        }

        if (label.gameObject.activeSelf != isShown) label.gameObject.SetActive(isShown);
    }

    // Lands on the same whole pixels as the body, so the two never shake against each other
    private void Place(Vector2 center)
    {
        int feet = Mathf.RoundToInt(center.y - FeetBelow);
        int top = feet + Mathf.RoundToInt(shownHeight) + config.nameGap + LetterHeight;
        label.transform.position = new Vector3(Mathf.RoundToInt(center.x), top, 0f) * PixelScale.UnitsPerPixel;
    }
}
