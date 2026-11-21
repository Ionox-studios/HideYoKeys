using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(ConfigurableJoint))]
public class ItemMotion : MonoBehaviour
{
    [SerializeField] private Camera viewCamera;
    [SerializeField] private bool alignWithCameraOnStart = true;
    private Rigidbody rb;
    private Rigidbody grabBody;
    private ConfigurableJoint grabJoint;
    private Vector3 grabOffset;
    private Vector3 grabTarget;
    public bool IsHeld { get; private set; }
    public Vector3 GrabWorldPosition => IsHeld
        ? grabTarget : rb.position + rb.rotation * grabOffset;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        if (viewCamera == null) viewCamera = Camera.main;
        if (viewCamera == null)
        {
            Debug.LogError("ItemMotion needs a view camera.", this);
            enabled = false;
            return;
        }
        if (alignWithCameraOnStart) rb.rotation = viewCamera.transform.rotation;
        rb.isKinematic = false;
        rb.useGravity = true;
        rb.constraints = RigidbodyConstraints.None;
        rb.interpolation = RigidbodyInterpolation.Interpolate;

        ConfigurableJoint planeJoint = GetComponent<ConfigurableJoint>();
        planeJoint.connectedBody = null;
        planeJoint.configuredInWorldSpace = false;
        planeJoint.swapBodies = false;
        planeJoint.axis = Quaternion.Inverse(rb.rotation) * viewCamera.transform.forward;
        planeJoint.secondaryAxis = Quaternion.Inverse(rb.rotation) * viewCamera.transform.up;
        SetLinearMotion(planeJoint, ConfigurableJointMotion.Free);
        planeJoint.angularXMotion = ConfigurableJointMotion.Free;
        planeJoint.angularYMotion = ConfigurableJointMotion.Locked;
        planeJoint.angularZMotion = ConfigurableJointMotion.Locked;
        planeJoint.xDrive = planeJoint.yDrive = planeJoint.zDrive = new JointDrive();
        planeJoint.angularXDrive = planeJoint.angularYZDrive =
            planeJoint.slerpDrive = new JointDrive();

        GameObject anchor = new GameObject(name + "GrabAnchor");
        grabBody = anchor.AddComponent<Rigidbody>();
        grabBody.isKinematic = true;
        grabBody.useGravity = false;
    }

    public void BeginGrab(Vector3 worldGrabPoint)
    {
        if (!isActiveAndEnabled || IsHeld) return;
        // Use the actual clicked point, not the previous grabTarget.
        grabOffset = Quaternion.Inverse(rb.rotation) * (worldGrabPoint - rb.position);
        grabTarget = worldGrabPoint;
        grabBody.position = worldGrabPoint;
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
        rb.WakeUp();
    }

    public void SetGrabTarget(Vector3 worldTarget)
    {
        if (IsHeld) grabTarget = worldTarget;
    }

    // Teleport the whole grab system together. SetGrabTarget alone would
    // pull the item through the space between rooms using the physics joint.
    public void TranslateWhileHeld(Vector3 delta)
    {
        if (!IsHeld) return;
        grabTarget += delta;
        TeleportBody(rb, rb.position + delta);
        TeleportBody(grabBody, grabBody.position + delta);
        rb.WakeUp();
    }

    private static void TeleportBody(Rigidbody body, Vector3 position)
    {
        // Reset interpolation history so the teleport is an instant cut.
        RigidbodyInterpolation interpolation = body.interpolation;
        body.interpolation = RigidbodyInterpolation.None;
        body.position = position;
        body.transform.position = position;
        body.interpolation = interpolation;
    }

    private void FixedUpdate()
    {
        if (IsHeld) grabBody.MovePosition(grabTarget);
    }

    public void EndGrab()
    {
        if (!IsHeld) return;
        IsHeld = false;
        if (grabJoint != null)
        {
            SetLinearMotion(grabJoint, ConfigurableJointMotion.Free);
            Destroy(grabJoint);
            grabJoint = null;
        }
        rb.WakeUp();
    }

    private static void SetLinearMotion(ConfigurableJoint joint,
        ConfigurableJointMotion motion)
    {
        joint.xMotion = joint.yMotion = joint.zMotion = motion;
    }

    private void OnDisable() => EndGrab();
    private void OnDestroy()
    {
        if (grabBody != null) Destroy(grabBody.gameObject);
    }
}
