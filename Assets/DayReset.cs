using System.Collections.Generic;
using UnityEngine;

// Capture original poses after the drawers apply their initial state.
[DefaultExecutionOrder(1)]
public class DayReset : MonoBehaviour
{
    private const float RecoveryCheckInterval = 0.25f;
    private const float BlockedRecoveryDelay = 1f;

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
    [SerializeField, Tooltip("Items recovered after falling below the rooms or becoming blocked from view.")]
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
        public ItemScore score;
        public float nextVisibilityCheck;
        public float blockedSince = -1f;
    }

    private readonly List<ItemOrigin> origins = new();
    private readonly List<ItemOrigin> displaced = new();
    private readonly List<RecoveryItem> recoveryItems = new();
    private DrawerContents[] drawers;
    private ItemOrigin keysOrigin;

    private void Start()
    {
        drawers = FindObjectsByType<DrawerContents>();
        keyStartPoints.RemoveAll(point => point == null);
        foreach (DragAndDropEvents item in FindObjectsByType<DragAndDropEvents>())
        {
            if (item.gameObject.scene != gameObject.scene)
                continue;

            ItemOrigin origin = CaptureOrigin(item);
            if (fallRecoveryItems != null && System.Array.IndexOf(fallRecoveryItems, item.gameObject) >= 0)
                recoveryItems.Add(new RecoveryItem { origin = origin, score = item.GetComponent<ItemScore>() });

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
            if (origin.item == null || origin.body == null || !origin.item.gameObject.activeInHierarchy
                || origin.body.isKinematic)
            {
                recovery.blockedSince = -1f;
                continue;
            }

            // A height check catches fast throws that could skip a trigger collider.
            if (origin.body.position.y >= fallRecoveryHeight && !ShouldRecoverBlockedItem(recovery))
                continue;

            foreach (ScoreZone zone in ScoreZone.ActiveZones)
            {
                if (zone.zoneType != ScoreZone.ZoneType.Room || !roomTransitions.IsViewing(zone.VisibilityViewpoint))
                    continue;

                if (DragAndDropEvents.ActiveDrag == origin.item)
                    origin.item.CancelDrag();

                // Give each item space if both are returned at once.
                float offset = (i - (recoveryItems.Count - 1) * 0.5f) * 0.5f;
                origin.position = zone.Center + Vector3.right * offset;
                MoveItem(origin);
                recovery.blockedSince = -1f;
                recovery.nextVisibilityCheck = Time.fixedTime + RecoveryCheckInterval;
                break;
            }
        }
    }

    private bool ShouldRecoverBlockedItem(RecoveryItem recovery)
    {
        float now = Time.fixedTime;
        if (DragAndDropEvents.ActiveDrag == recovery.origin.item || roomTransitions.IsMovementPaused)
        {
            recovery.blockedSince = -1f;
            recovery.nextVisibilityCheck = now + RecoveryCheckInterval;
            return false;
        }

        if (recovery.score == null || now < recovery.nextVisibilityCheck)
            return false;

        recovery.nextVisibilityCheck = now + RecoveryCheckInterval;
        Transform viewpoint = recovery.score.CurrentRoom?.VisibilityViewpoint;
        if (!roomTransitions.IsViewing(viewpoint) || !recovery.score.CheckHidden(null, viewpoint))
        {
            recovery.blockedSince = -1f;
            return false;
        }

        // Require repeated blocked checks so a passing object or a settling drop can clear.
        if (recovery.blockedSince < 0f)
            recovery.blockedSince = now;

        return now - recovery.blockedSince >= BlockedRecoveryDelay;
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
            Physics.SyncTransforms();
            return;
        }
    }

    internal void RegisterReplacement(GameObject original, GameObject replacement)
    {
        if (original.TryGetComponent(out DragAndDropEvents oldItem))
        {
            ReleaseFromDrawers(oldItem);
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
                break;
        }
    }

    private void ReleaseFromDrawers(DragAndDropEvents item)
    {
        foreach (DrawerContents drawer in drawers)
        {
            if (drawer != null)
                drawer.ReleaseItem(item);
        }
    }

    private void MoveItem(ItemOrigin origin)
    {
        ReleaseFromDrawers(origin.item);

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
