using System;
using System.Collections.Generic;

namespace GearShift.Core;

public static class EquippedCapture
{
    public static int Capture(SetStore store, int index, IReadOnlyList<string> activeSlotIds,
        IReadOnlyList<ItemSnapshot> inventory)
    {
        if (store == null)
        {
            throw new ArgumentNullException(nameof(store));
        }

        if (activeSlotIds == null)
        {
            throw new ArgumentNullException(nameof(activeSlotIds));
        }

        if (inventory == null)
        {
            throw new ArgumentNullException(nameof(inventory));
        }

        if (store.IsReadOnly || index < 0 || index >= store.Sets.Count)
        {
            return -1;
        }

        store.ClearSet(index, activeSlotIds);

        int count = 0;
        for (int i = 0; i < activeSlotIds.Count; i++)
        {
            string slotId = activeSlotIds[i];
            if (slotId == null)
            {
                continue;
            }

            for (int j = 0; j < inventory.Count; j++)
            {
                ItemSnapshot? item = inventory[j];
                if (item == null)
                {
                    continue;
                }

                if (string.Equals(item.EquippedSlotId, slotId, StringComparison.Ordinal))
                {
                    if (store.SetEntry(index, slotId, item.Item))
                    {
                        count++;
                    }

                    break;
                }
            }
        }

        return count;
    }
}
