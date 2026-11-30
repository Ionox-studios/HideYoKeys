using System;
using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(ConfigurableJoint))]

public class ItemMotion : MonoBehaviour
{
    private const string InvisibleBoundaryTag = "InvisibleBoundary";
    private const string BoundaryFeedbackTag = "BoundaryFeedback";
    private const float RoomEntryClearance = 0.05f;
    private const float RoomEntryViewportStep = 0.1f;
    private const int RoomEntrySearchRings = 3;

    // controls movement of this one item
    [Header("Camera stuff")]
    [SerializeField] private Camera viewCamera;
    //align the whole root with the camera we are roating the obvject paralllel and same with the sprite render
    [SerializeField] private bool alignWithCameraOnStart  = true;
    [SerializeField] private AudioClip dropImpactClip;

    private Rigidbody rb;
    private Rigidbody grabBody;
    private ConfigurableJoint grabJoint;
    private Vector3 grabOffset;
    private Vector3 grabTarget;
    private double nextImpactTime;
    private double nextBoundaryFeedbackTime;
    private bool awaitingDropImpact;

    public bool IsHeld { get; private set; }
    /// <summary>Reports a qualifying collision with its impact speed and world position.</summary>
    public event Action<float, Vector3> Impacted;

    public Vector3 PhysicalGrabWorldPosition => rb.position + rb.rotation * grabOffset;
    public Vector3 RenderedGrabWorldPosition => transform.position + transform.rotation * grabOffset;
    public Vector3 GrabWorldPosition => IsHeld
    ? grabTarget
    : PhysicalGrabWorldPosition;
    void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (viewCamera == null)
        {
            viewCamera = Camera.main;
        }
        if (alignWithCameraOnStart)
        {
            rb.rotation = viewCamera.transform.rotation;
        }
        rb.isKinematic = false;
        rb.useGravity= true;
        rb.constraints = RigidbodyConstraints.None;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        //Joint setup it's atatached to the world but position is free
        //lock rotation outside the camera facing plane
        ConfigurableJoint planeJoint = GetComponent<ConfigurableJoint>();
        planeJoint.connectedBody = null;
        planeJoint.configuredInWorldSpace = false;
        planeJoint.swapBodies = false;
        planeJoint.axis = Quaternion.Inverse(rb.rotation) * viewCamera.transform.forward;
        planeJoint.secondaryAxis = Quaternion.Inverse(rb.rotation) * viewCamera.transform.up;
        SetLinearMotion(planeJoint,ConfigurableJointMotion.Free);
        planeJoint.angularXMotion = ConfigurableJointMotion.Free;
        planeJoint.angularYMotion = ConfigurableJointMotion.Locked;
        planeJoint.angularZMotion = ConfigurableJointMotion.Locked;

        planeJoint.xDrive = planeJoint.yDrive = planeJoint.zDrive = new JointDrive();
        planeJoint.angularXDrive = planeJoint.angularYZDrive = planeJoint.slerpDrive = new JointDrive();
        //new object anchor don't parenet this under the item it holdng
        GameObject anchor = new GameObject(name+"GrabAnchor");
        grabBody = anchor.AddComponent<Rigidbody>();
        grabBody.isKinematic = true;
        grabBody.useGravity = false;
        

    }

    // Update is called once per frame
  public void BeginGrab(Vector3 worldGrabPoint)
    {
        if (!isActiveAndEnabled || IsHeld) return;
        
        grabOffset = Quaternion.Inverse(rb.rotation) * (worldGrabPoint - rb.position);
        grabTarget = worldGrabPoint;
        grabBody.position = worldGrabPoint;
        // Hold just the clicked point. All angular freedom here is deliberate:
        // the permanent plane joint already controls the allowed rotation axis.

       
        grabJoint = gameObject.AddComponent<ConfigurableJoint>();
        grabJoint.autoConfigureConnectedAnchor = false;
        grabJoint.anchor = grabOffset;
        grabJoint.connectedBody = grabBody;
        grabJoint.connectedAnchor = Vector3.zero;
        SetLinearMotion(grabJoint, ConfigurableJointMotion.Locked);
        grabJoint.angularXMotion = ConfigurableJointMotion.Free;
        grabJoint.angularYMotion = ConfigurableJointMotion.Free;
        grabJoint.angularZMotion = ConfigurableJointMotion.Free;
        IsHeld = true;
        awaitingDropImpact = false;
        rb.WakeUp();

    }

    public void SetGrabTarget(Vector3 worldTarget)
    {
        if (!IsHeld) return;
        grabTarget = worldTarget;
    }

    private void FixedUpdate()
    {
        if (IsHeld)
        {
            grabBody.MovePosition(grabTarget);
        }
        else if (awaitingDropImpact && rb.IsSleeping())
        {
            awaitingDropImpact = false;
        }
    }
    public void EndGrab()
    {
        if (!IsHeld) return;
        IsHeld = false;
        awaitingDropImpact = true;

        //free it immediate destoy itself if end of frame
        if(grabJoint != null)
        {
            SetLinearMotion(grabJoint, ConfigurableJointMotion.Free);
            Destroy(grabJoint);
            grabJoint = null;
        }
        rb.WakeUp();
    }

    private void OnCollisionEnter(Collision collision) => ReportImpact(collision, isNewContact: true);
    private void OnCollisionStay(Collision collision) => ReportImpact(collision, isNewContact: false);

    private void ReportImpact(Collision collision, bool isNewContact)
    {
        if (!isActiveAndEnabled || collision.contactCount == 0)
            return;

        Collider otherCollider = collision.collider;
        bool givesBoundaryFeedback = otherCollider.CompareTag(BoundaryFeedbackTag);
        bool hitBoundary = givesBoundaryFeedback || IsInvisibleBoundary(otherCollider.transform);
        if (hitBoundary && (!givesBoundaryFeedback || !isNewContact))
            return;

        double now = Time.fixedTimeAsDouble;
        if (now < (hitBoundary ? nextBoundaryFeedbackTime : nextImpactTime))
            return;

        float impactSpeed = 0f;
        Vector3 impactPosition = collision.GetContact(0).point;
        Vector3 relativeVelocity = collision.relativeVelocity;
        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            float speed = Mathf.Abs(Vector3.Dot(relativeVelocity, contact.normal));
            if (speed > impactSpeed)
            {
                impactSpeed = speed;
                impactPosition = contact.point;
            }
        }

        SoundMeter meter = SoundMeter.Active;
        float minimumSpeed = meter != null ? meter.minimumImpactSpeed : SoundMeter.DefaultMinimumImpactSpeed;
        if (impactSpeed <= 0f || impactSpeed < minimumSpeed)
            return;

        float cooldown = meter != null ? meter.impactCooldownSeconds : SoundMeter.DefaultImpactCooldownSeconds;
        if (hitBoundary)
        {
            nextBoundaryFeedbackTime = now + Mathf.Max(0f, cooldown);
            meter?.PlayBoundaryFeedback(impactPosition);
            return;
        }

        nextImpactTime = now + Mathf.Max(0f, cooldown);
        bool isDropImpact = awaitingDropImpact;
        awaitingDropImpact = false;
        if (meter != null)
        {
            Rigidbody otherBody = collision.rigidbody;
            bool involvesHeldItem = IsHeld || (otherBody != null
                && otherBody.TryGetComponent(out ItemMotion otherItem) && otherItem.IsHeld);
            meter.RecordImpact(impactSpeed, impactPosition, involvesHeldItem, IsHeld, isDropImpact, dropImpactClip);
        }
        Impacted?.Invoke(impactSpeed, impactPosition);
    }

    private static bool IsInvisibleBoundary(Transform colliderTransform)
    {
        for (Transform current = colliderTransform; current != null; current = current.parent)
        {
            if (current.CompareTag(InvisibleBoundaryTag))
                return true;
        }

        return false;
    }

    private void SetLinearMotion(ConfigurableJoint joint, ConfigurableJointMotion motion)
    {
        joint.xMotion = joint.yMotion = joint.zMotion = motion;

    }
    private void OnDisable()
    {
        EndGrab();
        awaitingDropImpact = false;
    }
    private void OnDestroy()
    {
        if (grabBody != null)
        {
            Destroy(grabBody.gameObject);
        }
    }
    internal bool TryCarryToRoom(Camera camera, Vector3 cameraDelta)
    {
        if (!IsHeld) return false;

        Physics.SyncTransforms();
        Vector3 grabPoint = PhysicalGrabWorldPosition;
        Bounds bounds = new Bounds(grabPoint, Vector3.zero);
        foreach (Collider shape in GetComponentsInChildren<Collider>())
        {
            if (shape.enabled && !shape.isTrigger && shape.attachedRigidbody == rb)
                bounds.Encapsulate(shape.bounds);
        }

        // Use the item's full bounds so the clicked point cannot fit through a
        // gap that's too small for the item itself.
        PhysicsScene physicsScene = gameObject.scene.GetPhysicsScene();
        Collider[] hits = new Collider[16];
        float liftStep = Mathf.Max(0.5f, bounds.extents.y);
        for (int lift = 0; lift <= 2; lift++)
        {
            Vector3 planePoint = grabPoint + Vector3.up * (RoomEntryClearance + lift * liftStep);
            Plane plane = new Plane(Vector3.up, planePoint);
            for (int ring = 0; ring <= RoomEntrySearchRings; ring++)
            {
                for (int y = -ring; y <= ring; y++)
                {
                    for (int x = -ring; x <= ring; x++)
                    {
                        if (Mathf.Max(Mathf.Abs(x), Mathf.Abs(y)) != ring)
                            continue;

                        Ray ray = camera.ViewportPointToRay(new Vector3(
                            0.5f + x * RoomEntryViewportStep, 0.5f + y * RoomEntryViewportStep));
                        if (!plane.Raycast(ray, out float distance))
                            continue;

                        // The camera hasn't moved yet, so translate its projected
                        // point by the same offset as the destination viewpoint.
                        Vector3 destination = ray.GetPoint(distance) + cameraDelta;
                        Vector3 delta = destination - grabPoint;
                        if (!IsRoomEntryClear(physicsScene, bounds.center + delta, bounds.extents, ref hits))
                            continue;

                        rb.position += delta;
                        rb.linearVelocity = Vector3.zero;
                        rb.angularVelocity = Vector3.zero;
                        grabTarget = destination;
                        grabBody.position = destination;
                        return true;
                    }
                }
            }
        }

        return false;
    }

    private bool IsRoomEntryClear(PhysicsScene physicsScene, Vector3 center, Vector3 extents, ref Collider[] hits)
    {
        extents += Vector3.one * RoomEntryClearance;
        int count = physicsScene.OverlapBox(center, extents, hits, Quaternion.identity, ~0,
            QueryTriggerInteraction.Ignore);
        while (count == hits.Length)
        {
            Array.Resize(ref hits, hits.Length * 2);
            count = physicsScene.OverlapBox(center, extents, hits, Quaternion.identity, ~0,
                QueryTriggerInteraction.Ignore);
        }

        for (int i = 0; i < count; i++)
        {
            if (hits[i].attachedRigidbody != rb)
                return false;
        }

        return true;
    }
}
