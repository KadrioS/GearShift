using System.Collections.Generic;

namespace GearShift.Core;

public sealed class SwitchPlan
{
    internal SwitchPlan(IReadOnlyList<PlannedSlot> slots, PlanKind kind, ItemSnapshot? slowest)
    {
        Slots = slots;
        Kind = kind;
        Slowest = slowest;
    }

    public IReadOnlyList<PlannedSlot> Slots { get; }

    public PlanKind Kind { get; }

    public ItemSnapshot? Slowest { get; }
}
