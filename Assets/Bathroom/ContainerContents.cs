using System.Collections.Generic;
using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
#endif

[DisallowMultipleComponent]
[RequireComponent(typeof(Openable))]
public sealed class ContainerContents : MonoBehaviour
{
    private enum InteriorShape { Box, TaperedHexagon }

    private const float HexagonEndWidth = 0.478f;

    [Tooltip("Optional mesh whose local space and bounds define the storage interior.")]
    [SerializeField] private MeshFilter interiorMesh;
    [SerializeField] private Vector3 interiorCenter;
    [Tooltip("Local size of the storage space. Leave at zero to use this object's mesh bounds.")]
    [SerializeField] private Vector3 interiorSize;
    [SerializeField] private InteriorShape interiorShape;
    [SerializeField, Range(0f, 1f)] private float hexagonBottomScale = 1f;

    private sealed class StoredItem
    {
        public List<Collider> colliders;
        public Rigidbody body;
        public bool wasKinematic;
    }

    private readonly Dictionary<DragAndDropEvents, StoredItem> contents = new();
    private Collider[] hits = new Collider[16];
    private bool initialized;
    private bool isClosed;

    private Transform InteriorTransform => interiorMesh != null ? interiorMesh.transform : transform;

    private Bounds Interior
    {
        get
        {
            if (interiorSize == Vector3.zero)
            {
                MeshFilter filter = interiorMesh != null ? interiorMesh : GetComponent<MeshFilter>();
                if (filter != null && filter.sharedMesh != null)
                    return filter.sharedMesh.bounds;
            }

            return new Bounds(interiorCenter, interiorSize);
        }
    }

    private void OnEnable()
    {
        if (initialized)
            Apply(GetComponent<Openable>().IsOpen);
    }

    private void OnDisable()
    {
        ReleaseContents();
        isClosed = false;
    }

    internal void Apply(bool open)
    {
        if (!isActiveAndEnabled)
            return;

        initialized = true;
        if (isClosed == !open)
            return;

        isClosed = !open;
        if (open)
        {
            ReleaseContents();
            return;
        }

        Bounds interior = Interior;
        if (interior.size.x <= 0f || interior.size.y <= 0f || interior.size.z <= 0f)
            return;

        Physics.SyncTransforms();
        Vector3 scale = InteriorTransform.lossyScale;
        Vector3 halfSize = Vector3.Scale(interior.extents,
            new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        Vector3 center = InteriorTransform.TransformPoint(interior.center);
        PhysicsScene physicsScene = gameObject.scene.GetPhysicsScene();
        int count;
        while (true)
        {
            count = physicsScene.OverlapBox(center, halfSize, hits, InteriorTransform.rotation,
                Physics.AllLayers, QueryTriggerInteraction.Collide);
            if (count < hits.Length)
                break;
            hits = new Collider[hits.Length * 2];
        }

        for (int i = 0; i < count; i++)
        {
            Collider hit = hits[i];
            if (hit.enabled)
            {
                DragAndDropEvents item = hit.GetComponentInParent<DragAndDropEvents>();
                if (item != null)
                    TryStore(item, item.transform.position, interior);
            }
            hits[i] = null;
        }
    }

    internal bool IsStoring(DragAndDropEvents item) => contents.ContainsKey(item);

    internal bool ContainsItem(DragAndDropEvents item, Vector3 position)
    {
        if (isClosed)
            return IsStoring(item);

        Bounds interior = Interior;
        return interior.size.x > 0f && interior.size.y > 0f && interior.size.z > 0f
            && !transform.IsChildOf(item.transform)
            && ContainsPosition(interior, InteriorTransform.InverseTransformPoint(position));
    }

    internal void CollectStoredItems(HashSet<DragAndDropEvents> items)
    {
        if (isClosed && isActiveAndEnabled)
            items.UnionWith(contents.Keys);
    }

    internal bool TryStoreReturnedItem(DragAndDropEvents item, Vector3 position)
    {
        return isClosed && TryStore(item, position, Interior);
    }

    private bool TryStore(DragAndDropEvents item, Vector3 position, Bounds interior)
    {
        if (transform.IsChildOf(item.transform) || contents.ContainsKey(item)
            || !ContainsPosition(interior, InteriorTransform.InverseTransformPoint(position)))
            return false;

        var colliders = new List<Collider>();
        foreach (Collider collider in item.GetComponentsInChildren<Collider>(true))
        {
            if (collider.enabled && collider.GetComponentInParent<DragAndDropEvents>(true) == item)
                colliders.Add(collider);
        }
        if (colliders.Count == 0)
            return false;

        if (DragAndDropEvents.ActiveDrag == item)
            item.CancelDrag();

        Rigidbody body = item.GetComponent<Rigidbody>();
        if (body != null && !body.detectCollisions)
            return false;

        contents.Add(item, new StoredItem
        {
            colliders = colliders,
            body = body,
            wasKinematic = body != null && body.isKinematic
        });

        if (body != null && !body.isKinematic)
        {
            body.linearVelocity = Vector3.zero;
            body.angularVelocity = Vector3.zero;
            body.isKinematic = true;
        }
        foreach (Collider collider in colliders)
            collider.enabled = false;

        return true;
    }

    private bool ContainsPosition(Bounds interior, Vector3 position)
    {
        if (!interior.Contains(position))
            return false;
        if (interiorShape == InteriorShape.Box)
            return true;

        Vector3 extents = interior.extents;
        if (extents.x <= 0f || extents.y <= 0f || extents.z <= 0f)
            return false;

        Vector3 offset = position - interior.center;
        float height = Mathf.InverseLerp(interior.min.y, interior.max.y, position.y);
        float scale = Mathf.Lerp(hexagonBottomScale, 1f, height);
        float length = Mathf.Abs(offset.z) / extents.z;
        float width = Mathf.Abs(offset.x) / extents.x;
        return length <= scale && width + (1f - HexagonEndWidth) * length <= scale;
    }

    internal void ReleaseItem(DragAndDropEvents item)
    {
        if (contents.Remove(item, out StoredItem stored))
            Restore(stored);
    }

    private void ReleaseContents()
    {
        foreach (StoredItem stored in contents.Values)
            Restore(stored);
        contents.Clear();
    }

    private static void Restore(StoredItem stored)
    {
        foreach (Collider collider in stored.colliders)
        {
            if (collider != null)
                collider.enabled = true;
        }
        if (stored.body != null)
            stored.body.isKinematic = stored.wasKinematic;
    }

#if UNITY_EDITOR
    private static readonly Vector2[] HexagonCorners =
    {
        new(-HexagonEndWidth, -1f), new(HexagonEndWidth, -1f), new(1f, 0f),
        new(HexagonEndWidth, 1f), new(-HexagonEndWidth, 1f), new(-1f, 0f)
    };

    public void DrawCaptureOutline()
    {
        Bounds interior = Interior;
        using var scope = new Handles.DrawingScope(Color.cyan, InteriorTransform.localToWorldMatrix);
        if (interiorShape == InteriorShape.TaperedHexagon)
        {
            for (int i = 0; i < HexagonCorners.Length; i++)
            {
                int next = (i + 1) % HexagonCorners.Length;
                Vector3 top = HexagonVertex(interior, i, 1f, 1f);
                Vector3 bottom = HexagonVertex(interior, i, -1f, hexagonBottomScale);
                Handles.DrawLine(top, HexagonVertex(interior, next, 1f, 1f), 2f);
                Handles.DrawLine(bottom, HexagonVertex(interior, next, -1f, hexagonBottomScale), 2f);
                Handles.DrawLine(top, bottom, 2f);
            }
        }
        else
        {
            Handles.DrawWireCube(interior.center, interior.size);
        }
    }

    private static Vector3 HexagonVertex(Bounds interior, int index, float side, float scale)
    {
        Vector2 corner = HexagonCorners[index];
        return interior.center + Vector3.Scale(interior.extents,
            new Vector3(corner.x * scale, side, corner.y * scale));
    }
#endif
}
