using System.Collections.Generic;
using UnityEngine;

public class ItemScore : MonoBehaviour
{
    [Header("Distance")]
    public int maximumDistancePoints = 100;
    public float distanceForMaximum = 5f;

    [Header("Bonuses")]
    public int drawerBonus = 25;
    public int hiddenBonus = 25;

    [Header("Visibility")]
    public Camera scoringCamera;

    [Tooltip("Layers containing objects that can block the item.")]
    public LayerMask blockingLayers = Physics.DefaultRaycastLayers;

    public float visibilityCheckInterval = 1f;

    [Tooltip("Assign the item's sprite or mesh renderer.")]
    public Renderer itemRenderer;

    [Header("Current score — calculated during play")]
    public int distancePoints;
    public int drawerPoints;
    public int zonePoints;
    public int hiddenPoints;
    public int totalScore;

    private bool hasDayStart;
    private Rigidbody body;
    private Vector3 dayStartPosition;
    private ScoreZone dayStartRoom;
    private readonly HashSet<ScoreZone> dayStartZones = new();
    private bool startedHidden;

    private bool isDragging;
    private bool isHidden;
    private float nextVisibilityCheck;

    // An interpolated transform can still show the previous pose just after an overnight return.
    internal Vector3 ScoringPosition => body != null ? body.position : transform.position;
    internal ScoreZone CurrentRoom => ScoreZone.FindRoom(ScoringPosition);

    private void Start()
    {
        if (!hasDayStart)
        {
            CaptureDayStart();
        }
    }

    public void CaptureDayStart() => CaptureDayStart(false);

    internal void CaptureDayStart(bool storedInClosedFurniture)
    {
        body = GetComponent<Rigidbody>();
        if (scoringCamera == null)
        {
            scoringCamera = Camera.main;
        }

        if (itemRenderer == null)
        {
            itemRenderer = GetComponentInChildren<Renderer>(true);
        }

        hasDayStart = true;
        dayStartPosition = ScoringPosition;
        dayStartRoom = ScoreZone.FindRoom(dayStartPosition);
        dayStartZones.Clear();
        foreach (ScoreZone zone in ScoreZone.ActiveZones)
        {
            if (zone.zoneType != ScoreZone.ZoneType.Room && zone.Contains(dayStartPosition))
            {
                dayStartZones.Add(zone);
            }
        }

        startedHidden = gameObject.activeInHierarchy
            && (storedInClosedFurniture || CheckHidden(scoringCamera, dayStartRoom?.VisibilityViewpoint));
        isHidden = startedHidden;
        nextVisibilityCheck = Time.time + Mathf.Max(0.1f, visibilityCheckInterval);

        distancePoints = drawerPoints = zonePoints = hiddenPoints = totalScore = 0;
    }

    private void LateUpdate()
    {
        Vector3 position = ScoringPosition;
        ScoreZone currentRoom = ScoreZone.FindRoom(position);
        UpdateDistancePoints(position, currentRoom);
        UpdateZonePoints(position);

        if (!isDragging && Time.time >= nextVisibilityCheck)
        {
            isHidden = CheckHidden(scoringCamera, currentRoom?.VisibilityViewpoint);

            nextVisibilityCheck =
                Time.time + Mathf.Max(0.1f, visibilityCheckInterval);
        }

        UpdateTotal(position, isHidden, false);
    }

    internal int GetNightScore(bool storedInClosedFurniture)
    {
        Vector3 position = ScoringPosition;
        ScoreZone currentRoom = ScoreZone.FindRoom(position);
        UpdateDistancePoints(position, currentRoom);
        UpdateZonePoints(position);
        bool hidden = storedInClosedFurniture || CheckHidden(scoringCamera, currentRoom?.VisibilityViewpoint);
        UpdateTotal(position, hidden, storedInClosedFurniture);
        return totalScore;
    }

    private void UpdateTotal(Vector3 position, bool hidden, bool storedInClosedFurniture)
    {
        hiddenPoints = !isDragging && hidden && !startedHidden
            && (storedInClosedFurniture || position != dayStartPosition) ? hiddenBonus : 0;
        totalScore = distancePoints + drawerPoints + zonePoints + hiddenPoints;
    }

    public void BeginDrag()
    {
        isDragging = true;
        isHidden = false;
        hiddenPoints = 0;
    }

    public void EndDrag()
    {
        isDragging = false;

        // Give the item one second to settle.
        nextVisibilityCheck = Time.time + 1f;
    }

    private void UpdateDistancePoints(Vector3 position, ScoreZone currentRoom)
    {
        if (dayStartRoom != null
            && currentRoom != null
            && currentRoom != dayStartRoom)
        {
            distancePoints = maximumDistancePoints;
            return;
        }

        float distance = Vector3.Distance(dayStartPosition, position);

        float fraction = Mathf.Clamp01(
            distance / Mathf.Max(0.001f, distanceForMaximum)
        );

        distancePoints = Mathf.RoundToInt(
            fraction * maximumDistancePoints
        );
    }

    private void UpdateZonePoints(Vector3 position)
    {
        drawerPoints = 0;
        zonePoints = 0;

        foreach (ScoreZone zone in ScoreZone.ActiveZones)
        {
            if (dayStartZones.Contains(zone) || !zone.Contains(position))
            {
                continue;
            }

            if (zone.zoneType == ScoreZone.ZoneType.Drawer)
            {
                drawerPoints = drawerBonus;
            }

            if (zone.zoneType == ScoreZone.ZoneType.Bonus)
            {
                zonePoints += zone.bonusPoints;
            }
        }
    }

    internal bool CheckHidden(Camera camera, Transform viewpoint)
    {
        if (camera == null)
        {
            camera = scoringCamera;
        }

        if (camera == null || itemRenderer == null)
        {
            return false;
        }

        Bounds bounds = itemRenderer.bounds;
        // Use the room's camera position without moving the gameplay camera.
        Vector3 cameraOffset = viewpoint != null
            ? viewpoint.position - camera.transform.position
            : Vector3.zero;

        // Check the center and four points toward the edges.
        Vector3 horizontal =
            camera.transform.right;

        Vector3 vertical =
            camera.transform.up;

        Vector3 extents = bounds.extents;

        float horizontalSize =
            Mathf.Abs(horizontal.x) * extents.x
            + Mathf.Abs(horizontal.y) * extents.y
            + Mathf.Abs(horizontal.z) * extents.z;

        float verticalSize =
            Mathf.Abs(vertical.x) * extents.x
            + Mathf.Abs(vertical.y) * extents.y
            + Mathf.Abs(vertical.z) * extents.z;

        Vector3 right = horizontal * horizontalSize * 0.7f;
        Vector3 up = vertical * verticalSize * 0.7f;

        bool anyPointOnScreen = false;

        if (PointCanBeReached(bounds.center, camera, cameraOffset, ref anyPointOnScreen))
        {
            return false;
        }

        if (PointCanBeReached(bounds.center + right, camera, cameraOffset, ref anyPointOnScreen))
        {
            return false;
        }

        if (PointCanBeReached(bounds.center - right, camera, cameraOffset, ref anyPointOnScreen))
        {
            return false;
        }

        if (PointCanBeReached(bounds.center + up, camera, cameraOffset, ref anyPointOnScreen))
        {
            return false;
        }

        if (PointCanBeReached(bounds.center - up, camera, cameraOffset, ref anyPointOnScreen))
        {
            return false;
        }

        // Being outside the camera view doesn't earn hidden points.
        return anyPointOnScreen;
    }

    private bool PointCanBeReached(
        Vector3 point,
        Camera camera,
        Vector3 cameraOffset,
        ref bool anyPointOnScreen)
    {
        Vector3 viewport =
            camera.WorldToViewportPoint(point - cameraOffset);

        if (viewport.z <= camera.nearClipPlane
            || viewport.z >= camera.farClipPlane
            || viewport.x < 0f
            || viewport.x > 1f
            || viewport.y < 0f
            || viewport.y > 1f)
        {
            return false;
        }

        anyPointOnScreen = true;

        // ViewportPointToRay also handles an orthographic camera.
        Ray ray = camera.ViewportPointToRay(
            new Vector3(viewport.x, viewport.y, 0f)
        );
        ray.origin += cameraOffset;

        float distance = Vector3.Distance(ray.origin, point);

        RaycastHit[] hits = Physics.RaycastAll(
            ray,
            distance,
            blockingLayers,
            QueryTriggerInteraction.Ignore
        );

        foreach (RaycastHit hit in hits)
        {
            // Ignore this item's own colliders.
            if (hit.collider.transform.IsChildOf(transform))
            {
                continue;
            }

            return false;
        }

        return true;
    }
}
