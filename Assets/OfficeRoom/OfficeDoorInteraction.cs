using UnityEngine;
using UnityEngine.EventSystems;

public class OfficeDoorInteraction : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private OfficeEnding officeEnding;

    internal GameObject HoverVisual => officeEnding.DoorHoverVisual;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            officeEnding.ClickOfficeDoor();
    }

    private void OnCollisionEnter(Collision collision)
    {
        if (isActiveAndEnabled && collision.rigidbody != null)
            officeEnding.TouchOfficeDoor(collision.rigidbody.gameObject);
    }
}
