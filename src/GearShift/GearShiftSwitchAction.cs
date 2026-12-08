namespace GearShift;

// Our own subclass, so the queue entry is ours by reference and never mistaken for one the
// player queued by hand; vanilla still drives its timer, animation and cancellations.
internal sealed class GearShiftSwitchAction : Player.MinorActionData
{
    public int TargetIndex { get; }

    public string DisplayName { get; }

    public GearShiftSwitchAction(int targetIndex, string displayName)
    {
        TargetIndex = targetIndex;
        DisplayName = displayName;
    }
}
