using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(EventSystem), typeof(InputSystemUIInputModule))]
public class ItemHoverHighlight : MonoBehaviour
{
    [SerializeField, ColorUsage(false)]
    private Color hoverTint = new Color(1f, 0.85f, 0.55f);

    private readonly List<(SpriteRenderer sprite, Color originalColor)> tintedSprites = new();
    private EventSystem eventSystem;
    private InputSystemUIInputModule inputModule;
    private GameObject highlightedItem;

    private void Awake()
    {
        eventSystem = GetComponent<EventSystem>();
        inputModule = GetComponent<InputSystemUIInputModule>();
    }

    private void LateUpdate()
    {
        SetHighlightedItem(GetHoveredItem());
    }

    private GameObject GetHoveredItem()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !Application.isFocused || Cursor.lockState == CursorLockMode.Locked
            || DragAndDropEvents.ActiveDrag != null || EventSystem.current != eventSystem
            || eventSystem.currentInputModule != inputModule || !inputModule.isActiveAndEnabled)
        {
            return null;
        }

        // Use the same camera hit and pointer-down handler as the actual grab.
        RaycastResult hit = inputModule.GetLastRaycastResult(mouse.deviceId);
        if (!hit.isValid || !(hit.module is PhysicsRaycaster)) return null;

        GameObject target = ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit.gameObject);
        if (target == null || !target.TryGetComponent(out DragAndDropEvents drag) || !drag.isActiveAndEnabled
            || !target.TryGetComponent(out ItemMotion motion) || !motion.isActiveAndEnabled || motion.IsHeld)
        {
            return null;
        }

        return target;
    }

    private void SetHighlightedItem(GameObject target)
    {
        if (ReferenceEquals(highlightedItem, target)) return;

        foreach (var (sprite, originalColor) in tintedSprites)
        {
            if (sprite != null) sprite.color = originalColor;
        }
        tintedSprites.Clear();
        highlightedItem = target;

        if (target == null) return;

        foreach (SpriteRenderer sprite in target.GetComponentsInChildren<SpriteRenderer>(true))
        {
            Color originalColor = sprite.color;
            tintedSprites.Add((sprite, originalColor));
            sprite.color = new Color(originalColor.r * hoverTint.r, originalColor.g * hoverTint.g,
                originalColor.b * hoverTint.b, originalColor.a);
        }
    }

    private void OnDisable() => SetHighlightedItem(null);
}
