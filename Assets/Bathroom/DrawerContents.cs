
using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class DrawerContents : MonoBehaviour
{
    [SerializeField] private BoxCollider openInteriorZone;

    [Tooltip("How far contents move when closing, in this object's local axes.")]
    [SerializeField] private Vector3 closingOffset;

    [SerializeField] private LayerMask itemLayers = ~0;

    [SerializeField, HideInInspector] private List<StoredItem> startingContents =
        new List<StoredItem>();

    private bool isOpen = true;
    private bool hasAppliedInitialState;

    [System.Serializable]
    private struct StoredItem
    {
        public DragAndDropEvents drag;
        public Vector3 openLocalPosition;
    }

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

    public bool TryGetStoredOpenPosition(DragAndDropEvents drag, out Vector3 position)
    {
        CapturedItem item = contents.Find(item => item.drag == drag);
        position = item != null ? transform.TransformPoint(item.openLocalPosition) : default;
        return item != null;
    }

    internal void CollectStoredItems(HashSet<DragAndDropEvents> items)
    {
        if (isOpen || !isActiveAndEnabled)
            return;

        foreach (CapturedItem item in contents)
            items.Add(item.drag);
    }

    internal bool TryGetInteriorPosition(DragAndDropEvents drag, Vector3 position, out Vector3 interiorPosition)
    {
        if (!isOpen)
            return TryGetStoredOpenPosition(drag, out interiorPosition);

        interiorPosition = position;
        return openInteriorZone != null && PivotIsInside(position);
    }

    public void ReleaseItem(DragAndDropEvents drag)
    {
        CapturedItem item = contents.Find(item => item.drag == drag);
        if (item == null)
            return;

        contents.Remove(item);
        RestoreItemState(item);
    }

    public bool TryStoreReturnedItem(DragAndDropEvents drag, Vector3 openPosition)
    {
        if (isOpen || openInteriorZone == null || transform.IsChildOf(drag.transform)
            || !PivotIsInside(openPosition))
            return false;

        CapturedItem item = CaptureItem(drag, transform.InverseTransformPoint(openPosition));
        contents.Add(item);
        ShiftItem(item);
        return true;
    }

    public void Apply(bool open)
    {
        bool useStartingContents = !hasAppliedInitialState && startingContents.Count > 0;
        hasAppliedInitialState = true;

        // Prevent repeated events from moving objects twice.
        if (open == isOpen)
            return;

        if (open)
        {
            RestoreContents();
        }
        else
        {
            CaptureContents(useStartingContents ? startingContents : FindOpenContents());
            ShiftContents();
        }

        isOpen = open;
    }

    private IEnumerable<StoredItem> FindOpenContents()
    {
        if (openInteriorZone == null)
            yield break;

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

        PhysicsScene physicsScene = gameObject.scene.GetPhysicsScene();
        Collider[] hits = new Collider[16];
        int hitCount = physicsScene.OverlapBox(
            center, halfExtents, hits, zoneTransform.rotation, itemLayers,
            QueryTriggerInteraction.Collide);
        while (hitCount == hits.Length)
        {
            hits = new Collider[hits.Length * 2];
            hitCount = physicsScene.OverlapBox(
                center, halfExtents, hits, zoneTransform.rotation, itemLayers,
                QueryTriggerInteraction.Collide);
        }

        // An object might have multiple colliders.
        HashSet<DragAndDropEvents> found =
            new HashSet<DragAndDropEvents>();

        for (int i = 0; i < hitCount; i++)
        {
            DragAndDropEvents drag =
                hits[i].GetComponentInParent<DragAndDropEvents>();

            if (drag == null || !found.Add(drag))
                continue;

            // Don't capture the drawer itself or its parent furniture.
            if (transform.IsChildOf(drag.transform))
                continue;

            Vector3 openWorldPosition = drag.transform.position;
            if (!PivotIsInside(openWorldPosition))
                continue;

            yield return new StoredItem
            {
                drag = drag,
                openLocalPosition = transform.InverseTransformPoint(openWorldPosition)
            };
        }
    }

    private void CaptureContents(IEnumerable<StoredItem> items)
    {
        contents.Clear();

        foreach (StoredItem item in items)
        {
            DragAndDropEvents drag = item.drag;
            if (drag == null)
                continue;

            contents.Add(CaptureItem(drag, item.openLocalPosition));
        }
    }

    private static CapturedItem CaptureItem(DragAndDropEvents drag, Vector3 openLocalPosition)
    {
        Rigidbody rb = drag.GetComponentInChildren<Rigidbody>();
        return new CapturedItem
        {
            drag = drag,
            openLocalPosition = openLocalPosition,
            wasDraggable = drag.enabled,
            rb = rb,
            wasKinematic = rb != null && rb.isKinematic,
            hadGravity = rb != null && rb.useGravity,
            hadCollisions = rb != null && rb.detectCollisions
        };
    }

#if UNITY_EDITOR
    public int StartingItemCount => startingContents.Count;

    public void DrawCaptureOutline()
    {
        if (openInteriorZone == null)
            return;

        using var scope = new Handles.DrawingScope(Color.cyan, openInteriorZone.transform.localToWorldMatrix);
        Handles.DrawWireCube(openInteriorZone.center, openInteriorZone.size);
    }

    public void SetOpenInEditor(bool open, string undoName)
    {
        Undo.RecordObject(this, undoName);

        if (!open)
        {
            startingContents.Clear();
            foreach (StoredItem item in FindOpenContents())
            {
                // Scene references must belong to the same scene or prefab stage to be saved.
                if (item.drag.gameObject.scene == gameObject.scene)
                    startingContents.Add(item);
            }
        }

        foreach (StoredItem item in startingContents)
        {
            if (item.drag == null)
                continue;

            Transform itemTransform = item.drag.transform;
            Undo.RecordObject(itemTransform, undoName);
            Vector3 localPosition = item.openLocalPosition;
            if (!open)
                localPosition += closingOffset;

            itemTransform.position = transform.TransformPoint(localPosition);
            PrefabUtility.RecordPrefabInstancePropertyModifications(itemTransform);
        }

        if (open)
            startingContents.Clear();

        PrefabUtility.RecordPrefabInstancePropertyModifications(this);
    }
#endif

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
            if (item.drag != null)
            {
                ShiftItem(item);
            }
        }
    }

    private void ShiftItem(CapturedItem item)
    {
        item.drag.enabled = false;
        if (item.rb != null)
        {
            item.rb.isKinematic = true;
            item.rb.useGravity = false;
            item.rb.detectCollisions = false;
        }
        item.drag.transform.position = transform.TransformPoint(item.openLocalPosition + closingOffset);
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
            }

            RestoreItemState(item);
        }

        contents.Clear();
    }

    private static void RestoreItemState(CapturedItem item)
    {
        if (item.rb != null)
        {
            item.rb.detectCollisions = item.hadCollisions;
            item.rb.useGravity = item.hadGravity;
            item.rb.isKinematic = item.wasKinematic;
        }

        item.drag.enabled = item.wasDraggable;
    }
}
