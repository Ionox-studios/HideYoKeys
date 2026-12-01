using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

// Capture original poses after the drawers apply their initial state.
[DefaultExecutionOrder(1)]
public class DayReset : MonoBehaviour
{
    private const float RecoveryCheckInterval = 0.25f;
    private const float BlockedRecoveryDelay = 1f;
    private const float BelowFloorTolerance = 0.15f;
    private const float RecoveryFrontOffset = 1.5f;
    private const float MinimumRecoveryMove = 0.5f;

    [SerializeField, Range(0f, 100f)]
    [Tooltip("Percentage of displaced items returned between days, rounded up to a whole item.")]
    private float returnPercentage = 50f;

    [SerializeField, Min(0f)]
    [Tooltip("Minimum distance from the original position, in Unity units, to count as displaced.")]
    private float minimumDisplacement = 0.25f;

    [SerializeField] private GameObject mainKeys;
    [SerializeField] private Transform livingRoomKeyStartPoint;
    [SerializeField] private RoomTransitions roomTransitions;
    [SerializeField] private List<Transform> keyStartPoints = new();

    [SerializeField, Tooltip("World height below the room floors that triggers item recovery.")]
    private float fallRecoveryHeight = -2f;
    [SerializeField, Tooltip("Items recovered after falling below the rooms or becoming unreachable by the pointer.")]
    private GameObject[] fallRecoveryItems;

    private struct ItemOrigin
    {
        public DragAndDropEvents item;
        public Rigidbody body;
        public Vector3 position;
        public Quaternion rotation;
    }

    private sealed class RecoveryItem
    {
        public ItemOrigin origin;
        public Collider[] colliders;
        public ItemMotion motion;
        public EndingPhone phone;
        public ScoreZone lastRoom;
        public float nextVisibilityCheck;
        public float blockedSince = -1f;
    }

    private static readonly Vector3[] RecoveryOffsets =
    {
        Vector3.zero, Vector3.right, Vector3.left, Vector3.forward, Vector3.back, Vector3.up
    };

    private readonly List<ItemOrigin> origins = new();
    private readonly List<ItemOrigin> displaced = new();
    private readonly List<RecoveryItem> recoveryItems = new();
    private readonly List<RaycastResult> pointerHits = new();
    private PointerEventData recoveryPointer;
    private EventSystem recoveryEventSystem;
    private CanvasGroup gameplayOverlay;
    private DrawerContents[] drawers;
    private ContainerContents[] containers;
    private ItemOrigin keysOrigin;

    private bool IsPointerRecoveryPaused => roomTransitions.IsMovementPaused
        || (gameplayOverlay != null && gameplayOverlay.isActiveAndEnabled && gameplayOverlay.blocksRaycasts);

    private void Start()
    {
        gameplayOverlay = GetComponent<CanvasGroup>();
        drawers = FindObjectsByType<DrawerContents>();
        containers = FindObjectsByType<ContainerContents>(FindObjectsInactive.Include);
        keyStartPoints.RemoveAll(point => point == null);
        foreach (DragAndDropEvents item in FindObjectsByType<DragAndDropEvents>())
        {
            if (item.gameObject.scene != gameObject.scene)
                continue;

            ItemOrigin origin = CaptureOrigin(item);
            if (fallRecoveryItems != null && System.Array.IndexOf(fallRecoveryItems, item.gameObject) >= 0)
            {
                recoveryItems.Add(new RecoveryItem
                {
                    origin = origin,
                    colliders = item.GetComponentsInChildren<Collider>(true),
                    motion = item.GetComponent<ItemMotion>(),
                    phone = item.GetComponent<EndingPhone>(),
                    lastRoom = ScoreZone.FindRoom(origin.position)
                });
            }

            if (item.gameObject == mainKeys && (livingRoomKeyStartPoint != null || keyStartPoints.Count > 0))
                keysOrigin = origin;
            else
                origins.Add(origin);
        }
    }

    private void FixedUpdate()
    {
        if (roomTransitions == null)
            return;

        for (int i = 0; i < recoveryItems.Count; i++)
        {
            RecoveryItem recovery = recoveryItems[i];
            ItemOrigin origin = recovery.origin;
            if (origin.item == null || origin.body == null || !origin.item.gameObject.activeInHierarchy)
            {
                recovery.blockedSince = -1f;
                continue;
            }

            // Remember where the item was before it slipped beyond the room's bounds.
            ScoreZone room = ScoreZone.FindRoom(origin.body.position);
            if (room != null)
                recovery.lastRoom = room;

            // The floor can be excluded from pointer raycasts, so height also catches falls
            // straight through the floor even when the item still gets a pointer hit.
            float height = origin.body.position.y;
            bool fell = !origin.body.isKinematic && (height < fallRecoveryHeight
                || (recovery.lastRoom != null && height < recovery.lastRoom.Bottom - BelowFloorTolerance));
            if (!fell && !ShouldRecoverBlockedItem(recovery))
                continue;

            foreach (ScoreZone zone in ScoreZone.ActiveZones)
            {
                if (zone.zoneType != ScoreZone.ZoneType.Room || !roomTransitions.IsViewing(zone.VisibilityViewpoint))
                    continue;

                if (DragAndDropEvents.ActiveDrag == origin.item)
                    origin.item.CancelDrag();

                RecoverNearFrontCenter(recovery, zone, i);
                recovery.lastRoom = zone;
                recovery.blockedSince = -1f;
                recovery.nextVisibilityCheck = Time.fixedTime + RecoveryCheckInterval;
                break;
            }
        }
    }

    private bool ShouldRecoverBlockedItem(RecoveryItem recovery)
    {
        float now = Time.fixedTime;
        Camera camera = roomTransitions.ViewCamera;
        EventSystem eventSystem = EventSystem.current;
        if (DragAndDropEvents.ActiveDrag != null || IsPointerRecoveryPaused
            || camera == null || !camera.isActiveAndEnabled || eventSystem == null
            || (recovery.lastRoom != null && !roomTransitions.IsViewing(recovery.lastRoom.VisibilityViewpoint)))
        {
            recovery.blockedSince = -1f;
            return false;
        }

        if (now < recovery.nextVisibilityCheck)
            return false;

        recovery.nextVisibilityCheck = now + RecoveryCheckInterval;
        foreach (ContainerContents container in containers)
        {
            if (container != null && container.IsStoring(recovery.origin.item))
            {
                recovery.blockedSince = -1f;
                return false;
            }
        }

        // A closed drawer restores its own contents when it opens.
        foreach (DrawerContents drawer in drawers)
        {
            if (drawer != null && drawer.TryGetStoredOpenPosition(recovery.origin.item, out _))
            {
                recovery.blockedSince = -1f;
                return false;
            }
        }

        if (CanClick(recovery, camera, eventSystem))
        {
            recovery.blockedSince = -1f;
            return false;
        }

        // Require repeated blocked checks so a passing object or a settling drop can clear.
        if (recovery.blockedSince < 0f)
            recovery.blockedSince = now;

        return now - recovery.blockedSince >= BlockedRecoveryDelay;
    }

    private bool CanClick(RecoveryItem recovery, Camera camera, EventSystem eventSystem)
    {
        DragAndDropEvents item = recovery.origin.item;
        bool canDrag = item.isActiveAndEnabled && !item.IsFurnitureLocked
            && recovery.motion != null && recovery.motion.isActiveAndEnabled && !recovery.motion.IsHeld;
        bool canUsePhone = recovery.phone != null && recovery.phone.isActiveAndEnabled;
        if (!canDrag && !canUsePhone)
            return false;

        if (recoveryEventSystem != eventSystem)
        {
            recoveryEventSystem = eventSystem;
            recoveryPointer = new PointerEventData(eventSystem);
        }
        recoveryPointer.displayIndex = camera.targetDisplay;

        Vector3 right = camera.transform.right;
        Vector3 up = camera.transform.up;
        foreach (Collider shape in recovery.colliders)
        {
            if (shape == null || !shape.enabled || !shape.gameObject.activeInHierarchy)
                continue;

            Bounds bounds = shape.bounds;
            Vector3 extents = bounds.extents;
            Vector3 across = right * (0.6f * (Mathf.Abs(right.x) * extents.x
                + Mathf.Abs(right.y) * extents.y + Mathf.Abs(right.z) * extents.z));
            Vector3 vertical = up * (0.6f * (Mathf.Abs(up.x) * extents.x
                + Mathf.Abs(up.y) * extents.y + Mathf.Abs(up.z) * extents.z));

            // Probe the center and surrounding points so a partially exposed item stays put.
            for (int y = -1; y <= 1; y++)
            {
                for (int x = -1; x <= 1; x++)
                {
                    Vector3 screen = camera.WorldToScreenPoint(bounds.center + across * x + vertical * y);
                    if (screen.z <= camera.nearClipPlane || screen.z >= camera.farClipPlane
                        || !camera.pixelRect.Contains(screen))
                        continue;

                    // RaycastAll returns the same sorted hits used by the input module.
                    recoveryPointer.position = screen;
                    eventSystem.RaycastAll(recoveryPointer, pointerHits);
                    GameObject hit = pointerHits.Count > 0 ? pointerHits[0].gameObject : null;
                    if (hit != null && (canDrag && ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit) == item.gameObject
                        || canUsePhone && ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit) == item.gameObject))
                        return true;
                }
            }
        }

        return false;
    }

    private void RecoverNearFrontCenter(RecoveryItem recovery, ScoreZone zone, int index)
    {
        ItemOrigin spawn = recovery.origin;
        Vector3 failedPosition = spawn.body.position;
        Camera camera = roomTransitions.ViewCamera;
        Transform viewpoint = camera != null ? camera.transform : zone.VisibilityViewpoint;
        Vector3 forward = Vector3.ProjectOnPlane(viewpoint.forward, Vector3.up).normalized;
        Vector3 right = Vector3.ProjectOnPlane(viewpoint.right, Vector3.up).normalized;
        // Give each item space if both are returned at once.
        float offset = (index - (recoveryItems.Count - 1) * 0.5f) * 0.5f;
        Vector3 center = zone.Center - forward * RecoveryFrontOffset + right * offset;
        EventSystem eventSystem = EventSystem.current;
        bool canCheckPointer = !IsPointerRecoveryPaused && camera != null && camera.isActiveAndEnabled
            && eventSystem != null;
        Vector3? fallback = null;
        Vector3? clearFallback = null;

        foreach (Vector3 nearby in RecoveryOffsets)
        {
            Vector3 position = center + right * nearby.x + Vector3.up * nearby.y + forward * nearby.z;
            Vector3 horizontalMove = Vector3.ProjectOnPlane(position - failedPosition, Vector3.up);
            // Drop the item somewhere else if it failed directly below a candidate.
            if (!zone.Contains(position) || horizontalMove.sqrMagnitude < MinimumRecoveryMove * MinimumRecoveryMove)
                continue;

            fallback ??= position;
            spawn.position = position;
            MoveItem(spawn);
            Physics.SyncTransforms();
            if (!HasSpawnClearance(recovery))
                continue;

            clearFallback ??= position;
            if (!canCheckPointer || CanClick(recovery, camera, eventSystem))
                return;
        }

        spawn.position = clearFallback ?? fallback ?? zone.Center;
        MoveItem(spawn);
        Physics.SyncTransforms();
    }

    private static bool HasSpawnClearance(RecoveryItem recovery)
    {
        foreach (Collider shape in recovery.colliders)
        {
            if (shape == null || !shape.enabled || shape.isTrigger || !shape.gameObject.activeInHierarchy)
                continue;

            Bounds bounds = shape.bounds;
            foreach (Collider hit in Physics.OverlapBox(bounds.center, bounds.extents,
                Quaternion.identity, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.attachedRigidbody != recovery.origin.body
                    && Physics.ComputePenetration(shape, shape.transform.position, shape.transform.rotation,
                        hit, hit.transform.position, hit.transform.rotation, out _, out _))
                    return false;
            }
        }

        return true;
    }

    public void PlaceKeysForDay(int day)
    {
        if (keysOrigin.item == null)
            return;

        Transform startPoint = livingRoomKeyStartPoint;
        bool canSpawnInOtherRooms = day > 1 && (roomTransitions == null || roomTransitions.IsUnlocked);
        if (keyStartPoints.Count > 0 && (canSpawnInOtherRooms || startPoint == null))
            startPoint = keyStartPoints[Random.Range(0, keyStartPoints.Count)];

        var spawn = keysOrigin;
        spawn.position = startPoint.position;
        MoveItem(spawn);
    }

    public void ReturnMovedItems()
    {
        foreach (Openable openable in FindObjectsByType<Openable>(FindObjectsInactive.Include))
        {
            if (openable.gameObject.scene == gameObject.scene)
                openable.SetOpen(false);
        }

        float fraction = Mathf.Clamp(returnPercentage, 0f, 100f) / 100f;
        if (fraction <= 0f)
            return;

        displaced.Clear();
        float distanceSquared = minimumDisplacement * minimumDisplacement;
        foreach (ItemOrigin origin in origins)
        {
            if (origin.item != null && origin.item.gameObject.activeInHierarchy
                && (GetOpenPosition(origin.item) - origin.position).sqrMagnitude > distanceSquared)
            {
                displaced.Add(origin);
            }
        }

        int returnCount = Mathf.CeilToInt(displaced.Count * fraction);
        for (int i = 0; i < returnCount; i++)
        {
            // Pick without replacement so each selected item is returned once.
            int selected = Random.Range(i, displaced.Count);
            (displaced[i], displaced[selected]) = (displaced[selected], displaced[i]);
            RestoreItem(displaced[i]);
        }

        if (returnCount > 0)
            Physics.SyncTransforms();
    }

    internal void ReturnItem(DragAndDropEvents item)
    {
        foreach (ItemOrigin origin in origins)
        {
            if (origin.item != item)
                continue;

            MoveItem(origin);
            StoreInClosedContainer(origin);
            Physics.SyncTransforms();
            return;
        }
    }

    internal void RegisterReplacement(GameObject original, GameObject replacement)
    {
        if (original.TryGetComponent(out DragAndDropEvents oldItem))
        {
            ReleaseFromStorage(oldItem);
            origins.RemoveAll(origin => origin.item == oldItem);
        }

        if (replacement.TryGetComponent(out DragAndDropEvents newItem))
            origins.Add(CaptureOrigin(newItem));
    }

    private ItemOrigin CaptureOrigin(DragAndDropEvents item)
    {
        Rigidbody body = item.GetComponent<Rigidbody>();
        return new ItemOrigin
        {
            item = item,
            body = body,
            position = GetOpenPosition(item),
            rotation = body != null ? body.rotation : item.transform.rotation
        };
    }

    private Vector3 GetOpenPosition(DragAndDropEvents item)
    {
        foreach (DrawerContents drawer in drawers)
        {
            if (drawer != null && drawer.TryGetStoredOpenPosition(item, out Vector3 position))
                return position;
        }

        return item.transform.position;
    }

    private void RestoreItem(ItemOrigin origin)
    {
        MoveItem(origin);

        foreach (DrawerContents drawer in drawers)
        {
            if (drawer != null && drawer.gameObject.scene == origin.item.gameObject.scene
                && drawer.TryStoreReturnedItem(origin.item, origin.position))
                return;
        }

        StoreInClosedContainer(origin);
    }

    private void StoreInClosedContainer(ItemOrigin origin)
    {
        foreach (ContainerContents container in containers)
        {
            if (container != null && container.gameObject.scene == origin.item.gameObject.scene
                && container.TryStoreReturnedItem(origin.item, origin.position))
                return;
        }
    }

    private void ReleaseFromStorage(DragAndDropEvents item)
    {
        foreach (DrawerContents drawer in drawers)
        {
            if (drawer != null)
                drawer.ReleaseItem(item);
        }
        foreach (ContainerContents container in containers)
        {
            if (container != null)
                container.ReleaseItem(item);
        }
    }

    private void MoveItem(ItemOrigin origin)
    {
        ReleaseFromStorage(origin.item);

        if (origin.body != null)
        {
            if (!origin.body.isKinematic)
            {
                origin.body.linearVelocity = Vector3.zero;
                origin.body.angularVelocity = Vector3.zero;
            }

            origin.body.position = origin.position;
            origin.body.rotation = origin.rotation;
        }
        origin.item.transform.SetPositionAndRotation(origin.position, origin.rotation);
    }
}
