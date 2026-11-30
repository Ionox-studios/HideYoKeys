using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class MenuKeys : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    // The opening of the coffee mug in normalized title artwork coordinates.
    private static readonly Vector2 CoffeeCenter = new(0.825f, 0.877f);
    private static readonly Vector2 CoffeeRadius = new(0.078f, 0.050f);

    private RectTransform keys;
    private RectTransform artwork;
    private MainMenu menu;
    private Vector2 grabOffset;
    private int? dragPointer;

    private void Awake()
    {
        keys = (RectTransform)transform;
        artwork = (RectTransform)keys.parent;
        menu = GetComponentInParent<MainMenu>();
        GetComponent<Image>().alphaHitTestMinimumThreshold = 0.15f;
    }

    public void OnBeginDrag(PointerEventData data)
    {
        if (dragPointer.HasValue || data.button != PointerEventData.InputButton.Left)
            return;

        dragPointer = data.pointerId;
        grabOffset = PointerInArtwork(data.pressPosition, data.pressEventCamera) - keys.anchorMin;
    }

    public void OnDrag(PointerEventData data)
    {
        if (dragPointer != data.pointerId || data.button != PointerEventData.InputButton.Left)
            return;

        Vector2 pointer = PointerInArtwork(data.position, data.pressEventCamera);
        Vector2 coffeeOffset = (pointer - CoffeeCenter) / CoffeeRadius;
        if (coffeeOffset.sqrMagnitude <= 1f && menu != null)
        {
            menu.UnlockGallery();
            gameObject.SetActive(false);
            return;
        }

        // Store the position in artwork coordinates so it survives a resize.
        Vector2 size = keys.anchorMax - keys.anchorMin;
        Vector2 position = pointer - grabOffset;
        position.x = Mathf.Clamp(position.x, 0f, 1f - size.x);
        position.y = Mathf.Clamp(position.y, 0f, 1f - size.y);
        keys.anchorMin = position;
        keys.anchorMax = position + size;
    }

    public void OnEndDrag(PointerEventData data)
    {
        if (dragPointer == data.pointerId && data.button == PointerEventData.InputButton.Left)
            dragPointer = null;
    }

    private void OnDisable()
    {
        dragPointer = null;
    }

    private Vector2 PointerInArtwork(Vector2 screenPosition, Camera eventCamera)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(artwork, screenPosition, eventCamera,
            out Vector2 localPosition);
        return Rect.PointToNormalized(artwork.rect, localPosition);
    }
}
