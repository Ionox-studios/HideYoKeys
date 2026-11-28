using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(DragAndDropEvents))]
public sealed class EndingPhone : MonoBehaviour, IPointerClickHandler
{
    private OfficeEnding officeEnding;

    internal void MakeAvailable(OfficeEnding ending, DayReset dayReset)
    {
        var drag = GetComponent<DragAndDropEvents>();
        dayReset.ReturnItem(drag);
        drag.enabled = false;
        foreach (SpriteRenderer sprite in GetComponentsInChildren<SpriteRenderer>(true))
            sprite.color = new Color(1f, 0.28f, 0.32f, sprite.color.a);

        officeEnding = ending;
        enabled = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && officeEnding != null)
            officeEnding.CallPolice();
    }
}
