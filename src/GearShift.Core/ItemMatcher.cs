using System;
using System.Collections.Generic;

namespace GearShift.Core;

public static class ItemMatcher
{
    public static ItemSnapshot? Pick(IReadOnlyList<ItemSnapshot> inventory, string slotId, ItemRef wanted,
        ICollection<int> excludedHandles)
    {
        if (inventory == null)
        {
            throw new ArgumentNullException(nameof(inventory));
        }

        if (slotId == null)
        {
            throw new ArgumentNullException(nameof(slotId));
        }

        if (wanted == null)
        {
            throw new ArgumentNullException(nameof(wanted));
        }

        if (excludedHandles == null)
        {
            throw new ArgumentNullException(nameof(excludedHandles));
        }

        ItemSnapshot? best = null;
        int count = inventory.Count;

        for (int i = 0; i < count; i++)
        {
            ItemSnapshot item = inventory[i];
            if (item == null)
            {
                continue;
            }

            if (excludedHandles.Contains(item.Handle))
            {
                continue;
            }

            if (!item.Item.Equals(wanted))
            {
                continue;
            }

            if (!item.Fits(slotId))
            {
                continue;
            }

            if (best == null || IsBetter(item, best, slotId))
            {
                best = item;
            }
        }

        return best;
    }

    private static bool IsBetter(ItemSnapshot candidate, ItemSnapshot currentBest, string targetSlotId)
    {
        int rankCandidate = GetEquipRank(candidate.EquippedSlotId, targetSlotId);
        int rankCurrent = GetEquipRank(currentBest.EquippedSlotId, targetSlotId);

        if (rankCandidate != rankCurrent)
        {
            return rankCandidate < rankCurrent;
        }

        if (candidate.IsUsable != currentBest.IsUsable)
        {
            return candidate.IsUsable;
        }

        if (candidate.Durability != currentBest.Durability)
        {
            return candidate.Durability > currentBest.Durability;
        }

        if (candidate.Position != currentBest.Position)
        {
            return candidate.Position < currentBest.Position;
        }

        return candidate.Handle < currentBest.Handle;
    }

    private static int GetEquipRank(string? equippedSlotId, string targetSlotId)
    {
        if (equippedSlotId == null)
        {
            return 1;
        }

        if (string.Equals(equippedSlotId, targetSlotId, StringComparison.Ordinal))
        {
            return 0;
        }

        return 2;
    }
}
