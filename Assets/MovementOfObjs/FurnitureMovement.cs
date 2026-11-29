using UnityEngine;

public sealed class FurnitureMovement : MonoBehaviour
{
    [SerializeField] private Transform[] furniture;

    private void Awake() => SetLocked(true);

    public void UnlockFurniture() => SetLocked(false);

    private void SetLocked(bool locked)
    {
        foreach (Transform piece in furniture)
        {
            if (piece != null && piece.TryGetComponent(out DragAndDropEvents drag))
                drag.IsFurnitureLocked = locked;
        }
    }
}
