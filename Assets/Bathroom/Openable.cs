using UnityEngine;
using UnityEngine.Events;

public class Openable : MonoBehaviour
{
    //keeps the state of the object, whether it is open or closed called by other stuff
    [SerializeField] private bool isOpen;

    [SerializeField]
    private UnityEvent<bool> onOpenChanged = new UnityEvent<bool>();

    public bool IsOpen => isOpen;
    internal bool HasOpeningPower => OpenablePowers.Active?.CanOpen(TryGetComponent<DrawerContents>(out _)) ?? true;

    private void Start()
    {
        // Apply the initial state to all connected effects.
        ApplyState();
    }

    public void SetOpen(bool value)
    {
        if (isOpen == value)
            return;

        bool isPlaying = Application.IsPlaying(this);
        if (value && isPlaying)
        {
            if (!HasOpeningPower)
                return;
            if (PlayerEnergy.Active?.TrySpendForOpening() == false)
                return;
        }

        isOpen = value;
        ApplyState();

        if (isPlaying)
            SoundMeter.Active?.RecordOpenableChange(value, transform.position);
    }

    private void ApplyState()
    {
        ContainerContents contents = Application.IsPlaying(this) ? GetComponent<ContainerContents>() : null;
        if (!isOpen && contents != null)
            contents.Apply(false);
        onOpenChanged.Invoke(isOpen);
        if (isOpen && contents != null)
            contents.Apply(true);
    }

    [ContextMenu("Toggle Open")]
    //testing
    public void Toggle()
    {
        SetOpen(!isOpen);
    }
}
