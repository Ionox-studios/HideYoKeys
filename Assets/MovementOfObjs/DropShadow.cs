using UnityEngine;

public class DropShadow : MonoBehaviour
{
    [SerializeField] private Renderer shadowPrefab;
    [SerializeField] private LayerMask surfaceLayers;
    
    [SerializeField] private float maxDistance = 20f;
    [SerializeField] private float shadowOffset = 0.1f;

    // Shadow width and height in world units.
    [SerializeField] private float nearSize = 0.5f;
    [SerializeField] private float farSize = 1.5f;
    
    // Height at which the shadow reaches its far size and opacity.
    [SerializeField] private float fadeHeight = 5f;

    [SerializeField, Range(0f,1f)]
    private float nearOpacity = 1f;

    [SerializeField, Range(0f,1f)]
    private float farOpacity = 0.95f;

    private Renderer shadow;
    private MaterialPropertyBlock properties;
    private RaycastHit[] surfaceHits = new RaycastHit[8];


    private void Awake()
    {
        shadow = Instantiate(shadowPrefab);
        properties = new MaterialPropertyBlock();
        shadow.enabled = false;
    }

    private void LateUpdate()
    {
        if (!TryFindSurface(out RaycastHit hit))
        {
            shadow.enabled = false;
            return;
        }
        shadow.enabled = true;

        // Unity's quad faces local -Z. Align it to the receiving surface.
        shadow.transform.SetPositionAndRotation(
            hit.point + hit.normal * shadowOffset,
            Quaternion.FromToRotation(Vector3.back, hit.normal));
        
        float heightFraction = 
            Mathf.Clamp01(hit.distance / fadeHeight);
        
        float size = Mathf.Lerp(nearSize, farSize, heightFraction);
        shadow.transform.localScale = new Vector3(size, size, 1f);

        float opacity  = Mathf.Lerp(nearOpacity, farOpacity, heightFraction);

        Color color = new Color(0f, 0f, 0f, opacity);

        //Common color properties for URP and built-in shaders.
        properties.SetColor("_BaseColor", color);
        properties.SetColor("_Color", color);
        shadow.SetPropertyBlock(properties);

    }

    private bool TryFindSurface(out RaycastHit nearestHit)
    {
        Vector3 origin = transform.position;
        int hitCount;
        while (true)
        {
            hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, surfaceHits,
                maxDistance, surfaceLayers, QueryTriggerInteraction.Ignore);

            // A full buffer can omit closer hits.
            if (hitCount < surfaceHits.Length)
                break;

            System.Array.Resize(ref surfaceHits, surfaceHits.Length * 2);
        }

        nearestHit = default;
        float nearestDistance = float.PositiveInfinity;
        for (int i = 0; i < hitCount; i++)
        {
            RaycastHit hit = surfaceHits[i];
            if (hit.distance >= nearestDistance || hit.collider.transform.IsChildOf(transform))
                continue;

            nearestHit = hit;
            nearestDistance = hit.distance;
        }

        return nearestDistance < float.PositiveInfinity;
    }

    private void OnDisable()
    {
        if (shadow != null)
        {
            shadow.enabled = false;
        }
    }
    private void OnDestroy()
    {
        if (shadow != null)
        {
            Destroy(shadow.gameObject);
        }
    }
}
