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

    private Vector3 originalPosition;
    private ScoreZone originalRoom;

    private bool isDragging;
    private bool isHidden;
    private float nextVisibilityCheck;

    private void Start()
    {
        originalPosition = transform.position;
        originalRoom = FindRoom();

        if (scoringCamera == null)
        {
            scoringCamera = Camera.main;
        }

        if (itemRenderer == null)
        {
            itemRenderer = GetComponentInChildren<Renderer>();
        }

        nextVisibilityCheck = Time.time + 1f;
    }

    private void LateUpdate()
    {
        UpdateDistancePoints();
        UpdateZonePoints();

        if (!isDragging && Time.time >= nextVisibilityCheck)
        {
            isHidden = CheckHidden();

            nextVisibilityCheck =
                Time.time + Mathf.Max(0.1f, visibilityCheckInterval);
        }

        hiddenPoints = 0;

        if (!isDragging && isHidden)
        {
            hiddenPoints = hiddenBonus;
        }

        totalScore = distancePoints
            + drawerPoints
            + zonePoints
            + hiddenPoints;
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

    private void UpdateDistancePoints()
    {
        ScoreZone currentRoom = FindRoom();

        if (originalRoom != null
            && currentRoom != null
            && currentRoom != originalRoom)
        {
            distancePoints = maximumDistancePoints;
            return;
        }

        float distance = Vector3.Distance(
            originalPosition,
            transform.position
        );

        float fraction = Mathf.Clamp01(
            distance / Mathf.Max(0.001f, distanceForMaximum)
        );

        distancePoints = Mathf.RoundToInt(
            fraction * maximumDistancePoints
        );
    }

    private ScoreZone FindRoom()
    {
        foreach (ScoreZone zone in ScoreZone.ActiveZones)
        {
            if (zone.zoneType == ScoreZone.ZoneType.Room
                && zone.Contains(transform.position))
            {
                return zone;
            }
        }

        return null;
    }

    private void UpdateZonePoints()
    {
        drawerPoints = 0;
        zonePoints = 0;

        foreach (ScoreZone zone in ScoreZone.ActiveZones)
        {
            if (!zone.Contains(transform.position))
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

    private bool CheckHidden()
    {
        if (scoringCamera == null || itemRenderer == null)
        {
            return false;
        }

        Bounds bounds = itemRenderer.bounds;

        // Check the center and four points toward the edges.
        Vector3 horizontal =
            scoringCamera.transform.right;

        Vector3 vertical =
            scoringCamera.transform.up;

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

        if (PointCanBeReached(bounds.center, ref anyPointOnScreen))
        {
            return false;
        }

        if (PointCanBeReached(bounds.center + right, ref anyPointOnScreen))
        {
            return false;
        }

        if (PointCanBeReached(bounds.center - right, ref anyPointOnScreen))
        {
            return false;
        }

        if (PointCanBeReached(bounds.center + up, ref anyPointOnScreen))
        {
            return false;
        }

        if (PointCanBeReached(bounds.center - up, ref anyPointOnScreen))
        {
            return false;
        }

        // Being outside the camera view doesn't earn hidden points.
        return anyPointOnScreen;
    }

    private bool PointCanBeReached(
        Vector3 point,
        ref bool anyPointOnScreen)
    {
        Vector3 viewport =
            scoringCamera.WorldToViewportPoint(point);

        if (viewport.z <= scoringCamera.nearClipPlane
            || viewport.z >= scoringCamera.farClipPlane
            || viewport.x < 0f
            || viewport.x > 1f
            || viewport.y < 0f
            || viewport.y > 1f)
        {
            return false;
        }

        anyPointOnScreen = true;

        // ViewportPointToRay also handles an orthographic camera.
        Ray ray = scoringCamera.ViewportPointToRay(
            new Vector3(viewport.x, viewport.y, 0f)
        );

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