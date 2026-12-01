using UnityEngine;
using UnityEngine.InputSystem;

public class GameCursor : MonoBehaviour
{
    [SerializeField] private Texture2D texture;
    [SerializeField] private Texture2D liftTexture;
    [SerializeField] private Vector2 hotspot = new Vector2(2f, 0f);

    private int releaseFrame = -1;

    public Vector2 Position { get; set; }
    public Mouse CapturedMouse { get; private set; }

    private void OnEnable()
    {
        if (texture != null) Cursor.visible = false;
    }

    public bool Capture(Mouse mouse, Vector2 position)
    {
        if (!isActiveAndEnabled || texture == null || CapturedMouse != null) return false;

        Position = position;
        CapturedMouse = mouse;
        Cursor.lockState = CursorLockMode.Locked;
        return true;
    }

    public void Release(bool alignMouse)
    {
        if (CapturedMouse == null) return;

        Cursor.lockState = CursorLockMode.None;
        if (alignMouse)
        {
            CapturedMouse.WarpCursorPosition(Position);
            releaseFrame = Time.frameCount;
        }
        CapturedMouse = null;
    }

    private void OnDisable()
    {
        Release(false);
        if (texture != null) Cursor.visible = true;
    }

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint || texture == null || !Application.isFocused) return;

        Vector2 position = Position;
        if (CapturedMouse == null && releaseFrame != Time.frameCount)
        {
            if (Mouse.current == null) return;
            position = Mouse.current.position.ReadValue();
        }

        Texture2D cursorTexture = texture;
        if (liftTexture != null && DragAndDropEvents.ActiveDrag != null && DragAndDropEvents.ShiftHeld())
            cursorTexture = liftTexture;

        GUI.depth = -100;
        GUI.DrawTexture(new Rect(position.x - hotspot.x, Screen.height - position.y - hotspot.y,
            cursorTexture.width, cursorTexture.height), cursorTexture);
    }
}
