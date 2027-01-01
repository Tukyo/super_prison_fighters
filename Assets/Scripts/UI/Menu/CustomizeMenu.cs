using System.Collections;
using UnityEngine;

/// <summary>
/// What Customize opens with: four big photos, one for each thing you can change. The room is blurred, and he's out of the way.
/// </summary>
public class CustomizeMenu : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerLookConfig looks;
    [SerializeField] private PixelBodyData skin;
    [SerializeField] private MenuConfig config;
    [SerializeField] private CellPrisoner prisoner;
    [SerializeField] private RoomBlur blur;

    [Header("The Photos")]
    [SerializeField] private MenuPage cardsPage;
    [SerializeField] private CustomizeCard lookCard; // Shows him the way he looks now
    [SerializeField] private CustomizeCard weaponsCard;
    [SerializeField] private HandWriting back;
    [SerializeField] private WeaponsPage weaponsPage;

    [Header("Camera")]
    // The same as for his look, so it doesn't move in between
    [SerializeField] private Vector2 view;
    [SerializeField] private float zoom = 7.5f;

    public event System.Action OnClosed;
    public event System.Action OnLookChosen;

    private static readonly Vector2Int PictureCorner = new(2, 26); // On the body's canvas

    private PrisonerPortrait portrait;
    private CustomizeCard chosen; // The last one he went to

    void Awake()
    {
        lookCard.OnPressed += () => StartCoroutine(LeaveRoutine(lookCard, OnLookChosen));
        weaponsCard.OnPressed += ShowWeapons;
        back.OnPressed += Close;
        cardsPage.OnCancelled += Close;
        weaponsPage.OnClosed += ShowCards;
    }

    void OnEnable()
    {
        cardsPage.gameObject.SetActive(false);
        weaponsPage.gameObject.SetActive(false);
        StartCoroutine(ArriveRoutine());
    }

    private IEnumerator ArriveRoutine()
    {
        prisoner.gameObject.SetActive(false);
        StartCoroutine(CameraManager.Instance.GetCameraController().MoveView(view, zoom, config.customizeMoveTime));
        yield return blur.FadeIn(config.customizeMoveTime);
        ShowCards();
    }

    private void Close() { StartCoroutine(LeaveRoutine(null, OnClosed)); }

    private IEnumerator LeaveRoutine(CustomizeCard to, System.Action next)
    {
        chosen = to;
        cardsPage.gameObject.SetActive(false);
        prisoner.gameObject.SetActive(true);
        yield return blur.FadeOut(config.customizeMoveTime);
        next?.Invoke();
    }

    private void ShowWeapons()
    {
        chosen = weaponsCard;
        cardsPage.gameObject.SetActive(false);
        weaponsPage.gameObject.SetActive(true);
    }

    private void ShowCards()
    {
        weaponsPage.gameObject.SetActive(false);
        portrait ??= new PrisonerPortrait(looks, skin);
        PrisonerLook look = ProfileManager.Instance.GetLook();
        portrait.Paint(look, look, ShownClothes.All, PictureCorner, CustomizeCard.PictureSize, lookCard.GetPicture());
        cardsPage.gameObject.SetActive(true);
        if (chosen != null) cardsPage.Choose(chosen);
    }
}
