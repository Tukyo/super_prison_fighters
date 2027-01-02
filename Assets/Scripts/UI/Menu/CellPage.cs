using System.Collections;
using UnityEngine;

/// <summary>
/// Furnishing your cell by picking a place in it. From there you go closer, to the photos of what can go there.
/// </summary>
public class CellPage : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CellRegistry registry;
    [SerializeField] private MenuConfig config;
    [SerializeField] private CellFurniture furniture;
    [SerializeField] private RoomBlur blur;

    [Header("All Of It")]
    [SerializeField] private MenuPage roomPage;
    [SerializeField] private CellSpot[] spots; // Small ones first, because they can be inside of a bigger one
    [SerializeField] private HandWriting roomBack;

    [Header("Close By")]
    [SerializeField] private CellPart part;

    public event System.Action OnClosed;

    private CellSpot open; // The last one you were close to

    void Awake()
    {
        foreach (CellSpot spot in spots) spot.OnPressed += () => StartCoroutine(GoCloseRoutine(spot));
        roomBack.OnPressed += () => OnClosed?.Invoke();
        roomPage.OnCancelled += () => OnClosed?.Invoke();
        part.OnClosed += () => StartCoroutine(GoBackRoutine());
    }

    void OnEnable()
    {
        open = null;
        part.gameObject.SetActive(false);
        furniture.Show(ProfileManager.Instance.GetCell());
        ShowRoom();
    }

    // Also when something else took over, like the host leaving
    void OnDisable() { furniture.PutBack(); }

    // A place turns up once there's something to put things on
    private void ShowRoom()
    {
        foreach (CellSpot spot in spots)
        {
            bool isPossible = registry.IsPossible(ProfileManager.Instance.GetCell(), spot.GetSlot());
            spot.SetEnabled(isPossible);
            spot.gameObject.SetActive(isPossible);
        }

        roomPage.gameObject.SetActive(true);
        roomPage.Choose(open != null ? open : spots[0]);
    }

    private IEnumerator GoCloseRoutine(CellSpot spot)
    {
        open = spot;
        CellSlot slot = spot.GetSlot();
        roomPage.gameObject.SetActive(false);
        furniture.BringToFront(slot);
        furniture.Show(ProfileManager.Instance.GetCell());
        yield return blur.FadeIn(config.customizeMoveTime);

        part.Open(slot);
    }

    private IEnumerator GoBackRoutine()
    {
        part.gameObject.SetActive(false);
        yield return blur.FadeOut(config.customizeMoveTime);

        furniture.PutBack();
        furniture.Show(ProfileManager.Instance.GetCell());
        ShowRoom();
    }
}
