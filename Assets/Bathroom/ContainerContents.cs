using System.Collections.Generic;
using UnityEngine;

[DisallowMultipleComponent]
[RequireComponent(typeof(Openable))]
public sealed class ContainerContents : MonoBehaviour
{
    [SerializeField] private Vector3 interiorCenter;
    [Tooltip("Local size of the storage space. Leave at zero to use this object's mesh bounds.")]
    [SerializeField] private Vector3 interiorSize;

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

    private Bounds Interior
    {
        get
        {
            if (interiorSize == Vector3.zero && TryGetComponent(out MeshFilter filter)
                && filter.sharedMesh != null)
                return filter.sharedMesh.bounds;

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
        Vector3 scale = transform.lossyScale;
        Vector3 halfSize = Vector3.Scale(interior.extents,
            new Vector3(Mathf.Abs(scale.x), Mathf.Abs(scale.y), Mathf.Abs(scale.z)));
        Vector3 center = transform.TransformPoint(interior.center);
        PhysicsScene physicsScene = gameObject.scene.GetPhysicsScene();
        int count;
        while (true)
        {
            count = physicsScene.OverlapBox(center, halfSize, hits, transform.rotation,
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

    internal bool TryStoreReturnedItem(DragAndDropEvents item, Vector3 position)
    {
        return isClosed && TryStore(item, position, Interior);
    }

    private bool TryStore(DragAndDropEvents item, Vector3 position, Bounds interior)
    {
        if (transform.IsChildOf(item.transform) || contents.ContainsKey(item)
            || !interior.Contains(transform.InverseTransformPoint(position)))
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

    private void OnDrawGizmosSelected()
    {
        Bounds interior = Interior;
        Matrix4x4 previousMatrix = Gizmos.matrix;
        Color previousColor = Gizmos.color;
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.color = Color.cyan;
        Gizmos.DrawWireCube(interior.center, interior.size);
        Gizmos.matrix = previousMatrix;
        Gizmos.color = previousColor;
    }
}
