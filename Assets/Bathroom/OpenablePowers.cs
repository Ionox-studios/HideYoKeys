using UnityEngine;

public sealed class OpenablePowers : MonoBehaviour
{
    internal const string MissingPowerMessage = "I can't open this yet. I'm missing something.";

    internal static OpenablePowers Active { get; private set; }

    private bool canOpenDoors;
    private bool canOpenDrawers;

    private void OnEnable() => Active = this;

    private void OnDisable()
    {
        if (Active == this)
            Active = null;
    }

    internal bool CanOpen(bool isDrawer) => isDrawer ? canOpenDrawers : canOpenDoors;

    public void UnlockDoors() => canOpenDoors = true;
    public void UnlockDrawers() => canOpenDrawers = true;
}
