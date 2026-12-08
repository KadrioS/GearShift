using System;
using System.Collections.Generic;
using GearShift.Core;

namespace GearShift;

internal sealed class InventorySnapshot
{
    private readonly List<ItemDrop.ItemData> _items;
    private readonly List<ItemSnapshot> _snapshots;

    private InventorySnapshot(List<ItemDrop.ItemData> items, List<ItemSnapshot> snapshots)
    {
        _items = items;
        _snapshots = snapshots;
    }

    public IReadOnlyList<ItemSnapshot> Items => _snapshots;

    public ItemDrop.ItemData? Resolve(int handle)
    {
        if (handle >= 0 && handle < _items.Count)
        {
            return _items[handle];
        }

        return null;
    }

    public static ItemRef? RefOf(ItemDrop.ItemData? item)
    {
        if (item == null || item.m_dropPrefab == null || string.IsNullOrEmpty(item.m_dropPrefab.name))
        {
            return null;
        }

        return new ItemRef(item.m_dropPrefab.name, item.m_quality, item.m_variant, item.m_crafterID);
    }

    public static InventorySnapshot Take(Player player)
    {
        if (player == null)
        {
            throw new ArgumentNullException(nameof(player));
        }

        List<ItemDrop.ItemData> items = new List<ItemDrop.ItemData>();
        List<ItemSnapshot> snapshots = new List<ItemSnapshot>();

        Inventory inventory = player.GetInventory();
        if (inventory == null)
        {
            return new InventorySnapshot(items, snapshots);
        }

        int width = inventory.GetWidth();
        List<ItemDrop.ItemData> allItems = inventory.GetAllItems();
        if (allItems != null)
        {
            Dictionary<ItemDrop.ItemData, string>? apiEquipped = SlotAdapter.EquippedByApi(player);
            for (int i = 0; i < allItems.Count; i++)
            {
                ItemDrop.ItemData item = allItems[i];
                ItemRef? itemRef = RefOf(item);
                if (itemRef == null)
                {
                    continue;
                }

                int handle = items.Count;
                items.Add(item);

                float durability = item.m_shared.m_useDurability ? item.m_durability : float.MaxValue;
                string? equippedSlotId = SlotAdapter.EquippedSlotId(item, apiEquipped);
                IReadOnlyCollection<string> fitsSlotIds = SlotAdapter.FitsFor(item);

                ItemSnapshot snapshot = new ItemSnapshot(
                    handle,
                    itemRef,
                    durability,
                    item.m_gridPos.y * width + item.m_gridPos.x,
                    item.m_shared.m_equipDuration,
                    IsUsable(item),
                    equippedSlotId,
                    fitsSlotIds);

                snapshots.Add(snapshot);
            }
        }

        return new InventorySnapshot(items, snapshots);
    }

    private static bool IsUsable(ItemDrop.ItemData item)
    {
        if (item.m_shared.m_useDurability && item.m_durability <= 0f)
        {
            return false;
        }

        if (!string.IsNullOrEmpty(item.m_shared.m_dlc))
        {
            if (DLCMan.instance == null || !DLCMan.instance.IsDLCInstalled(item.m_shared.m_dlc))
            {
                return false;
            }
        }

        if (Game.m_worldLevel > 0 && item.m_worldLevel < Game.m_worldLevel)
        {
            if (item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Utility ||
                item.m_shared.m_itemType == ItemDrop.ItemData.ItemType.Trinket)
            {
                return false;
            }
        }

        return true;
    }
}
