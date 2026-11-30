using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ProtectionZone : MonoBehaviour
{
    private const string Warning = "Oh No! I don't want to hurt him";

    [SerializeField, Min(0.1f)] private float throwSpeed = 6f;
    [SerializeField, Min(0f)] private float upwardSpeed = 2.5f;
    [SerializeField] private OfficeEnding officeEnding;

    internal static event System.Action<string> ItemRejected;

    private BoxCollider zone;

    private void Awake()
    {
        zone = GetComponent<BoxCollider>();
    }

    private void OnTriggerEnter(Collider other) => RejectItem(other, heldOnly: false);
    private void OnTriggerStay(Collider other) => RejectItem(other, heldOnly: true);

    private void RejectItem(Collider other, bool heldOnly)
    {
        Rigidbody body = other.attachedRigidbody;
        if (!isActiveAndEnabled || body == null || body.isKinematic)
            return;

        DragAndDropEvents drag = DragAndDropEvents.ActiveDrag;
        bool isDragged = drag != null && drag.gameObject == body.gameObject;
        if (officeEnding != null && officeEnding.ProtectionLifted)
        {
            if (!isDragged && body.TryGetComponent(out DragAndDropEvents droppedItem))
                officeEnding.CheckRevengeDrop(droppedItem, zone);
            return;
        }

        if (!isDragged && (heldOnly || !body.TryGetComponent<ItemMotion>(out _)))
            return;

        Vector3 offset = transform.InverseTransformPoint(body.worldCenterOfMass) - zone.center;
        Vector3 halfSize = zone.size * 0.5f;
        Vector3 scale = transform.lossyScale;
        float distanceToXFace = (halfSize.x - Mathf.Abs(offset.x)) * Mathf.Abs(scale.x);
        float distanceToZFace = (halfSize.z - Mathf.Abs(offset.z)) * Mathf.Abs(scale.z);
        Vector3 outward = distanceToXFace < distanceToZFace
            ? transform.right * Mathf.Sign(offset.x)
            : transform.forward * Mathf.Sign(offset.z);
        Vector3 horizontal = Vector3.ProjectOnPlane(outward, Vector3.up).normalized;
        Vector3 direction = Quaternion.AngleAxis(Random.Range(-40f, 40f), Vector3.up) * horizontal;

        if (isDragged)
            drag.ReleaseDrag();

        body.linearVelocity = direction * throwSpeed + Vector3.up * upwardSpeed;
        ItemRejected?.Invoke(Warning);
    }
}
