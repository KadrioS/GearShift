using System;
using System.Collections.Generic;

namespace GearShift;

internal static class ApiSlots
{
    private static readonly Dictionary<string, Entry> Entries = new Dictionary<string, Entry>(StringComparer.Ordinal);
    private static readonly HashSet<string> LoggedThrows = new HashSet<string>(StringComparer.Ordinal);

    public static void Add(GearShiftSlot slot)
    {
        // Copy the delegates at registration time so later changes to the caller's GearShiftSlot are ignored.
        Entries[slot.Id] = new Entry(slot.Accepts, slot.GetEquipped, slot.Equip);
    }

    public static bool Contains(string id)
    {
        return id != null && Entries.ContainsKey(id);
    }

    public static bool Accepts(string id, ItemDrop.ItemData item)
    {
        if (id == null || !Entries.TryGetValue(id, out Entry entry))
        {
            return false;
        }

        try
        {
            return entry.Accepts(item);
        }
        catch (Exception ex)
        {
            LogThrowOnce(id, nameof(GearShiftSlot.Accepts), ex);
            return false;
        }
    }

    public static ItemDrop.ItemData? GetEquipped(string id, Player player)
    {
        if (id == null || !Entries.TryGetValue(id, out Entry entry))
        {
            return null;
        }

        try
        {
            return entry.GetEquipped(player);
        }
        catch (Exception ex)
        {
            LogThrowOnce(id, nameof(GearShiftSlot.GetEquipped), ex);
            return null;
        }
    }

    public static bool Equip(string id, Player player, ItemDrop.ItemData item)
    {
        if (id == null || !Entries.TryGetValue(id, out Entry entry))
        {
            return false;
        }

        try
        {
            return entry.Equip(player, item);
        }
        catch (Exception ex)
        {
            LogThrowOnce(id, nameof(GearShiftSlot.Equip), ex);
            return false;
        }
    }

    private static void LogThrowOnce(string id, string callbackName, Exception ex)
    {
        if (LoggedThrows.Add(id + "|" + callbackName))
        {
            Log.Warning("API slot " + id + ": " + callbackName + " threw: " + ex.Message);
        }
    }

    private sealed class Entry
    {
        public Entry(
            Func<ItemDrop.ItemData, bool> accepts,
            Func<Player, ItemDrop.ItemData?> getEquipped,
            Func<Player, ItemDrop.ItemData, bool> equip)
        {
            Accepts = accepts;
            GetEquipped = getEquipped;
            Equip = equip;
        }

        public Func<ItemDrop.ItemData, bool> Accepts { get; }
        public Func<Player, ItemDrop.ItemData?> GetEquipped { get; }
        public Func<Player, ItemDrop.ItemData, bool> Equip { get; }
    }
}
