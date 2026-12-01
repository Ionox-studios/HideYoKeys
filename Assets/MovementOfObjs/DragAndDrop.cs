using System.Collections.Generic;
using System.Diagnostics.Tracing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;

public class DragAndDropEvents : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private Vector3 worldOffset;
    private Plane dragPlane;
    Camera cam;
    private bool verticalMode; 

    private ItemMotion itemMotion;
    private readonly List<Vector3> contactNormals = new();
    
    [SerializeField] private float collisionGap = 10f;
    [SerializeField, TextArea] private string itemDescription;

    public static DragAndDropEvents ActiveDrag { get; private set; }
    internal bool IsFurnitureLocked { get; set; }
    internal int LastDropFrame { get; private set; } = -1;
    internal Camera DragCamera => cam;
    internal static event System.Action<DragAndDropEvents, string> NoteRequested;
    internal static event System.Action<DragAndDropEvents> ItemGrabbed;

    private Vector2 lastPointerPosition;
    private GameCursor gameCursor;
    private PointerEventData.InputButton capturedButton;
    private int pointerRebaseFrame;

    void Start()
    {
        itemMotion = GetComponent<ItemMotion>();
        cam = Camera.main;
    }

    internal static bool ShiftHeld()
    {
        return Keyboard.current?.shiftKey.isPressed == true;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsFurnitureLocked || ActiveDrag != null || PlayerEnergy.Active?.CanStartAction == false)
            return;

        Vector3 grabPoint = eventData.pointerCurrentRaycast.worldPosition;
        itemMotion.BeginGrab(grabPoint);
        if (!itemMotion.IsHeld)
            return;

        ActiveDrag = this;
        LastDropFrame = -1;
        SoundMeter.Active?.PlayPickupSound();
        if (!string.IsNullOrEmpty(itemDescription))
            NoteRequested?.Invoke(this, itemDescription);
        ItemGrabbed?.Invoke(this);

        lastPointerPosition = eventData.position;
        contactNormals.Clear();

         verticalMode = ShiftHeld();

        // Create the horizontal XZ plane at the object's current Y height such a hack lol
        ResetHorizontalDrag(eventData.position);
        if (eventData is ExtendedPointerEventData { device: Mouse mouse }
            && EventSystem.current.TryGetComponent(out GameCursor cursor)
            && cursor.Capture(mouse, lastPointerPosition))
        {
            gameCursor = cursor;
            capturedButton = eventData.button;
            pointerRebaseFrame = Time.frameCount;
        }

        ItemScore score = GetComponent<ItemScore>();

        if (score != null)
        {
            score.BeginDrag();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (!itemMotion.IsHeld) return;
        if (gameCursor != null && eventData.button != capturedButton) return;
        LastDropFrame = Time.frameCount;
        ReleaseDrag();
    }

    public void CancelDrag() => FinishDrag(false);

    internal void ReleaseDrag() => FinishDrag(true);

    private void FinishDrag(bool alignMouse)
    {
        itemMotion.EndGrab();

        if (gameCursor != null)
        {
            gameCursor.Release(alignMouse);
            gameCursor = null;
        }

        if (ActiveDrag == this)
        {
            ActiveDrag = null;
        }
        ItemScore score = GetComponent<ItemScore>();

        if (score != null)
        {
            score.EndDrag();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (itemMotion.IsHeld && gameCursor == null) DragTo(eventData.position);
    }

    private void LateUpdate()
    {
        if (gameCursor == null || pointerRebaseFrame == Time.frameCount) return;

        Mouse mouse = gameCursor.CapturedMouse;
        if (mouse == null || !mouse.added || Cursor.lockState != CursorLockMode.Locked)
        {
            FinishDrag(false);
            return;
        }

        Vector2 delta = mouse.delta.ReadValue();
        if (delta != Vector2.zero)
        {
            Vector2 position = lastPointerPosition + delta;
            position.x = Mathf.Clamp(position.x, 0f, Screen.width - 1f);
            position.y = Mathf.Clamp(position.y, 0f, Screen.height - 1f);
            DragTo(position);
        }

        gameCursor.Position = cam.WorldToScreenPoint(itemMotion.RenderedGrabWorldPosition);
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused && gameCursor != null) FinishDrag(false);
    }

    private void OnDisable()
    {
        if (ActiveDrag == this) FinishDrag(false);
    }

    private void DragTo(Vector2 pointerPosition)
    {
        lastPointerPosition = pointerPosition;

        bool shiftHeld = ShiftHeld();

        if (shiftHeld != verticalMode)
        {
            verticalMode = shiftHeld;
            ResetHorizontalDrag(pointerPosition);
            return;
        }

        Ray ray = cam.ScreenPointToRay(pointerPosition);

        if (!dragPlane.Raycast(ray, out float distance))
        {
            return;
        }
        
        Vector3 pointerWorld = ray.GetPoint(distance);
        Vector3 target = pointerWorld + worldOffset;
        Vector3 current = itemMotion.GrabWorldPosition;

        if (verticalMode)
        {
            target = new Vector3(current.x, target.y, current.z);
        }
        else
        {
            target = new Vector3(target.x, current.y, target.z);
        }

        SetTargetAgainstContacts(target, pointerWorld);
    }

    private void FixedUpdate()
    {
        contactNormals.Clear();
    }

    private void OnCollisionEnter(Collision collision) => RecordContacts(collision);
    private void OnCollisionStay(Collision collision) => RecordContacts(collision);

    private void RecordContacts(Collision collision)
    {
        if (ActiveDrag != this) return;

        for (int i = 0; i < collision.contactCount; i++)
        {
            ContactPoint contact = collision.GetContact(i);
            contactNormals.Add(contact.normal);
            Debug.Log($"[Drag contact] {name} → {collision.collider.name}, normal {contact.normal.ToString("F3")}, point {contact.point.ToString("F3")}", this);
        }

        // Drop any blocked distance as soon as physics reports contact, before the next mouse movement.
        Ray ray = cam.ScreenPointToRay(lastPointerPosition);
        if (dragPlane.Raycast(ray, out float distance))
        {
            SetTargetAgainstContacts(itemMotion.GrabWorldPosition, ray.GetPoint(distance));
        }
    }

    private void SetTargetAgainstContacts(Vector3 target, Vector3 pointerWorld)
    {
        Vector3 correction = Vector3.zero;
        Vector3 grabPoint = itemMotion.PhysicalGrabWorldPosition;
        foreach (Vector3 contact in contactNormals)
        {
            Vector3 normal = verticalMode ? Vector3.up * contact.y : Vector3.ProjectOnPlane(contact, Vector3.up);
            normal.Normalize();
            float towardContact = Vector3.Dot(target + correction - grabPoint, normal);
            correction -= normal * Mathf.Min(0f, towardContact);
        }

        if (correction != Vector3.zero)
        {
            lastPointerPosition = cam.WorldToScreenPoint(pointerWorld + correction);
        }
        itemMotion.SetGrabTarget(target + correction);
    }

    private void ResetHorizontalDrag(Vector2 screenPosition)
    {
        Vector3 normal = Vector3.up;

        if (verticalMode)
        {
            // A vertical plane facing toward the camera.
            normal = Vector3.ProjectOnPlane(
                cam.transform.forward, Vector3.up);

        }

        Vector3 grabPoint = itemMotion.GrabWorldPosition;
        dragPlane = new Plane(normal, grabPoint);
        Ray ray = cam.ScreenPointToRay(screenPosition);

        if (dragPlane.Raycast(ray, out float distance))
        {
            worldOffset = grabPoint - ray.GetPoint(distance);
        }
    }

    internal bool TryCarryToRoom(Camera camera, Vector3 delta) => itemMotion.TryCarryToRoom(camera, delta);

    internal void OnRoomChanged(Camera newCamera)
    {
        cam = newCamera;
        contactNormals.Clear();
        if (gameCursor != null)
        {
            lastPointerPosition = cam.WorldToScreenPoint(itemMotion.PhysicalGrabWorldPosition);
            gameCursor.Position = lastPointerPosition;
            pointerRebaseFrame = Time.frameCount;
        }

        ResetHorizontalDrag(lastPointerPosition);
    }
}
