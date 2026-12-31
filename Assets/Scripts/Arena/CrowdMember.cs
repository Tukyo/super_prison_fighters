using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// A prisoner watching from his cell. Everyone's crowd is their own, because it's only for show.
/// </summary>
[RequireComponent(typeof(PrisonerView))]
public class CrowdMember : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerLookConfig looks;
    [SerializeField] private PrisonerPoseData pose; // What he does most of the time
    [SerializeField] private PrisonerPoseData excitedPose; // When someone dies. None if he doesn't care

    public static readonly List<CrowdMember> All = new();

    private PrisonerView view;
    private float calmsDownAt;
    private float startsAt = float.MaxValue;

    void Start()
    {
        All.Add(this);
        view = GetComponent<PrisonerView>();
        PrisonerLook look = PrisonerLook.CreateRandom(looks);
        look.colors[(int)LookColor.Jumpsuit] = looks.crowdJumpsuitColors[Random.Range(0, looks.crowdJumpsuitColors.Length)];
        view.Show(look, pose);
        PlayerController.OnAnyoneDied += GetExcited;
    }

    void OnDestroy()
    {
        All.Remove(this);
        PlayerController.OnAnyoneDied -= GetExcited;
    }

    private void GetExcited()
    {
        if (excitedPose == null || Random.value < 0.25f) return;

        startsAt = Time.time + Random.Range(0.05f, 0.6f);
        calmsDownAt = startsAt + Random.Range(1.5f, 4f);
    }

    void Update()
    {
        if (excitedPose == null) return;

        PrisonerPoseData wanted = Time.time >= startsAt && Time.time < calmsDownAt ? excitedPose : pose;
        if (view.GetPose() != wanted) view.SetPose(wanted);
    }
}
