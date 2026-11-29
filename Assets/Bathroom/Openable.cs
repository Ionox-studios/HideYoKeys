using UnityEngine;
using UnityEngine.Events;

public class Openable : MonoBehaviour
{
    //keeps the state of the object, whether it is open or closed called by other stuff
    [SerializeField] private bool isOpen;

    [SerializeField]
    private UnityEvent<bool> onOpenChanged = new UnityEvent<bool>();

    public bool IsOpen => isOpen;

    private void Start()
    {
        // Apply the initial state to all connected effects.
        onOpenChanged.Invoke(isOpen);
    }

    public void SetOpen(bool value)
    {
        if (isOpen == value)
            return;

        bool isPlaying = Application.IsPlaying(this);
        if (value && isPlaying)
        {
            OpenablePowers powers = OpenablePowers.Active;
            if (powers != null && !powers.CanOpen(TryGetComponent<DrawerContents>(out _)))
                return;
            if (PlayerEnergy.Active?.TrySpendForOpening() == false)
                return;
        }

        isOpen = value;
        onOpenChanged.Invoke(isOpen);

        if (isPlaying)
            SoundMeter.Active?.RecordOpenableChange(value, transform.position);
    }

    [ContextMenu("Toggle Open")]
    //testing
    public void Toggle()
    {
        SetOpen(!isOpen);
    }
}
