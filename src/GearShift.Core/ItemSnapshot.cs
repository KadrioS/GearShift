using System;
using System.Collections.Generic;

namespace GearShift.Core;

public sealed class ItemSnapshot
{
    public ItemSnapshot(int handle, ItemRef item, float durability, int position, float equipDuration,
        bool isUsable, string? equippedSlotId, IReadOnlyCollection<string> fitsSlotIds)
    {
        Handle = handle;
        Item = item ?? throw new ArgumentNullException(nameof(item));
        Durability = durability;
        Position = position;
        EquipDuration = equipDuration;
        IsUsable = isUsable;
        EquippedSlotId = equippedSlotId;
        FitsSlotIds = fitsSlotIds ?? throw new ArgumentNullException(nameof(fitsSlotIds));
    }

    public int Handle { get; }

    public ItemRef Item { get; }

    public float Durability { get; }

    public int Position { get; }

    public float EquipDuration { get; }

    public bool IsUsable { get; }

    public string? EquippedSlotId { get; }

    public IReadOnlyCollection<string> FitsSlotIds { get; }

    public bool Fits(string slotId)
    {
        if (slotId == null)
        {
            return false;
        }

        foreach (string fitsSlotId in FitsSlotIds)
        {
            if (string.Equals(fitsSlotId, slotId, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
