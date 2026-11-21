using System.Diagnostics.Tracing;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

public class DragAndDropEvents : MonoBehaviour, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private Vector3 worldOffset;
    private Plane dragPlane;
    Camera cam;
    private bool verticalMode; 

    private Rigidbody rb;
    private ItemMotion itemMotion;
    
    [SerializeField] private float collisionGap = 10f;

    public static DragAndDropEvents ActiveDrag { get; private set; }

    private Vector2 lastPointerPosition;

    void Start()
    {
        itemMotion = GetComponent<ItemMotion>();
        cam = Camera.main;
        rb = GetComponent<Rigidbody>();
    }

    private bool ShiftHeld()
    {
        return Keyboard.current.shiftKey.isPressed;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
       Vector3 grabPoint = eventData.pointerCurrentRaycast.worldPosition;
       itemMotion.BeginGrab(grabPoint);

        ActiveDrag = this;
        lastPointerPosition = eventData.position;

         verticalMode = ShiftHeld();

        // Create the horizontal XZ plane at the object's current Y height such a hack lol
        ResetHorizontalDrag(eventData.position);
        ItemScore score = GetComponent<ItemScore>();

        if (score != null)
        {
            score.BeginDrag();
        }
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        itemMotion.EndGrab();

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
        lastPointerPosition = eventData.position;

        bool shiftHeld = ShiftHeld();

        if (shiftHeld != verticalMode)
        {
            verticalMode = shiftHeld;
            ResetHorizontalDrag(eventData.position);
            return;
        }

        Ray ray = cam.ScreenPointToRay(eventData.position);

        if (!dragPlane.Raycast(ray, out float distance))
        {
            return;
        }
        
        Vector3 target = ray.GetPoint(distance) + worldOffset;
        Vector3 current = itemMotion.GrabWorldPosition;

        if (verticalMode)
        {
            target = new Vector3(current.x, target.y, current.z);
        }
        else
        {
            target = new Vector3(target.x, current.y, target.z);
        }

        itemMotion.SetGrabTarget(target);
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

    public void OnRoomChanged(Vector3 delta, Camera newCamera)
    {
        if (ActiveDrag != this)
        {
            return;
        }

        itemMotion.TranslateWhileHeld(delta);
        ResetHorizontalDrag(lastPointerPosition);
    }
}