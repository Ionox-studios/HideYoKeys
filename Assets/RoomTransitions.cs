using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

public class RoomTransitions : MonoBehaviour
{
    [Serializable]
    public class Room
    {
        public string name;
        [Tooltip("An empty Transform at the camera's desired WORLD position.")]
        public Transform cameraPosition;
    }

    [SerializeField] private Camera viewCamera;
    [SerializeField] private Room[] rooms;
    [SerializeField] private int startingRoom;
    [SerializeField] private bool wrapRooms = true;
    [SerializeField] private InputActionReference previousRoom;
    [SerializeField] private InputActionReference nextRoom;
    [SerializeField] private GameObject previousRoomButton;
    [SerializeField] private GameObject nextRoomButton;
    [SerializeField] private Text dragControlsHint;
    [SerializeField] private RectTransform dragControlsBackground;

    private InputAction previousAction;
    private InputAction nextAction;
    private bool initialized;
    public int CurrentRoom { get; private set; }
    internal bool HasChangedRoom { get; private set; }
    public bool IsUnlocked { get; private set; }
    internal bool IsMovementPaused { get; set; }
    internal Camera ViewCamera => viewCamera;

    internal bool IsViewing(Transform viewpoint) =>
        initialized && viewpoint != null && rooms[CurrentRoom].cameraPosition == viewpoint;

    private void Awake()
    {
        if (viewCamera == null) viewCamera = Camera.main;
        if (viewCamera == null || rooms == null || rooms.Length == 0)
        {
            Debug.LogError("needs a camera and a room.", this);
            enabled = false;
            return;
        }
        foreach (Room room in rooms)
        {
            if (room == null || room.cameraPosition == null)
            {
                Debug.LogError("every room needs a camera position.", this);
                enabled = false;
                return;
            }
        }
        CurrentRoom = Mathf.Clamp(startingRoom, 0, rooms.Length - 1);
        viewCamera.transform.position = rooms[CurrentRoom].cameraPosition.position;
        initialized = true;
    }

    private void OnEnable()
    {
        // This component owns these two dedicated actions. Do not also manage
        // them with PlayerInput or share them with another action owner.
        previousAction = previousRoom != null ? previousRoom.action : null;
        nextAction = nextRoom != null ? nextRoom.action : null;
        if (previousAction != null)
            previousAction.performed += OnPrevious;
        if (nextAction != null)
            nextAction.performed += OnNext;
        SetControlsActive(IsUnlocked);
    }

    private void OnDisable()
    {
        if (previousAction != null)
            previousAction.performed -= OnPrevious;
        if (nextAction != null)
            nextAction.performed -= OnNext;
        SetControlsActive(false);
    }

    public void UnlockRoomMovement()
    {
        if (!IsUnlocked && initialized && rooms.Length > 1 && dragControlsHint != null)
        {
            dragControlsHint.text += "\nHold LMB + A/D to carry between rooms";
            if (dragControlsBackground != null)
            {
                Vector2 size = dragControlsBackground.sizeDelta;
                size.x = Mathf.Max(size.x, Mathf.Ceil(dragControlsHint.preferredWidth) + 24f);
                size.y = Mathf.Max(size.y, Mathf.Ceil(dragControlsHint.preferredHeight) + 12f);
                dragControlsBackground.sizeDelta = size;
            }
        }

        IsUnlocked = true;
        if (isActiveAndEnabled)
            SetControlsActive(true);
    }

    private void SetControlsActive(bool active)
    {
        if (active)
        {
            previousAction?.Enable();
            nextAction?.Enable();
        }
        else
        {
            previousAction?.Disable();
            nextAction?.Disable();
        }

        if (previousRoomButton != null) previousRoomButton.SetActive(active);
        if (nextRoomButton != null) nextRoomButton.SetActive(active);
    }

    private void OnPrevious(InputAction.CallbackContext context) => PreviousRoom();
    private void OnNext(InputAction.CallbackContext context) => NextRoom();
    public void PreviousRoom() => SwitchRoom(CurrentRoom - 1);
    public void NextRoom() => SwitchRoom(CurrentRoom + 1);

    // Public so edge-hover tabs or room buttons can use the same transition.
    public void SwitchRoom(int index)
    {
        if (!initialized || !isActiveAndEnabled || !IsUnlocked || IsMovementPaused) return;
        if (wrapRooms) index = (index % rooms.Length + rooms.Length) % rooms.Length;
        else if (index < 0 || index >= rooms.Length) return;
        if (index == CurrentRoom) return;

        Transform viewpoint = rooms[index].cameraPosition;
        DragAndDropEvents held = DragAndDropEvents.ActiveDrag;
        if (held != null)
        {
            ScoreZone room = ScoreZone.ActiveZones.Find(zone =>
                zone.zoneType == ScoreZone.ZoneType.Room && zone.VisibilityViewpoint == viewpoint);
            if (room == null || !held.TryCarryToRoom(room)) return;
        }

        viewCamera.transform.position = viewpoint.position;
        CurrentRoom = index;
        HasChangedRoom = true;

        if (held != null) held.OnRoomChanged(viewCamera);
        Physics.SyncTransforms();
    }
}
