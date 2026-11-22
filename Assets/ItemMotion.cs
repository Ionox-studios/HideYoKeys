using UnityEngine;

[RequireComponent(typeof(Rigidbody), typeof(ConfigurableJoint))]

public class ItemMotion : MonoBehaviour
{
    // controls movement of this one item
    [Header("Camera stuff")]
    [SerializeField] private Camera viewCamera;
    //align the whole root with the camera we are roating the obvject paralllel and same with the sprite render
    [SerializeField] private bool alignWithCameraOnStart  = true;

    private Rigidbody rb;
    private Rigidbody grabBody;
    private ConfigurableJoint grabJoint;
    private Vector3 grabOffset;
    private Vector3 grabTarget;

    public bool IsHeld { get; private set; }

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
    }
    public void EndGrab()
    {
        if (!IsHeld) return;
        IsHeld = false;

        //free it immediate destoy itself if end of frame
        if(grabJoint != null)
        {
            SetLinearMotion(grabJoint, ConfigurableJointMotion.Free);
            Destroy(grabJoint);
            grabJoint = null;
        }
        rb.WakeUp();
    }
    private void SetLinearMotion(ConfigurableJoint joint, ConfigurableJointMotion motion)
    {
        joint.xMotion = joint.yMotion = joint.zMotion = motion;

    }
    private void OnDisable() => EndGrab();
    private void OnDestroy()
    {
        if (grabBody != null)
        {
            Destroy(grabBody.gameObject);
        }
    }
    public void TranslateWhileHeld(Vector3 delta)
{
    if (!IsHeld)
    {
        return;
    }

    rb.position = rb.position + delta;
    grabBody.position = grabBody.position + delta;
    grabTarget = grabTarget + delta;
}
}
