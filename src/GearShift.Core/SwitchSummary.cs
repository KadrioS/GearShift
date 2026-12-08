using System;
using System.Collections.Generic;

namespace GearShift.Core;

public sealed class SwitchSummary
{
    private SwitchSummary(
        IReadOnlyList<ItemRef> missing,
        IReadOnlyList<ItemRef> broken,
        IReadOnlyList<ItemRef> refused,
        IReadOnlyList<string> doesNotFitSlotIds)
    {
        Missing = missing;
        Broken = broken;
        Refused = refused;
        DoesNotFitSlotIds = doesNotFitSlotIds;
        HasProblems = missing.Count > 0 || broken.Count > 0 || refused.Count > 0;
    }

    public IReadOnlyList<ItemRef> Missing { get; }

    public IReadOnlyList<ItemRef> Broken { get; }

    public IReadOnlyList<ItemRef> Refused { get; }

    public IReadOnlyList<string> DoesNotFitSlotIds { get; }

    public bool HasProblems { get; }

    public static SwitchSummary From(SwitchPlan plan)
    {
        if (plan == null)
        {
            throw new ArgumentNullException(nameof(plan));
        }

        List<ItemRef> missing = new List<ItemRef>();
        List<ItemRef> broken = new List<ItemRef>();
        List<ItemRef> refused = new List<ItemRef>();
        List<string> doesNotFitSlotIds = new List<string>();

        IReadOnlyList<PlannedSlot> slots = plan.Slots;
        for (int i = 0; i < slots.Count; i++)
        {
            PlannedSlot slot = slots[i];
            if (slot.Wanted == null)
            {
                continue;
            }

            switch (slot.Outcome)
            {
                case SlotOutcome.Missing:
                    missing.Add(slot.Wanted);
                    break;

                case SlotOutcome.DoesNotFit:
                    missing.Add(slot.Wanted);
                    doesNotFitSlotIds.Add(slot.SlotId);
                    break;

                case SlotOutcome.Refused:
                    if (slot.Item != null && slot.Item.Durability <= 0f)
                    {
                        broken.Add(slot.Wanted);
                    }
                    else
                    {
                        refused.Add(slot.Wanted);
                    }
                    break;
            }
        }

        return new SwitchSummary(missing, broken, refused, doesNotFitSlotIds);
    }
}
