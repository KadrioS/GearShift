using System;
using System.Reflection;
using HarmonyLib;

namespace GearShift;

internal static class InventoryDrag
{
    private static readonly AccessTools.FieldRef<InventoryGui, ItemDrop.ItemData> DragItem = AccessTools.FieldRefAccess<InventoryGui, ItemDrop.ItemData>("m_dragItem");
    private static readonly AccessTools.FieldRef<InventoryGui, Inventory> DragInventory = AccessTools.FieldRefAccess<InventoryGui, Inventory>("m_dragInventory");
    private static readonly Action<InventoryGui, ItemDrop.ItemData?, Inventory?, int> SetupDragItem = AccessTools.MethodDelegate<Action<InventoryGui, ItemDrop.ItemData?, Inventory?, int>>(AccessTools.Method(typeof(InventoryGui), "SetupDragItem", new[] { typeof(ItemDrop.ItemData), typeof(Inventory), typeof(int) }));

    public static ItemDrop.ItemData? Carried(InventoryGui gui)
    {
        return DragItem(gui);
    }

    public static Inventory? CarriedFrom(InventoryGui gui)
    {
        return DragInventory(gui);
    }

    public static void Release(InventoryGui gui)
    {
        // Vanilla's own way to stop carrying; the item never left its inventory slot.
        SetupDragItem(gui, null, null, 1);
    }
}
