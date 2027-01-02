using System.Collections;
using UnityEngine;

/// <summary>
/// One cell of the block: dark while it's empty, and lit with someone in it once a player has it.
/// </summary>
public class LobbyCell : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CellPrisoner prisoner;
    [SerializeField] private CellRegistry registry;
    [SerializeField] private CellFurniture furniture;
    [SerializeField] private ArenaLight lamp;
    [SerializeField] private GameObject lampOn;
    [SerializeField] private GameObject lampOff;
    [SerializeField] private ArenaPiece placard;
    [SerializeField] private PixelText placardText;

    [Header("In The Lobby")]
    [SerializeField] private PrisonerPoseData pose;
    [SerializeField] private int standsAt; // Pixels from the left of the cell

    private const int PlacardMiddle = 36; // Pixels from the left of the cell, where the middle of the door is
    private const int PlacardMargin = 3; // Pixels beside the name
    private const float BodyHeight = 22.5f; // Pixels from the floor to the middle of a body
    private static readonly float[] Flickers = { 0.05f, 0.12f, 0.04f, 0.3f, 0.09f, 0.06f }; // Seconds on, then off, and so on

    private static readonly Color MyColor = new Color32(255, 146, 56, 255);
    private static readonly Color OtherColor = new Color32(240, 226, 190, 255);

    private bool isOccupied;

    public CellPrisoner GetPrisoner() { return prisoner; }

    public void ShowPlayer(PrisonerLook look, CellLook cell, string playerName, bool isMine)
    {
        furniture.Show(cell);
        prisoner.Show(look, pose, false);
        PlacePrisoner(standsAt);
        placard.gameObject.SetActive(true);
        placardText.SetText(playerName);
        FitPlacard();
        placardText.SetColor(isMine ? MyColor : OtherColor);
        if (!isOccupied) LightUp();

        isOccupied = true;
    }

    public void ShowEmpty()
    {
        StopAllCoroutines();
        isOccupied = false;
        furniture.Show(registry.CreateFirstLook());
        prisoner.gameObject.SetActive(false);
        placard.gameObject.SetActive(false);
        SetLamp(false);
    }

    // As wide as the name needs, but never smaller than it was drawn
    private void FitPlacard()
    {
        ArenaPieceData drawn = placard.GetData();
        int width = Mathf.Max(drawn.size.x, placardText.GetWidth() + PlacardMargin * 2);
        Vector3 place = placard.transform.localPosition;
        place.x = (PlacardMiddle - width / 2) * PixelScale.UnitsPerPixel;
        placard.transform.localPosition = place;
        placard.Set(drawn, new Vector2Int(width, drawn.size.y), false);

        Vector3 textPlace = placardText.transform.localPosition;
        textPlace.x = (width + 1) / 2 * PixelScale.UnitsPerPixel;
        placardText.transform.localPosition = textPlace;
    }

    public void PlacePrisoner(int fromLeft)
    {
        Vector2 corner = (Vector2)transform.position / PixelScale.UnitsPerPixel;
        prisoner.SetPlace(corner + new Vector2(fromLeft, BodyHeight));
    }

    public void SetLamp(bool isOn)
    {
        lamp.enabled = isOn;
        lampOn.SetActive(isOn);
        lampOff.SetActive(!isOn);
    }

    public void SetLampStrength(float share) { lamp.SetShare(share); }

    public void LightUp()
    {
        StopAllCoroutines();
        if (isActiveAndEnabled) StartCoroutine(FlickerOn());
        else SetLamp(true);
    }

    // A bad bulb: a few tries before it stays on
    public IEnumerator FlickerOn()
    {
        for (int i = 0; i < Flickers.Length; i++)
        {
            SetLamp(i % 2 == 0);
            yield return new WaitForSeconds(Flickers[i]);
        }

        SetLamp(true);
    }
}
