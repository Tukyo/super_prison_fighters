using System.Collections.Generic;
using UnityEngine;

// Segments that move as one bone, and how it hangs on to the bone before it
public readonly struct BoneData
{
    public readonly BodySegment[] segments; // The first one carries the joint
    public readonly int parent; // -1 for the torso
    public readonly Vector2 joint; // On the canvas
    public readonly float least; // Degrees it can turn from how it was drawn
    public readonly float most;

    public BoneData(int newParent, Vector2 newJoint, float newLeast, float newMost, params BodySegment[] newSegments)
    {
        segments = newSegments;
        parent = newParent;
        joint = newJoint;
        least = newLeast;
        most = newMost;
    }
}

// Where one bone is: units from the ragdoll's middle, and degrees turned since it went limp
public struct BoneState
{
    public Vector2 position;
    public float angle;
}

/// <summary>
/// The physics of a limp body, or of any part of one. It only exists on the server, which tells everyone else where the bones are.
/// </summary>
public class RagdollBones
{
    public static readonly BoneData[] Data =
    {
        new(-1, Vector2.zero, 0f, 0f, BodySegment.Torso),
        new(0, new Vector2(12.8f, 37.8f), -40f, 45f, BodySegment.Neck, BodySegment.Head),
        new(0, new Vector2(12.4f, 35.4f), -150f, 130f, BodySegment.Upper_Arm_Front),
        new(2, new Vector2(16.2f, 30.2f), -72f, 60f, BodySegment.Forearm_Front, BodySegment.Hand_Front),
        new(0, new Vector2(14.8f, 35.6f), -150f, 130f, BodySegment.Upper_Arm_Back),
        new(4, new Vector2(19.4f, 32.3f), -50f, 80f, BodySegment.Forearm_Back, BodySegment.Hand_Back),
        new(0, new Vector2(13.9f, 23.5f), -45f, 110f, BodySegment.Thigh_Front),
        new(6, new Vector2(16.6f, 15.2f), -115f, 22f, BodySegment.Shin_Front, BodySegment.Foot_Front),
        new(0, new Vector2(11.8f, 23.5f), -45f, 110f, BodySegment.Thigh_Back),
        new(8, new Vector2(10.4f, 14.8f), -115f, 8f, BodySegment.Shin_Back, BodySegment.Foot_Back)
    };

    private const float MassPerPixel = 0.02f;
    private const int FirstLegBone = 6;
    private const float SmallestMass = 0.15f; // A tiny bone on a heavy one makes joints shake

    private readonly Rigidbody2D[] bones = new Rigidbody2D[Data.Length];
    private readonly PolygonCollider2D[] shapes = new PolygonCollider2D[Data.Length];
    private readonly Vector2[] starts = new Vector2[Data.Length]; // The middle of each bone in the pose it went limp in
    private readonly GameObject holder; // Not under the piece, which follows the bones and would drag them along
    private readonly PixelPose startPose;
    private readonly PhysicsMaterial2D material;

    private readonly Vector2[] restPositions = new Vector2[Data.Length];
    private readonly float[] restAngles = new float[Data.Length];
    private float restTime;
    private float awakeTime;
    private float stiffTime; // Seconds left

    public bool IsResting { get; private set; }
    private Rigidbody2D skewered; // The bone a bullet went through
    private Vector2 skewerWay;
    private float skewerSpeed;
    private float skewerLeft; // Units it can still fly

    public static int GetMask(BoneData data)
    {
        int mask = 0;
        foreach (BodySegment segment in data.segments) mask |= 1 << (int)segment;
        return mask;
    }

    /// <summary>
    /// Middles are where each bone's pixels average out, in units from the middle of the body.
    /// </summary>
    public RagdollBones(int layer, PixelBody body, PixelPose pose, Vector2[] middles, Vector2 bodyCenter, GoreConfig config, PhysicsMaterial2D newMaterial)
    {
        startPose = pose;
        material = newMaterial;
        holder = new GameObject("Ragdoll");

        for (int i = 0; i < Data.Length; i++)
        {
            starts[i] = middles[i];
            if (body.CountShownIn(GetMask(Data[i])) == 0) continue;

            GameObject bone = new($"Bone_{Data[i].segments[0]}") { layer = layer };
            bone.transform.SetParent(holder.transform);
            bone.transform.position = bodyCenter + middles[i];

            bones[i] = bone.AddComponent<Rigidbody2D>();
            bones[i].gravityScale = config.matter.gravity / -Physics2D.gravity.y;
            bones[i].angularDamping = config.limpDamping;
            bones[i].collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            shapes[i] = bone.AddComponent<PolygonCollider2D>();
            shapes[i].sharedMaterial = material;
        }

        UpdateShapes(body);
        for (int i = 0; i < Data.Length; i++) ConnectJoint(i);
        Wake();
    }

    public void Remove() { Object.Destroy(holder); }

    private void ConnectJoint(int index)
    {
        BoneData data = Data[index];
        if (data.parent < 0 || bones[index] == null || bones[data.parent] == null) return;

        HingeJoint2D joint = bones[index].gameObject.AddComponent<HingeJoint2D>();
        joint.connectedBody = bones[data.parent];
        joint.autoConfigureConnectedAnchor = false;
        Vector2 point = PixelBody.GetDrawnPoint(data.segments[0], data.joint, startPose);
        joint.anchor = point - starts[index];
        joint.connectedAnchor = PixelBody.GetDrawnPoint(Data[data.parent].segments[0], data.joint, startPose) - starts[data.parent];

        // Unity counts the angle from how the two start out, and clockwise
        float bent = Mathf.DeltaAngle(startPose.GetAngle(Data[data.parent].segments[0]), startPose.GetAngle(data.segments[0]));
        float least = Mathf.Min(data.least - bent, 0f) * startPose.facing;
        float most = Mathf.Max(data.most - bent, 0f) * startPose.facing;
        joint.limits = new JointAngleLimits2D { min = Mathf.Min(-least, -most), max = Mathf.Max(-least, -most) };
        joint.useLimits = true;
    }

    // After it lost pixels: bones shrink, and those with nothing left are gone
    public void UpdateShapes(PixelBody body)
    {
        for (int i = 0; i < Data.Length; i++)
        {
            if (bones[i] == null) continue;

            int mask = GetMask(Data[i]);
            int count = body.CountShownIn(mask);
            if (count == 0)
            {
                Object.Destroy(bones[i].gameObject);
                bones[i] = null;
                continue;
            }

            shapes[i].SetPath(0, body.GetOutline(startPose, starts[i], mask));
            bones[i].mass = Mathf.Max(SmallestMass, count * MassPerPixel);
        }
    }

    public void Throw(Vector2 velocity, FloatRange spin)
    {
        foreach (Rigidbody2D bone in bones)
        {
            if (bone == null) continue;

            bone.linearVelocity = velocity;
            bone.angularVelocity = spin.GetRandom();
        }
    }

    /// <summary>
    /// Tips the whole body over its feet. Below 0 is to the left.
    /// </summary>
    public void Topple(float speed, float newStiffTime)
    {
        stiffTime = newStiffTime;
        float lowest = float.MaxValue;
        float highest = float.MinValue;
        foreach (Rigidbody2D bone in bones)
        {
            if (bone == null) continue;

            lowest = Mathf.Min(lowest, bone.position.y);
            highest = Mathf.Max(highest, bone.position.y);
        }

        float height = Mathf.Max(0.3f, highest - lowest); // Someone who was crouched or lying doesn't spin like mad
        foreach (Rigidbody2D bone in bones)
        {
            if (bone == null) continue;

            bone.linearVelocity += Vector2.right * (speed * (bone.position.y - lowest) / height);
            bone.angularVelocity -= speed / height * Mathf.Rad2Deg;
        }
    }

    // His legs straighten out toward how they were drawn, which is standing
    public void HoldStraight(float deltaTime, GoreConfig config)
    {
        if (stiffTime <= 0f) return;

        stiffTime -= deltaTime;
        for (int i = FirstLegBone; i < Data.Length; i++)
        {
            Rigidbody2D bone = bones[i];
            Rigidbody2D parent = bones[Data[i].parent];
            if (bone == null || parent == null) continue;

            float drawn = Mathf.DeltaAngle(startPose.GetAngle(Data[Data[i].parent].segments[0]), startPose.GetAngle(Data[i].segments[0])) * startPose.facing;
            float bend = Mathf.DeltaAngle(parent.rotation, bone.rotation) + drawn;
            float push = -bend * config.stiffness * deltaTime;
            bone.angularVelocity += push;
            parent.angularVelocity -= push * bone.inertia / parent.inertia;
        }
    }

    #region SKEWERED
    public void Skewer(BodySegment segment, Vector2 way, SkewerSettings settings)
    {
        skewered = bones[GetBone(segment)];
        for (int i = 0; i < bones.Length && skewered == null; i++) skewered = bones[i];
        if (skewered == null) return;

        Wake();
        stiffTime = 0f;
        skewerWay = way;
        skewerSpeed = settings.speed;
        skewerLeft = settings.reach;
    }

    // Until it hits a wall. That bone stays there, and the rest hangs off it
    public void FlySkewered(LayerMask walls)
    {
        if (skewered == null || skewerLeft <= 0f) return;

        const float depth = 0.12f; // Units between it and the wall

        float step = skewerSpeed * Time.fixedDeltaTime;
        skewerLeft -= step;
        RaycastHit2D wall = Physics2D.Raycast(skewered.position, skewerWay, step + depth, walls);
        if (wall.collider != null)
        {
            skewered.position = wall.point - skewerWay * depth;
            skewered.linearVelocity = Vector2.zero;
            skewered.angularVelocity = 0f;
            skewered.bodyType = RigidbodyType2D.Static;
            skewerLeft = 0f;
            return;
        }

        foreach (Rigidbody2D bone in bones)
        {
            if (bone != null) bone.linearVelocity = Vector2.Lerp(bone.linearVelocity, skewerWay * skewerSpeed, bone == skewered ? 1f : 0.5f);
        }
    }
    #endregion

    // All of it at once, on top of how it moves already
    public void Fling(Vector2 velocity, FloatRange spin)
    {
        Wake();
        foreach (Rigidbody2D bone in bones)
        {
            if (bone == null) continue;

            bone.linearVelocity += velocity;
            bone.angularVelocity += spin.GetRandom();
        }
    }

    public void Push(BodySegment segment, Vector2 point, Vector2 velocity)
    {
        Wake();
        Rigidbody2D bone = bones[GetBone(segment)];
        if (bone != null) bone.AddForceAtPosition(velocity * bone.mass, point, ForceMode2D.Impulse);
    }

    public Vector2 GetVelocity(BodySegment segment)
    {
        Rigidbody2D bone = bones[GetBone(segment)];
        return bone == null ? Vector2.zero : bone.linearVelocity;
    }

    public static int GetBone(BodySegment segment)
    {
        for (int i = 0; i < Data.Length; i++)
        {
            if (System.Array.IndexOf(Data[i].segments, segment) >= 0) return i;
        }

        return 0;
    }

    public bool TryGetWorld(int index, out Vector2 position, out float angle)
    {
        bool isThere = bones[index] != null;
        position = isThere ? bones[index].position : Vector2.zero;
        angle = isThere ? bones[index].rotation : 0f;
        return isThere;
    }

    #region REST
    /// <summary>
    /// Something that only wobbles in place never falls asleep by itself. Once nothing has gone anywhere for a while, it locks.
    /// </summary>
    public void UpdateRest(float deltaTime, GoreConfig config)
    {
        if (IsResting) return;

        restTime += deltaTime;
        awakeTime += deltaTime;

        // Something wedged in a corner can shake forever, so the longer it goes on, the less still it has to be
        float patience = 1f + awakeTime * config.restImpatience;
        if (HasWandered(config.restPixels * patience * PixelScale.UnitsPerPixel, config.restDegrees * patience)) MarkPlace();
        if (restTime < config.restDelay) return;

        IsResting = true;
        SetSimulated(false);
    }

    private bool HasWandered(float distance, float degrees)
    {
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == null) continue;
            if ((bones[i].position - restPositions[i]).magnitude > distance) return true;
            if (Mathf.Abs(Mathf.DeltaAngle(bones[i].rotation, restAngles[i])) > degrees) return true;
        }

        return false;
    }

    private void MarkPlace()
    {
        restTime = 0f;
        for (int i = 0; i < bones.Length; i++)
        {
            if (bones[i] == null) continue;

            restPositions[i] = bones[i].position;
            restAngles[i] = bones[i].rotation;
        }
    }

    public void Wake()
    {
        IsResting = false;
        awakeTime = 0f;
        SetSimulated(true);
        MarkPlace();
    }

    private void SetSimulated(bool isSimulated)
    {
        foreach (Rigidbody2D bone in bones)
        {
            if (bone != null) bone.simulated = isSimulated;
        }
    }
    #endregion
}
