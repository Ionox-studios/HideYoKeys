using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public sealed class KeyItemPhotos : MonoBehaviour
{
    private const float PopDuration = 0.24f;
    private const float FadeDuration = 5f;

    [Serializable]
    private sealed class KeyItem
    {
        public GameObject item;
        public Sprite sprite;
    }

    [Serializable]
    private sealed class PhotoSlot
    {
        public GameObject frame;
        public Image picture;
    }

    [SerializeField] private NightClock nightClock;
    [SerializeField] private KeyItem[] keyItems;
    [SerializeField] private PhotoSlot[] photoSlots;

    private readonly HashSet<GameObject> discoveredItems = new();

    private void OnEnable() => DragAndDropEvents.ItemGrabbed += Reveal;

    private void OnDisable() => DragAndDropEvents.ItemGrabbed -= Reveal;

    internal bool IsKeyItem(GameObject item) => FindKeyItem(item) != null;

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
        int nextSlot = discoveredItems.Count;
        if (!nightClock.IsPlayingNight || nextSlot >= photoSlots.Length)
            return;

        KeyItem keyItem = FindKeyItem(item.gameObject);
        if (keyItem != null && discoveredItems.Add(keyItem.item))
            StartCoroutine(DevelopPhoto(photoSlots[nextSlot], keyItem.sprite));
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
