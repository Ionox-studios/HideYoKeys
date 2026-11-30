using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(BoxCollider))]
public class ScoreZone : MonoBehaviour
{
    public enum ZoneType
    {
        Room,
        Drawer,
        Bonus
    }

    public ZoneType zoneType;
    public int bonusPoints = 25;

    [SerializeField, Tooltip("Camera position used to check visibility in this room.")]
    private Transform visibilityViewpoint;

    internal Transform VisibilityViewpoint => visibilityViewpoint;
    internal Vector3 Center => transform.TransformPoint(box.center);
    internal float Bottom => box.bounds.min.y;

    public static readonly List<ScoreZone> ActiveZones =
        new List<ScoreZone>();

    private BoxCollider box;

    private void Awake()
    {
        box = GetComponent<BoxCollider>();
    }

    private void OnEnable()
    {
        ActiveZones.Add(this);
    }

    private void OnDisable()
    {
        ActiveZones.Remove(this);
    }

    internal static ScoreZone FindRoom(Vector3 position)
    {
        foreach (ScoreZone zone in ActiveZones)
        {
            if (zone.zoneType == ZoneType.Room && zone.Contains(position))
                return zone;
        }

        return null;
    }

    public bool Contains(Vector3 worldPosition)
    {
        Vector3 localPosition =
            transform.InverseTransformPoint(worldPosition);

        Vector3 offset = localPosition - box.center;
        Vector3 halfSize = box.size * 0.5f;

        return Mathf.Abs(offset.x) <= halfSize.x
            && Mathf.Abs(offset.y) <= halfSize.y
            && Mathf.Abs(offset.z) <= halfSize.z;
    }
}
