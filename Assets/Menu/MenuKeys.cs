using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Image))]
public sealed class MenuKeys : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform keys;
    private RectTransform artwork;
    private Vector2 grabOffset;
    private int? dragPointer;

    private void Awake()
    {
        keys = (RectTransform)transform;
        artwork = (RectTransform)keys.parent;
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

        // Store the position in artwork coordinates so it survives a resize.
        Vector2 size = keys.anchorMax - keys.anchorMin;
        Vector2 position = PointerInArtwork(data.position, data.pressEventCamera) - grabOffset;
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
