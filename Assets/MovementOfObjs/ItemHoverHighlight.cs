using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

[DisallowMultipleComponent]
[RequireComponent(typeof(EventSystem), typeof(InputSystemUIInputModule))]
public class ItemHoverHighlight : MonoBehaviour
{
    private const float HoverClickCooldown = 0.2f;

    [SerializeField, ColorUsage(false)]
    private Color hoverTint = new Color(1f, 0.85f, 0.55f);
    [SerializeField] private AudioClip hoverClick;

    private readonly List<(SpriteRenderer sprite, Color originalColor)> tintedSprites = new();
    private EventSystem eventSystem;
    private InputSystemUIInputModule inputModule;
    private AudioSource hoverAudio;
    private GameObject hoveredItem;
    private GameObject highlightedItem;
    private float nextHoverClickTime;

    private void Awake()
    {
        eventSystem = GetComponent<EventSystem>();
        inputModule = GetComponent<InputSystemUIInputModule>();

        if (hoverClick != null)
        {
            hoverAudio = gameObject.AddComponent<AudioSource>();
            hoverAudio.playOnAwake = false;
            hoverAudio.spatialBlend = 0f;
        }
    }

    private void LateUpdate()
    {
        GameObject hit = GetHoverHit();
        GameObject draggable = GetDraggableItem(hit);
        SetHighlightedItem(draggable);

        GameObject target = draggable;
        if (target == null && hit != null)
        {
            GameObject clickTarget = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
            if (clickTarget != null &&
                (clickTarget.TryGetComponent(out ClickToOpen clickToOpen) && clickToOpen.isActiveAndEnabled
                 || clickTarget.TryGetComponent(out OfficeDoorInteraction officeDoor) && officeDoor.isActiveAndEnabled
                 || clickTarget.TryGetComponent(out ClickToShowNote noteTarget) && noteTarget.isActiveAndEnabled))
            {
                target = clickTarget;
            }
        }

        if (ReferenceEquals(hoveredItem, target)) return;
        hoveredItem = target;

        if (target != null && hoverAudio != null && hoverClick != null && Time.unscaledTime >= nextHoverClickTime)
        {
            hoverAudio.PlayOneShot(hoverClick);
            nextHoverClickTime = Time.unscaledTime + HoverClickCooldown;
        }
    }

    private GameObject GetHoverHit()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null || !Application.isFocused || Cursor.lockState == CursorLockMode.Locked
            || DragAndDropEvents.ActiveDrag != null || EventSystem.current != eventSystem
            || eventSystem.currentInputModule != inputModule || !inputModule.isActiveAndEnabled)
        {
            return null;
        }

        // Use the same camera hit as the interaction handlers.
        RaycastResult hit = inputModule.GetLastRaycastResult(mouse.deviceId);
        return hit.isValid && hit.module is PhysicsRaycaster ? hit.gameObject : null;
    }

    private static GameObject GetDraggableItem(GameObject hit)
    {
        if (hit == null) return null;

        GameObject target = ExecuteEvents.GetEventHandler<IPointerDownHandler>(hit);
        if (target == null || !target.TryGetComponent(out DragAndDropEvents drag) || !drag.isActiveAndEnabled
            || drag.IsFurnitureLocked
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

    private void OnDisable()
    {
        hoveredItem = null;
        SetHighlightedItem(null);
    }
}
