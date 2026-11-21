using UnityEngine;

public class DropShadow : MonoBehaviour
{
    [SerializeField] private Renderer shadowPrefab;
    [SerializeField] private LayerMask surfaceLayers;
    
    [SerializeField] private float maxDistance = 20f;
    [SerializeField] private float shadowOffset = 0.1f;

    //Width and hight of the shadow in world Units
    [SerializeField] private float nearSize = 0.5f;
    [SerializeField] private float farSize = 1.5f;
    
    //Height at which the shadow reaches its largest/faintest
    [SerializeField] private float fadeHeight = 5f;

    [SerializeField, Range(0f,1f)]
    private float nearOpacity = 0.5f;

    [SerializeField, Range(0f,1f)]
    private float farOpacity = 0.05f;

    private Renderer shadow;
    private MaterialPropertyBlock properties;


    private void Awake()
    {
        shadow = Instantiate(shadowPrefab);
        properties = new MaterialPropertyBlock();
        shadow.enabled = false;
    }

    private void LateUpdate()
    {
        if (!Physics.Raycast(transform.position, 
                            Vector3.down, 
                            out RaycastHit hit, 
                            maxDistance, 
                            surfaceLayers,
                            QueryTriggerInteraction.Ignore))
        {
            shadow.enabled = false;
            return;
        }
        shadow.enabled = true;

        //Above the surface stops flickering
        shadow.transform.position = hit.point + Vector3.up * shadowOffset;

        //Unity's Quad faces local -Z. Align the with the surface.
        shadow.transform.rotation = 
            Quaternion.FromToRotation(Vector3.back, hit.normal);
        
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
