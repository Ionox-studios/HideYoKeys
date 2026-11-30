using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

[RequireComponent(typeof(GameplayUI))]
public sealed class MurderEnding : MonoBehaviour
{
    private const float FallSeconds = 0.48f;
    private const float FaceDelaySeconds = 1f;
    private const float RedFadeSeconds = 1.2f;
    private static readonly int StainOrigin = Shader.PropertyToID("_StainOrigin");
    private static readonly int StainSpread = Shader.PropertyToID("_StainSpread");

    [SerializeField] private MeshCollider blanket;
    [SerializeField] private Shader stainShader;
    [SerializeField] private SpriteRenderer head;
    [SerializeField] private Sprite deadFace;
    [SerializeField] private NightClock nightClock;
    [SerializeField] private AudioClip reversedDrop;
    [SerializeField] private AudioClip music;
    [SerializeField] private PolaroidEnding polaroids;

    private GameplayUI gameplayUI;
    private Material stain;

    private void Awake() => gameplayUI = GetComponent<GameplayUI>();

    internal void ReplayPolaroids()
    {
        polaroids.FormatOpening("A HAMMER");
        gameplayUI.ShowPolaroidEnding(polaroids, music);
    }

    internal bool TryPlay(DragAndDropEvents item, BoxCollider zone)
    {
        if (!isActiveAndEnabled || !gameplayUI.TryBeginBedroomEnding())
            return false;

        StartCoroutine(Play(item, zone));
        return true;
    }

    private IEnumerator Play(DragAndDropEvents item, BoxCollider zone)
    {
        string itemName = item.name;
        if (itemName.EndsWith("(Clone)", System.StringComparison.Ordinal))
            itemName = itemName.Substring(0, itemName.Length - "(Clone)".Length).TrimEnd();
        if (itemName.StartsWith("KEY", System.StringComparison.Ordinal))
            itemName = itemName.Substring("KEY".Length).TrimStart();
        polaroids.FormatOpening(itemName.ToUpperInvariant());

        Rigidbody body = item.GetComponent<Rigidbody>();
        Renderer spriteRenderer = item.GetComponentInChildren<SpriteRenderer>();
        Bounds sprite = spriteRenderer != null ? spriteRenderer.bounds : body.GetComponentInChildren<Collider>().bounds;
        Vector3 contact = FindBlanketContact(sprite.center, zone.bounds);
        Vector3 spriteOffset = sprite.center - item.transform.position;
        Vector3 end = contact - spriteOffset;
        Vector3 start = item.transform.position;
        start.y = Mathf.Max(start.y, end.y + sprite.extents.y + 0.12f);

        body.isKinematic = true;
        body.detectCollisions = false;
        body.interpolation = RigidbodyInterpolation.None;
        body.position = start;

        for (float elapsed = 0f; elapsed < FallSeconds; elapsed += Time.unscaledDeltaTime)
        {
            float progress = elapsed / FallSeconds;
            body.position = Vector3.Lerp(start, end, progress * progress);
            yield return null;
        }

        body.position = end;
        nightClock.EndNightWithMusic(music);
        if (reversedDrop != null)
        {
            var impactAudio = gameObject.AddComponent<AudioSource>();
            impactAudio.playOnAwake = false;
            impactAudio.PlayOneShot(reversedDrop);
        }
        AddStain(contact);

        Image fade = OverlayLayout.CreateRegion("Bedroom fade", transform, Vector2.zero, Vector2.one)
            .gameObject.AddComponent<Image>();
        fade.raycastTarget = false;
        Color red = polaroids.BackgroundColor;
        fade.color = new Color(red.r, red.g, red.b, 0f);
        const float impactSeconds = FaceDelaySeconds + RedFadeSeconds;
        for (float elapsed = 0f; elapsed < impactSeconds; elapsed += Time.unscaledDeltaTime)
        {
            if (elapsed >= FaceDelaySeconds && head.sprite != deadFace)
                head.sprite = deadFace;
            stain.SetFloat(StainSpread, Mathf.SmoothStep(0f, 1f, elapsed / impactSeconds));
            red.a = Mathf.SmoothStep(0f, 1f, (elapsed - FaceDelaySeconds) / RedFadeSeconds);
            fade.color = red;
            yield return null;
        }

        head.sprite = deadFace;
        gameplayUI.ShowPolaroidEnding(polaroids, music, startMusic: false);
        Destroy(fade.gameObject);
    }

    private Vector3 FindBlanketContact(Vector3 spriteCenter, Bounds zone)
    {
        Bounds sheet = blanket.bounds;
        Vector3 origin = new Vector3(spriteCenter.x, sheet.max.y + 1f, spriteCenter.z);
        float distance = sheet.size.y + 2f;
        if (blanket.Raycast(new Ray(origin, Vector3.down), out RaycastHit hit, distance))
            return hit.point;

        // The trigger extends beyond the blanket. Bring edge drops just inside the sheet.
        const float inset = 0.15f;
        origin.x = Mathf.Clamp(origin.x, Mathf.Max(zone.min.x, sheet.min.x) + inset,
            Mathf.Min(zone.max.x, sheet.max.x) - inset);
        origin.z = Mathf.Clamp(origin.z, Mathf.Max(zone.min.z, sheet.min.z) + inset,
            Mathf.Min(zone.max.z, sheet.max.z) - inset);
        if (blanket.Raycast(new Ray(origin, Vector3.down), out hit, distance))
            return hit.point;

        // The blanket's bounds also include gaps beyond its rounded corners.
        origin.x = zone.center.x;
        origin.z = zone.center.z;
        return blanket.Raycast(new Ray(origin, Vector3.down), out hit, distance) ? hit.point : zone.center;
    }

    private void AddStain(Vector3 contact)
    {
        var overlay = new GameObject("Blanket stain", typeof(MeshFilter), typeof(MeshRenderer));
        overlay.transform.SetParent(blanket.transform, false);
        overlay.GetComponent<MeshFilter>().sharedMesh = blanket.sharedMesh;

        stain = new Material(stainShader);
        stain.SetVector(StainOrigin, contact);
        var renderer = overlay.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = stain;
        renderer.shadowCastingMode = ShadowCastingMode.Off;
        renderer.receiveShadows = false;
    }

    private void OnDestroy()
    {
        if (stain != null)
            Destroy(stain);
    }
}
