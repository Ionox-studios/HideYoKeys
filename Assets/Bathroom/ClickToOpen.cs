using System;
using UnityEngine;
using UnityEngine.EventSystems;

[RequireComponent(typeof(Openable))]
public class ClickToOpen : MonoBehaviour, IPointerClickHandler
{
    internal static event Action<string> NoteRequested;

    private Openable openable;
    private OpenVisuals visuals;

    internal GameObject HoverVisual => openable.HasOpeningPower && visuals != null
        ? visuals.GetVisual(openable.IsOpen)
        : null;

    private void Awake()
    {
        openable = GetComponent<Openable>();
        visuals = GetComponent<OpenVisuals>();
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        if (!openable.IsOpen && !openable.HasOpeningPower)
        {
            NoteRequested?.Invoke(OpenablePowers.MissingPowerMessage);
            return;
        }

        openable.ToggleByPlayer();
    }
}
