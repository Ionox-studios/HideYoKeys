using UnityEngine;
using UnityEngine.EventSystems;

public class ClickToShowNote : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private ItemDescriptionNote note;
    [SerializeField] private string message;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            note.Show(message);
    }
}
