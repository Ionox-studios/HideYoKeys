using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(DragAndDropEvents))]
public sealed class EndingPhone : MonoBehaviour, IPointerClickHandler
{
    private OfficeEnding officeEnding;

    internal void MakeAvailable(OfficeEnding ending, DayReset dayReset, KeyItemPhotos keyItemPhotos)
    {
        var drag = GetComponent<DragAndDropEvents>();
        dayReset.ReturnItem(drag);
        drag.enabled = false;
        keyItemPhotos.CreateGlow(gameObject, ItemDescriptionNote.AlternateStoryPaperColor);

        officeEnding = ending;
        enabled = true;
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left && officeEnding != null)
            officeEnding.CallPolice();
    }
}
