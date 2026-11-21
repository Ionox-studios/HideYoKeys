
using System.Collections.Generic;
using UnityEngine;

public class DrawerContents : MonoBehaviour
{
    [SerializeField] private BoxCollider openInteriorZone;

    [Tooltip("How far contents move when closing, in this object's local axes.")]
    [SerializeField] private Vector3 closingOffset;

    [SerializeField] private LayerMask itemLayers = ~0;

    // Objects should be placed in their OPEN positions in the editor.
    private bool isOpen = true;

    private class CapturedItem
    {
        public DragAndDropEvents drag;
        public Vector3 openLocalPosition;
        public bool wasDraggable;

        // Saved physics state
        public Rigidbody rb;
        public bool wasKinematic;
        public bool hadGravity;
        public bool hadCollisions;
    }

    private readonly List<CapturedItem> contents =
        new List<CapturedItem>();

    public void Apply(bool open)
    {
        // Prevent repeated events from moving objects twice.
        if (open == isOpen)
            return;

        if (open)
        {
            RestoreContents();
        }
        else
        {
            CaptureContents();
            ShiftContents();
        }

        isOpen = open;
    }

    private void CaptureContents()
    {
        contents.Clear();

        // Make sure the query sees recently dragged objects.
        Physics.SyncTransforms();

        Transform zoneTransform = openInteriorZone.transform;

        Vector3 center =
            zoneTransform.TransformPoint(openInteriorZone.center);

        Vector3 scale = zoneTransform.lossyScale;
        scale = new Vector3(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.y),
            Mathf.Abs(scale.z)
        );

        Vector3 halfExtents = Vector3.Scale(
            openInteriorZone.size * 0.5f,
            scale
        );

        Collider[] hits = Physics.OverlapBox(
            center,
            halfExtents,
            zoneTransform.rotation,
            itemLayers,
            QueryTriggerInteraction.Collide
        );

        // An object might have multiple colliders.
        HashSet<DragAndDropEvents> found =
            new HashSet<DragAndDropEvents>();

        foreach (Collider hit in hits)
        {
            DragAndDropEvents drag =
                hit.GetComponentInParent<DragAndDropEvents>();

            if (drag == null || !found.Add(drag))
                continue;

            // Don't capture the drawer itself or its parent furniture.
            if (transform.IsChildOf(drag.transform))
                continue;

            // Require the object's pivot to be inside the zone.
            if (!PivotIsInside(drag.transform.position))
                continue;
            Rigidbody rb = drag.GetComponentInChildren<Rigidbody>();
            contents.Add(new CapturedItem
            {
                drag = drag,
                openLocalPosition =
                    transform.InverseTransformPoint(drag.transform.position),
                wasDraggable = drag.enabled,

                rb = rb,
                wasKinematic = rb != null && rb.isKinematic,
                hadGravity = rb != null && rb.useGravity,
                hadCollisions = rb != null && rb.detectCollisions
            });
        }
    }

    private bool PivotIsInside(Vector3 worldPosition)
    {
        Vector3 point =
            openInteriorZone.transform.InverseTransformPoint(worldPosition)
            - openInteriorZone.center;

        Vector3 halfSize = openInteriorZone.size * 0.5f;

        return Mathf.Abs(point.x) <= halfSize.x
            && Mathf.Abs(point.y) <= halfSize.y
            && Mathf.Abs(point.z) <= halfSize.z;
    }

    private void ShiftContents()
    {
        foreach (CapturedItem item in contents)
        {
            if (item.drag == null)
                continue;

            item.drag.enabled = false;

            if (item.rb != null)
            {
                item.rb.isKinematic = true;
                item.rb.useGravity = false;
                item.rb.detectCollisions = false;
            }

            item.drag.transform.position = transform.TransformPoint(
                item.openLocalPosition + closingOffset
            );
        }
    }

    private void RestoreContents()
    {
        foreach (CapturedItem item in contents)
        {
            if (item.drag == null)
                continue;

            // Restore position before re-enabling physics.
            item.drag.transform.position =
                transform.TransformPoint(item.openLocalPosition);

            if (item.rb != null)
            {
                item.rb.isKinematic = true;
                item.rb.detectCollisions = false;

                item.drag.transform.position =
                    transform.TransformPoint(item.openLocalPosition);

                Physics.SyncTransforms();

                item.rb.detectCollisions = item.hadCollisions;
                item.rb.useGravity = item.hadGravity;
                item.rb.isKinematic = item.wasKinematic;
            }

            item.drag.enabled = item.wasDraggable;
        }

        contents.Clear();
    }
}
