using System;

namespace GearShift;

internal sealed class GearShiftSlot
{
    public string Id = string.Empty;
    public string DisplayNameToken = string.Empty;
    public int Order;

    // The consumer sets these callbacks; RegisterSlot rejects a slot whose callback is still null.
    public Func<ItemDrop.ItemData, bool> Accepts = null!;
    public Func<Player, ItemDrop.ItemData?> GetEquipped = null!;
    public Func<Player, ItemDrop.ItemData, bool> Equip = null!;
}
