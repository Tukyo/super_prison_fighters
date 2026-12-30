using System.Collections;
using UnityEngine;

/// <summary>
/// One cell of the block: dark while it's empty, and lit with someone in it once a player has it.
/// </summary>
public class LobbyCell : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private CellPrisoner prisoner;
    [SerializeField] private ArenaLight lamp;
    [SerializeField] private GameObject lampOn;
    [SerializeField] private GameObject lampOff;
    [SerializeField] private GameObject placard;
    [SerializeField] private PixelText placardText;

    [Header("In The Lobby")]
    [SerializeField] private PrisonerPoseData pose;
    [SerializeField] private int standsAt; // Pixels from the left of the cell

    private const float BodyHeight = 22.5f; // Pixels from the floor to the middle of a body
    private static readonly float[] Flickers = { 0.05f, 0.12f, 0.04f, 0.3f, 0.09f, 0.06f }; // Seconds on, then off, and so on

    private static readonly Color MyColor = new Color32(255, 146, 56, 255);
    private static readonly Color OtherColor = new Color32(240, 226, 190, 255);

    private bool isOccupied;

    public CellPrisoner GetPrisoner() { return prisoner; }

    public void ShowPlayer(PrisonerLook look, string playerName, bool isMine)
    {
        prisoner.Show(look, pose, false);
        PlacePrisoner(standsAt);
        placard.SetActive(true);
        placardText.SetText(playerName);
        placardText.SetColor(isMine ? MyColor : OtherColor);
        if (!isOccupied) LightUp();

        isOccupied = true;
    }

    public void ShowEmpty()
    {
        StopAllCoroutines();
        isOccupied = false;
        prisoner.gameObject.SetActive(false);
        placard.SetActive(false);
        SetLamp(false);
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
