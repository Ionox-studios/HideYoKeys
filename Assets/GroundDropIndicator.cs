using UnityEngine;

#if UNITY_EDITOR
using UnityEditor;
#endif

public class GroundDropIndicator : MonoBehaviour
{
#if UNITY_EDITOR
    [Tooltip("Only show when the object is actively selected in the Scene view.")]
    public bool onlyWhenSelected = false;
    public Color indicatorColor = new Color(0f, 1f, 1f, 0.8f); // Cyan
    public float discRadius = 0.35f;
    public LayerMask groundMask = ~0; // Hits everything by default

    private void OnDrawGizmos()
    {
        if (!onlyWhenSelected) DrawIndicator();
    }

    private void OnDrawGizmosSelected()
    {
        if (onlyWhenSelected) DrawIndicator();
    }

    private void DrawIndicator()
    {
        Vector3 startPos = transform.position;
        Vector3 groundPos = new Vector3(startPos.x, 0f, startPos.z); // Fallback to Y = 0 plane
        Vector3 groundNormal = Vector3.up;

        // Raycast down to find the actual floor/terrain collider underneath
        if (Physics.Raycast(startPos, Vector3.down, out RaycastHit hit, 500f, groundMask, QueryTriggerInteraction.Ignore))
        {
            // Ignore self if the object has its own collider
            if (hit.transform != transform && !hit.transform.IsChildOf(transform))
            {
                groundPos = hit.point;
                groundNormal = hit.normal;
            }
        }

        Gizmos.color = indicatorColor;
        Gizmos.DrawLine(startPos, groundPos);

        // Draw a flat ring and crosshair disc on the XZ contact point
        Handles.color = indicatorColor;
        Handles.DrawWireDisc(groundPos, groundNormal, discRadius);
        
        Color fill = indicatorColor;
        fill.a = 0.2f;
        Handles.color = fill;
        Handles.DrawSolidDisc(groundPos, groundNormal, discRadius);
    }
#endif
}