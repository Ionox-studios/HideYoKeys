using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform))]
public sealed class GrabbedItemPreview : MonoBehaviour
{
    private RectTransform slot;
    private Image preview;

    private void Awake()
    {
        slot = (RectTransform)transform;
        var center = new Vector2(0.5f, 0.5f);
        RectTransform display = OverlayLayout.CreateRegion("Sprite", slot, center, center);
        preview = display.gameObject.AddComponent<Image>();
        preview.raycastTarget = false;
        preview.enabled = false;
    }

    private void OnEnable() => DragAndDropEvents.ItemGrabbed += Show;
    private void OnDisable() => DragAndDropEvents.ItemGrabbed -= Show;

    private void Show(DragAndDropEvents item)
    {
        foreach (SpriteRenderer renderer in item.GetComponentsInChildren<SpriteRenderer>())
        {
            if (!renderer.enabled || renderer.sprite == null)
                continue;

            SetSprite(renderer, item.DragCamera);
            return;
        }

        preview.sprite = null;
        preview.enabled = false;
    }

    private void SetSprite(SpriteRenderer renderer, Camera camera)
    {
        Vector3 right = Quaternion.Inverse(camera.transform.rotation) * renderer.transform.right;
        float angle = Mathf.Atan2(right.y, right.x);

        // Fit the rotated asset rectangle into the HUD slot using a uniform scale.
        Vector2 spriteSize = renderer.sprite.rect.size;
        float cos = Mathf.Abs(Mathf.Cos(angle));
        float sin = Mathf.Abs(Mathf.Sin(angle));
        float width = spriteSize.x * cos + spriteSize.y * sin;
        float height = spriteSize.x * sin + spriteSize.y * cos;
        float scale = Mathf.Min(slot.rect.width / width, slot.rect.height / height);

        RectTransform display = preview.rectTransform;
        display.sizeDelta = spriteSize * scale;
        display.localRotation = Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg);
        display.localScale = new Vector3(renderer.flipX ? -1f : 1f, renderer.flipY ? -1f : 1f, 1f);
        preview.sprite = renderer.sprite;
        preview.enabled = true;
    }
}
