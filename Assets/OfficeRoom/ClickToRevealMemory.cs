using UnityEngine;
using UnityEngine.EventSystems;

public class ClickToRevealMemory : MonoBehaviour, IPointerClickHandler
{
    [SerializeField] private OfficeEnding officeEnding;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
            officeEnding.ShowMemory();
    }
}
