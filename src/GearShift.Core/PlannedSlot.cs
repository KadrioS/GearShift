namespace GearShift.Core;

public sealed class PlannedSlot
{
    internal PlannedSlot(string slotId, SlotOutcome outcome, ItemRef? wanted, ItemSnapshot? item)
    {
        SlotId = slotId;
        Outcome = outcome;
        Wanted = wanted;
        Item = item;
    }

    public string SlotId { get; }

    public SlotOutcome Outcome { get; }

    public ItemRef? Wanted { get; }

    public ItemSnapshot? Item { get; }
}
