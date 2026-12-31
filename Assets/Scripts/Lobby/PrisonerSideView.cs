using UnityEngine;

/// <summary>
/// The prisoner in your cell seen from the side, moving with the same animation as in a fight. Sitting is its crouch, with its own settings.
/// </summary>
public class PrisonerSideView : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PixelBody pixelBody;
    [SerializeField] private PlayerPoseController poses;
    [SerializeField] private PlayerPoseConfig poseConfig;
    [SerializeField] private PlayerLookConfig looks;

    private PlayerMoveState move;
    private bool isInitialized;

    // How far a change of pose has come after a while
    public float GetBlend(float time) { return 1f - Mathf.Exp(-poseConfig.blendSpeed * time); }

    // Starts out unseen, because it takes a moment to get into its first pose
    public void Prepare(PrisonerLook look, PlayerState state, float facing)
    {
        gameObject.SetActive(true);
        if (!isInitialized) pixelBody.Initialize(looks);
        isInitialized = true;
        SetLook(look);
        poses.Initialize(looks.shoulderHeight);
        SetVisible(false);

        move = new PlayerMoveState { aim = Vector2.right * facing };
        SetState(state, 0f);
    }

    public void SetVisible(bool isVisible) { pixelBody.GetComponent<MeshRenderer>().enabled = isVisible; }

    public void SetLook(PrisonerLook look) { pixelBody.Dress(look); }
    public void SetLookPartly(PrisonerLook whole, PrisonerLook worn, ShownClothes clothes) { pixelBody.DressPartly(whole, worn, clothes); }

    public void SetGlow(BodySegment[] segments) { pixelBody.SetGlow(segments); }
    public float GetRunPhase() { return poses.GetRunPhase(); }
    public void SetFacing(float facing) { move.aim = Vector2.right * facing; }

    // Pixels per second, negative is to the left
    public void SetState(PlayerState state, float speed)
    {
        move.playerState = state;
        move.velocity = Vector2.right * (speed * PixelScale.UnitsPerPixel);
    }

    void Update()
    {
        move.runPhase += poses.GetPhaseStep(move, move.velocity.x, Time.deltaTime);
        poses.UpdatePose(move, move.aim, 0, null);
    }
}
