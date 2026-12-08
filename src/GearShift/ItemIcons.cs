using GearShift.Core;
using UnityEngine;

namespace GearShift;

internal static class ItemIcons
{
    public static Sprite? For(ItemRef item, ItemDrop.ItemData? inInventory)
    {
        if (inInventory != null)
        {
            return inInventory.GetIcon();
        }

        if (ObjectDB.instance == null)
        {
            return null;
        }

        GameObject prefab = ObjectDB.instance.GetItemPrefab(item.PrefabName);
        if (prefab == null)
        {
            return null;
        }

        ItemDrop drop = prefab.GetComponent<ItemDrop>();
        if (drop == null)
        {
            return null;
        }

        Sprite[] icons = drop.m_itemData.m_shared.m_icons;
        if (icons == null || icons.Length == 0)
        {
            return null;
        }

        if (0 <= item.Variant && item.Variant < icons.Length)
        {
            return icons[item.Variant];
        }

        return icons[0];
    }
}
