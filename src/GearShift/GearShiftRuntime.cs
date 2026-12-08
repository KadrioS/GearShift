using System;
using System.Collections.Generic;
using GearShift.Core;

namespace GearShift;

internal static class GearShiftRuntime
{
    private static GearShiftConfig? _config;

    public static void Init(GearShiftConfig config)
    {
        _config = config ?? throw new ArgumentNullException(nameof(config));
    }

    public static GearShiftConfig Config => _config ?? throw new InvalidOperationException("GearShiftRuntime.Init has not run.");

    public static SlotRegistry Registry { get; } = new SlotRegistry();

    private static IReadOnlyList<string> _activeSlotIds = new string[0];

    public static IReadOnlyList<string> ActiveSlotIds => _activeSlotIds;

    private static readonly Dictionary<string, string> SlotTokens = new Dictionary<string, string>(StringComparer.Ordinal);

    public static string SlotToken(string slotId)
    {
        if (SlotTokens.TryGetValue(slotId, out string token))
        {
            return token;
        }

        return slotId;
    }

    public static void LockSlots()
    {
        if (Registry.IsLocked)
        {
            return;
        }

        Registry.Lock();
        IReadOnlyList<SlotDescriptor> slots = Registry.Slots;
        var ids = new string[slots.Count];
        for (int i = 0; i < slots.Count; i++)
        {
            SlotDescriptor slot = slots[i];
            ids[i] = slot.Id;
            SlotTokens[slot.Id] = slot.DisplayNameToken;
        }

        _activeSlotIds = ids;
        Log.Debug("Slots locked: " + _activeSlotIds.Count);
    }
}
