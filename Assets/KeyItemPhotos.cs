using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public sealed class KeyItemPhotos : MonoBehaviour
{
    private const float PhotoLayoutReferenceWidth = 1404f;
    private const float PhotoLayoutReferenceHeight = 544f;
    private const float TopHudStackHeight = 331f;
    private const float PopDuration = 0.24f;
    private const float FadeDuration = 5f;

    [Serializable]
    private sealed class KeyItem
    {
        public GameObject item;
        public Sprite sprite;
        public string caption;
        public UnityEvent onDiscovered;
    }

    [Serializable]
    private sealed class PhotoSlot
    {
        public GameObject frame;
        public Image picture;
    }

    [SerializeField] private NightClock nightClock;
    [SerializeField] private Font captionFont;
    [SerializeField] private Shader keyItemGlowShader;
    [SerializeField] private KeyItem[] keyItems;
    [SerializeField] private PhotoSlot[] photoSlots;
    [SerializeField] private RectTransform leftPhotos;
    [SerializeField] private RectTransform rightPhotos;

    private readonly HashSet<GameObject> discoveredItems = new();
    private readonly Dictionary<GameObject, GameObject> glowingItems = new();
    private Mesh glowQuad;
    private Material glowMaterial;
    private bool remainingKeyItemsRevealed;

    private void OnEnable()
    {
        FitPhotoLayout();
        DragAndDropEvents.ItemGrabbed += Reveal;
    }

    private void OnDisable() => DragAndDropEvents.ItemGrabbed -= Reveal;

    private void OnRectTransformDimensionsChange() => FitPhotoLayout();

    private void FitPhotoLayout()
    {
        // Both sides use the same photo size and scale from their own anchors.
        if (transform is RectTransform layout && leftPhotos != null && rightPhotos != null)
        {
            float widthScale = layout.rect.width / PhotoLayoutReferenceWidth;
            float heightScale = (layout.rect.height - TopHudStackHeight) / PhotoLayoutReferenceHeight;
            float scale = Mathf.Max(0f, Mathf.Min(widthScale, heightScale));
            var groupScale = new Vector3(scale, scale, 1f);
            leftPhotos.localScale = groupScale;
            rightPhotos.localScale = groupScale;
        }
    }

    internal bool IsKeyItem(GameObject item) => FindKeyItem(item) != null;
    internal bool HasDiscovered(GameObject item) => discoveredItems.Contains(item);

    private KeyItem FindKeyItem(GameObject item)
    {
        foreach (KeyItem keyItem in keyItems)
        {
            if (keyItem.item == item)
                return keyItem;
        }

        return null;
    }

    private void Reveal(DragAndDropEvents item)
    {
        if (!nightClock.IsPlayingNight)
            return;

        KeyItem keyItem = FindKeyItem(item.gameObject);
        if (keyItem == null || !discoveredItems.Add(keyItem.item))
            return;

        if (glowingItems.Remove(keyItem.item, out GameObject glow))
            Destroy(glow);

        int slotIndex = discoveredItems.Count - 1;
        if (slotIndex < photoSlots.Length)
        {
            PhotoSlot slot = photoSlots[slotIndex];
            if (!string.IsNullOrEmpty(keyItem.caption))
                WriteCaption(slot, keyItem.caption);
            StartCoroutine(DevelopPhoto(slot, keyItem.sprite));
        }

        keyItem.onDiscovered?.Invoke();
    }

    public void RevealRemainingKeyItems()
    {
        if (remainingKeyItemsRevealed)
            return;

        remainingKeyItemsRevealed = true;

        foreach (KeyItem keyItem in keyItems)
        {
            if (keyItem.item == null || discoveredItems.Contains(keyItem.item))
                continue;

            GameObject glow = CreateGlow(keyItem.item);
            if (glow != null)
                glowingItems.Add(keyItem.item, glow);
        }
    }

    internal GameObject CreateGlow(GameObject item, Color? color = null)
    {
        if (keyItemGlowShader == null)
            return null;

        SpriteRenderer source = item.GetComponentInChildren<SpriteRenderer>(true);
        if (source == null || source.sprite == null)
            return null;

        if (glowMaterial == null)
        {
            glowMaterial = new Material(keyItemGlowShader);
            glowQuad = new Mesh { name = "Key item glow quad" };
            glowQuad.vertices = new[] { Vector3.zero, Vector3.right, Vector3.up, Vector3.right + Vector3.up };
            glowQuad.uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one };
            glowQuad.triangles = new[] { 0, 2, 1, 2, 3, 1 };
            glowQuad.RecalculateBounds();
        }

        Sprite sprite = source.sprite;
        Rect rect = sprite.rect;
        Texture2D texture = sprite.texture;
        float padding = 0.10f * Mathf.Min(rect.width, rect.height);
        Vector2 size = (rect.size + Vector2.one * (2f * padding)) / sprite.pixelsPerUnit;
        Vector2 origin = (-sprite.pivot - Vector2.one * padding) / sprite.pixelsPerUnit;
        var flip = new Vector2(source.flipX ? -1f : 1f, source.flipY ? -1f : 1f);

        var glow = new GameObject("Key item glow", typeof(MeshFilter), typeof(MeshRenderer));
        glow.layer = source.gameObject.layer;
        glow.transform.SetParent(source.transform, false);
        glow.transform.localPosition = Vector2.Scale(origin, flip);
        glow.transform.localScale = new Vector3(size.x * flip.x, size.y * flip.y, 1f);
        glow.GetComponent<MeshFilter>().sharedMesh = glowQuad;

        var properties = new MaterialPropertyBlock();
        properties.SetTexture("_MainTex", texture);
        properties.SetVector("_SpriteRect", new Vector4(rect.x / texture.width, rect.y / texture.height,
            rect.width / texture.width, rect.height / texture.height));
        properties.SetVector("_Feather", new Vector4(padding / rect.width, padding / rect.height, 0f, 0f));
        if (color.HasValue)
            properties.SetColor("_GlowColor", color.Value);

        MeshRenderer renderer = glow.GetComponent<MeshRenderer>();
        renderer.sharedMaterial = glowMaterial;
        renderer.sortingLayerID = source.sortingLayerID;
        renderer.sortingOrder = source.sortingOrder - 1;
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        renderer.SetPropertyBlock(properties);
        return glow;
    }

    private void OnDestroy()
    {
        foreach (GameObject glow in glowingItems.Values)
            Destroy(glow);
        Destroy(glowQuad);
        Destroy(glowMaterial);
    }

    private void WriteCaption(PhotoSlot slot, string caption)
    {
        RectTransform label = OverlayLayout.CreateRegion("Caption", slot.frame.transform, Vector2.zero, Vector2.right);
        label.offsetMin = new Vector2(4f, 1f);
        label.offsetMax = new Vector2(-4f, 18f);

        Text handwriting = label.gameObject.AddComponent<Text>();
        handwriting.font = captionFont;
        handwriting.text = caption;
        handwriting.color = new Color32(28, 14, 13, 255);
        handwriting.alignment = TextAnchor.MiddleCenter;
        handwriting.resizeTextForBestFit = true;
        handwriting.resizeTextMinSize = 10;
        handwriting.resizeTextMaxSize = 15;
        handwriting.raycastTarget = false;
    }

    private static IEnumerator DevelopPhoto(PhotoSlot slot, Sprite sprite)
    {
        Transform frameTransform = slot.frame.transform;
        Vector3 restingScale = frameTransform.localScale;
        Color developedColor = slot.picture.color;
        Color pictureColor = developedColor;
        pictureColor.a = 0f;

        slot.picture.sprite = sprite;
        slot.picture.color = pictureColor;
        frameTransform.localScale = restingScale * 0.86f;
        slot.frame.SetActive(true);

        for (float elapsed = 0f; elapsed < PopDuration;)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            float progress = Mathf.Clamp01(elapsed / PopDuration);
            float scale = Mathf.Lerp(0.86f, 1f, progress) + 0.16f * Mathf.Sin(progress * Mathf.PI);
            frameTransform.localScale = restingScale * scale;
        }
        frameTransform.localScale = restingScale;

        for (float elapsed = 0f; elapsed < FadeDuration;)
        {
            yield return null;
            elapsed += Time.unscaledDeltaTime;
            pictureColor.a = Mathf.SmoothStep(0f, developedColor.a, elapsed / FadeDuration);
            slot.picture.color = pictureColor;
        }
    }
}
