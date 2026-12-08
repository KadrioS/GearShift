using System;
using System.Collections.Generic;

namespace GearShift.Core;

public static class SwitchPlanner
{
    public static SwitchPlan Plan(LoadoutSet set, IReadOnlyList<string> activeSlotIds,
        IReadOnlyList<ItemSnapshot> inventory)
    {
        return Plan(set, null, activeSlotIds, inventory);
    }

    public static SwitchPlan Plan(LoadoutSet set, LoadoutSet? leaving, IReadOnlyList<string> activeSlotIds,
        IReadOnlyList<ItemSnapshot> inventory)
    {
        if (set == null)
        {
            throw new ArgumentNullException(nameof(set));
        }

        if (activeSlotIds == null)
        {
            throw new ArgumentNullException(nameof(activeSlotIds));
        }

        if (inventory == null)
        {
            throw new ArgumentNullException(nameof(inventory));
        }

        int slotCount = activeSlotIds.Count;
        PlannedSlotData[] slotData = new PlannedSlotData[slotCount];
        HashSet<int> usedHandles = new HashSet<int>();

        for (int i = 0; i < slotCount; i++)
        {
            string slotId = activeSlotIds[i];
            ItemRef? wanted = set.Get(slotId);
            slotData[i] = new PlannedSlotData(slotId, wanted);
        }

        // Pass 1: Reservation of items already worn in their target slots
        for (int i = 0; i < slotCount; i++)
        {
            PlannedSlotData data = slotData[i];
            if (data.Wanted == null)
            {
                continue;
            }

            int invCount = inventory.Count;
            for (int invIdx = 0; invIdx < invCount; invIdx++)
            {
                ItemSnapshot item = inventory[invIdx];
                if (item == null)
                {
                    continue;
                }

                if (usedHandles.Contains(item.Handle))
                {
                    continue;
                }

                if (item.Item.Equals(data.Wanted) &&
                    item.EquippedSlotId != null &&
                    string.Equals(item.EquippedSlotId, data.SlotId, StringComparison.Ordinal) &&
                    item.Fits(data.SlotId))
                {
                    data.Outcome = SlotOutcome.AlreadyWorn;
                    data.Item = item;
                    usedHandles.Add(item.Handle);
                    break;
                }
            }
        }

        // Pass 2: Pick best matching item for remaining slots
        for (int i = 0; i < slotCount; i++)
        {
            PlannedSlotData data = slotData[i];
            if (data.Wanted == null || data.Outcome != SlotOutcome.Untouched)
            {
                continue;
            }

            ItemSnapshot? best = ItemMatcher.Pick(inventory, data.SlotId, data.Wanted, usedHandles);
            if (best == null)
            {
                data.Outcome = DetermineMissingOrDoesNotFit(inventory, data.SlotId, data.Wanted);
                data.Item = null;
            }
            else if (!best.IsUsable)
            {
                data.Outcome = SlotOutcome.Refused;
                data.Item = best;
            }
            else
            {
                data.Outcome = SlotOutcome.Equip;
                data.Item = best;
                usedHandles.Add(best.Handle);
            }
        }

        // Pass 3: leftovers of the set being left, vanilla slots only (UnequipPreviousSet)
        if (leaving != null)
        {
            for (int i = 0; i < slotCount; i++)
            {
                PlannedSlotData data = slotData[i];
                if (data.Wanted != null || !data.SlotId.StartsWith(VanillaSlotIds.ReservedPrefix, StringComparison.Ordinal))
                {
                    continue;
                }

                ItemRef? leftItem = leaving.Get(data.SlotId);
                if (leftItem == null)
                {
                    continue;
                }

                int invCount = inventory.Count;
                for (int invIdx = 0; invIdx < invCount; invIdx++)
                {
                    ItemSnapshot item = inventory[invIdx];
                    if (item == null)
                    {
                        continue;
                    }

                    if (usedHandles.Contains(item.Handle))
                    {
                        continue;
                    }

                    if (item.EquippedSlotId != null &&
                        string.Equals(item.EquippedSlotId, data.SlotId, StringComparison.Ordinal) &&
                        item.Item.Equals(leftItem))
                    {
                        data.Outcome = SlotOutcome.Unequip;
                        data.Item = item;
                        usedHandles.Add(item.Handle);
                        break;
                    }
                }
            }
        }

        bool hasEquip = false;
        bool hasUnequip = false;
        bool hasMissingRefusedOrDoesNotFit = false;
        bool hasAlreadyWorn = false;

        for (int i = 0; i < slotCount; i++)
        {
            SlotOutcome outcome = slotData[i].Outcome;
            if (outcome == SlotOutcome.Equip)
            {
                hasEquip = true;
            }
            else if (outcome == SlotOutcome.Unequip)
            {
                hasUnequip = true;
            }
            else if (outcome == SlotOutcome.Missing ||
                     outcome == SlotOutcome.Refused ||
                     outcome == SlotOutcome.DoesNotFit)
            {
                hasMissingRefusedOrDoesNotFit = true;
            }
            else if (outcome == SlotOutcome.AlreadyWorn)
            {
                hasAlreadyWorn = true;
            }
        }

        PlanKind kind;
        if (hasEquip || (hasUnequip && hasAlreadyWorn))
        {
            kind = PlanKind.Switch;
        }
        else if (hasMissingRefusedOrDoesNotFit)
        {
            kind = PlanKind.NothingToEquip;
        }
        else if (hasAlreadyWorn)
        {
            kind = PlanKind.AlreadyEquipped;
        }
        else
        {
            kind = PlanKind.EmptySet;
        }

        if (kind != PlanKind.Switch)
        {
            for (int i = 0; i < slotCount; i++)
            {
                if (slotData[i].Outcome == SlotOutcome.Unequip)
                {
                    slotData[i].Outcome = SlotOutcome.Untouched;
                    slotData[i].Item = null;
                }
            }
        }

        List<PlannedSlot> plannedSlots = new List<PlannedSlot>(slotCount);
        ItemSnapshot? slowest = null;

        for (int i = 0; i < slotCount; i++)
        {
            PlannedSlotData data = slotData[i];
            plannedSlots.Add(new PlannedSlot(data.SlotId, data.Outcome, data.Wanted, data.Item));

            if (kind == PlanKind.Switch &&
                (data.Outcome == SlotOutcome.Equip || data.Outcome == SlotOutcome.Unequip) &&
                data.Item != null)
            {
                if (slowest == null || data.Item.EquipDuration > slowest.EquipDuration)
                {
                    slowest = data.Item;
                }
            }
        }

        return new SwitchPlan(plannedSlots, kind, slowest);
    }

    private static SlotOutcome DetermineMissingOrDoesNotFit(IReadOnlyList<ItemSnapshot> inventory, string slotId, ItemRef wanted)
    {
        bool hasMatchingItem = false;
        bool anyMatchingItemFits = false;

        int count = inventory.Count;
        for (int i = 0; i < count; i++)
        {
            ItemSnapshot item = inventory[i];
            if (item == null)
            {
                continue;
            }

            if (item.Item.Equals(wanted))
            {
                hasMatchingItem = true;
                if (item.Fits(slotId))
                {
                    anyMatchingItemFits = true;
                    break;
                }
            }
        }

        if (hasMatchingItem && !anyMatchingItemFits)
        {
            return SlotOutcome.DoesNotFit;
        }

        return SlotOutcome.Missing;
    }

    private sealed class PlannedSlotData
    {
        public PlannedSlotData(string slotId, ItemRef? wanted)
        {
            SlotId = slotId;
            Wanted = wanted;
            Outcome = SlotOutcome.Untouched;
            Item = null;
        }

        public string SlotId { get; }

        public ItemRef? Wanted { get; }

        public SlotOutcome Outcome { get; set; }

        public ItemSnapshot? Item { get; set; }
    }
}
