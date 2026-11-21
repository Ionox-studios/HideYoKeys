using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Openable))]
public class ClickToOpen : MonoBehaviour, IPointerClickHandler
{
    private Openable openable;

    private void Awake()
    {
        openable = GetComponent<Openable>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            openable.Toggle();
        }
    }
}