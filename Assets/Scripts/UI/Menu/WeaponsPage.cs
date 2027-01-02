using UnityEngine;

// One kind of weapon. It only shows up once there is something on it
[System.Serializable]
public struct WeaponShelf
{
    public string word; // To get there
    public WeaponID[] weapons;
    public bool isLying; // Three next to each other on up to three boards, for guns. Everything else stands on one
}

/// <summary>
/// Your weapons on shelves, painted like yours, with one shelf for each kind. Picking one goes closer, to its parts.
/// A new weapon only has to be added to a shelf.
/// </summary>
public class WeaponsPage : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private WeaponRegistry weapons;

    [Header("The Shelves")]
    [SerializeField] private WeaponShelf[] shelves;
    [SerializeField] private MenuPage shelfPage;
    [SerializeField] private HandWriting[] words; // One for each shelf
    [SerializeField] private WeaponStand[] stands; // As many as the fullest shelf needs
    [SerializeField] private GameObject standingBoard;
    [SerializeField] private GameObject[] lyingBoards; // From the top down
    [SerializeField] private HandWriting shelfBack;

    [Header("Close By")]
    [SerializeField] private WeaponPart part;
    [SerializeField] private MenuPage partPage;
    [SerializeField] private HandWriting partBack;

    public event System.Action OnClosed;

    private const float OpenStrength = 1f; // Of the chalk, for the shelf you're at
    private const float OtherStrength = 0.5f;
    private const int StandingWidth = 15; // Pixels
    private const int LyingWidth = 31;
    private const int LyingStep = 32; // To the next one
    private const int LyingInRow = 3;
    private const int LyingHeight = 18; // From one board to the next
    // Pixels from the middle of the world, where the first one's bottom left corner is
    private static readonly Vector2Int StandingPlace = new(-233, 42);
    private static readonly Vector2Int LyingPlace = new(-204, 72);

    private int shelf;
    private int open; // The last one you were close to

    void Awake()
    {
        for (int i = 0; i < stands.Length; i++)
        {
            int number = i;
            stands[i].OnPressed += () => GoClose(number);
        }

        for (int i = 0; i < words.Length; i++)
        {
            int number = i;
            words[i].OnPressed += () => ShowShelf(number);
        }

        shelfBack.OnPressed += () => OnClosed?.Invoke();
        shelfPage.OnCancelled += () => OnClosed?.Invoke();
        partBack.OnPressed += GoBack;
        partPage.OnCancelled += GoBack;
    }

    void OnEnable()
    {
        part.gameObject.SetActive(false);
        shelfPage.gameObject.SetActive(true);
        ShowWords();
        ShowShelf(shelf);
        shelfPage.Choose(stands[0]);
    }

    // Nobody holds them here, so they look like on the floor
    private ItemLookData GetLook(WeaponID id)
    {
        WeaponLookData look = weapons.Get(id).look;
        return look.floorLook != null ? look.floorLook : look;
    }

    private void ShowWords()
    {
        for (int i = 0; i < words.Length; i++)
        {
            bool isUsed = shelves[i].weapons.Length > 0;
            words[i].SetEnabled(isUsed);
            words[i].SetText(isUsed ? shelves[i].word : "");
        }
    }

    private void ShowShelf(int number)
    {
        shelf = number;
        WeaponShelf shown = shelves[shelf];
        for (int i = 0; i < words.Length; i++) words[i].SetStrength(i == shelf ? OpenStrength : OtherStrength);

        standingBoard.SetActive(!shown.isLying);
        int rows = Mathf.CeilToInt(shown.weapons.Length / (float)LyingInRow);
        for (int i = 0; i < lyingBoards.Length; i++) lyingBoards[i].SetActive(shown.isLying && i < rows);

        for (int i = 0; i < stands.Length; i++)
        {
            bool isUsed = i < shown.weapons.Length;
            stands[i].SetEnabled(isUsed);
            stands[i].gameObject.SetActive(isUsed);
            if (!isUsed) continue;

            Vector2Int place = shown.isLying ? LyingPlace + new Vector2Int(i % LyingInRow * LyingStep, -(i / LyingInRow) * LyingHeight) : StandingPlace + new Vector2Int(i * StandingWidth, 0);
            stands[i].transform.position = (Vector2)place * PixelScale.UnitsPerPixel;
            stands[i].Show(GetLook(shown.weapons[i]), ProfileManager.Instance.GetWeaponPaint(shown.weapons[i]), shown.isLying ? LyingWidth : StandingWidth);
        }
    }

    private void GoClose(int number)
    {
        open = number;
        WeaponID id = shelves[shelf].weapons[number];
        shelfPage.gameObject.SetActive(false);
        part.Open(id, GetLook(id));
    }

    private void GoBack()
    {
        part.gameObject.SetActive(false);
        shelfPage.gameObject.SetActive(true);
        ShowWords();
        ShowShelf(shelf);
        shelfPage.Choose(stands[open]);
    }
}
