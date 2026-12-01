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
    private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
    private static readonly int ColorId = Shader.PropertyToID("_Color");

    [SerializeField, ColorUsage(false)]
    private Color hoverTint = new Color(1f, 0.85f, 0.55f);
    [SerializeField] private AudioClip hoverClick;

    private readonly List<(SpriteRenderer sprite, Color originalColor)> tintedSprites = new();
    private readonly List<(MeshRenderer renderer, int materialIndex, MaterialPropertyBlock original)> tintedMeshes = new();
    private EventSystem eventSystem;
    private InputSystemUIInputModule inputModule;
    private AudioSource hoverAudio;
    private MaterialPropertyBlock hoverProperties;
    private GameObject hoveredItem;
    private GameObject highlightedItem;
    private bool highlightedOpenable;
    private float nextHoverClickTime;

    private void Awake()
    {
        eventSystem = GetComponent<EventSystem>();
        inputModule = GetComponent<InputSystemUIInputModule>();
        hoverProperties = new MaterialPropertyBlock();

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
        GameObject clickTarget = GetHoverClickTarget(hit, out GameObject openableVisual);
        SetHighlightedItem(openableVisual != null ? openableVisual : draggable, openableVisual != null);

        GameObject target = draggable != null ? draggable : clickTarget;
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

    private static GameObject GetHoverClickTarget(GameObject hit, out GameObject openableVisual)
    {
        openableVisual = null;
        if (hit == null) return null;

        GameObject target = ExecuteEvents.GetEventHandler<IPointerClickHandler>(hit);
        if (target == null) return null;

        if (target.TryGetComponent(out ClickToOpen clickToOpen) && clickToOpen.isActiveAndEnabled)
            openableVisual = clickToOpen.HoverVisual;
        else if (target.TryGetComponent(out OfficeDoorInteraction officeDoor) && officeDoor.isActiveAndEnabled)
            openableVisual = officeDoor.HoverVisual;
        else if (!target.TryGetComponent(out ClickToShowNote noteTarget) || !noteTarget.isActiveAndEnabled)
            return null;

        return target;
    }

    private void SetHighlightedItem(GameObject target, bool isOpenable = false)
    {
        if (ReferenceEquals(highlightedItem, target) && highlightedOpenable == isOpenable) return;

        foreach (var (sprite, originalColor) in tintedSprites)
        {
            if (sprite != null) sprite.color = originalColor;
        }
        tintedSprites.Clear();

        foreach (var (renderer, materialIndex, original) in tintedMeshes)
        {
            if (renderer != null) renderer.SetPropertyBlock(original, materialIndex);
        }
        tintedMeshes.Clear();
        highlightedItem = target;
        highlightedOpenable = isOpenable;

        if (target == null) return;

        foreach (SpriteRenderer sprite in target.GetComponentsInChildren<SpriteRenderer>(!isOpenable))
        {
            Color originalColor = sprite.color;
            tintedSprites.Add((sprite, originalColor));
            sprite.color = Tint(originalColor);
        }

        if (isOpenable)
            TintMeshes(target);
    }

    private void TintMeshes(GameObject target)
    {
        MeshRenderer[] renderers = target.TryGetComponent(out HoverMeshTargets meshTargets)
            ? meshTargets.Renderers
            : target.GetComponentsInChildren<MeshRenderer>();
        if (renderers == null) return;

        foreach (MeshRenderer renderer in renderers)
        {
            if (renderer == null || !renderer.gameObject.activeInHierarchy) continue;

            Material[] materials = renderer.sharedMaterials;
            for (int i = 0; i < materials.Length; i++)
            {
                Material material = materials[i];
                if (material == null) continue;

                int colorId = material.HasProperty(BaseColorId) ? BaseColorId : ColorId;
                if (!material.HasProperty(colorId)) continue;

                renderer.GetPropertyBlock(hoverProperties, i);
                MaterialPropertyBlock original = null;
                if (hoverProperties.isEmpty)
                {
                    // Use the renderer-wide properties when this material has no override.
                    renderer.GetPropertyBlock(hoverProperties);
                }
                else
                {
                    original = new MaterialPropertyBlock();
                    renderer.GetPropertyBlock(original, i);
                }

                Color color = hoverProperties.HasColor(colorId)
                    ? hoverProperties.GetColor(colorId)
                    : material.GetColor(colorId);
                hoverProperties.SetColor(colorId, Tint(color));
                renderer.SetPropertyBlock(hoverProperties, i);
                tintedMeshes.Add((renderer, i, original));
            }
        }
    }

    private Color Tint(Color color) => new Color(color.r * hoverTint.r, color.g * hoverTint.g,
        color.b * hoverTint.b, color.a);

    private void OnDisable()
    {
        hoveredItem = null;
        SetHighlightedItem(null);
    }
}
