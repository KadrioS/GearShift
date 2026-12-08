using System;
using System.Collections.Generic;
using GearShift.Core;

namespace GearShift;

internal static class SlotAdapter
{
    public static bool IsVanilla(string slotId)
    {
        return slotId.StartsWith(VanillaSlotIds.ReservedPrefix, StringComparison.Ordinal);
    }

    public static bool Fits(ItemDrop.ItemData item, string slotId)
    {
        if (ApiSlots.Contains(slotId))
        {
            return ApiSlots.Accepts(slotId, item);
        }

        return string.Equals(VanillaSlots.SlotIdFor(item.m_shared.m_itemType), slotId, StringComparison.Ordinal);
    }

    // The vanilla answer is a shared read-only array; a copy is made only when an API slot adds to it.
    public static IReadOnlyCollection<string> FitsFor(ItemDrop.ItemData item)
    {
        IReadOnlyCollection<string> vanilla = VanillaSlots.FitsFor(item.m_shared.m_itemType);
        List<string>? list = null;

        IReadOnlyList<string> active = GearShiftRuntime.ActiveSlotIds;
        for (int i = 0; i < active.Count; i++)
        {
            string id = active[i];
            if (!IsVanilla(id) && ApiSlots.Accepts(id, item))
            {
                if (list == null)
                {
                    list = new List<string>(vanilla);
                }

                list.Add(id);
            }
        }

        return list ?? vanilla;
    }

    public static Dictionary<ItemDrop.ItemData, string>? EquippedByApi(Player player)
    {
        Dictionary<ItemDrop.ItemData, string>? claimed = null;
        IReadOnlyList<string> active = GearShiftRuntime.ActiveSlotIds;
        for (int i = 0; i < active.Count; i++)
        {
            string id = active[i];
            if (!IsVanilla(id))
            {
                ItemDrop.ItemData? item = ApiSlots.GetEquipped(id, player);
                if (item != null)
                {
                    if (claimed == null)
                    {
                        claimed = new Dictionary<ItemDrop.ItemData, string>();
                    }

                    if (!claimed.ContainsKey(item))
                    {
                        claimed.Add(item, id);
                    }
                }
            }
        }

        return claimed;
    }

    public static string? EquippedSlotId(ItemDrop.ItemData item, Dictionary<ItemDrop.ItemData, string>? claimed)
    {
        if (claimed != null && claimed.TryGetValue(item, out string id))
        {
            return id;
        }

        return item.m_equipped ? VanillaSlots.SlotIdFor(item.m_shared.m_itemType) : null;
    }

    public static bool Equip(Player player, ItemDrop.ItemData item, string slotId)
    {
        if (ApiSlots.Contains(slotId))
        {
            return ApiSlots.Equip(slotId, player, item);
        }

        return player.EquipItem(item, triggerEquipEffects: false);
    }

    // Vanilla slots only: the planner never plans a take-off for another mod's slot.
    public static void Unequip(Player player, ItemDrop.ItemData item)
    {
        player.UnequipItem(item, triggerEquipEffects: false);
    }
}
