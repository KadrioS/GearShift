using System;
using GearShift.Core;

namespace GearShift;

internal static class GearShiftApi
{
    public const int ApiVersion = 1;

    public static bool IsSwitching => EquipAdapter.IsSwitching;

    public static event Action<string>? SwitchCompleted;

    public static bool RegisterSlot(GearShiftSlot slot)
    {
        if (slot == null)
        {
            Log.Warning("API slot null rejected: slot is null.");
            return false;
        }

        string id = slot.Id ?? "null";
        if (slot.Id == null || slot.DisplayNameToken == null || slot.Accepts == null || slot.GetEquipped == null || slot.Equip == null)
        {
            Log.Warning("API slot " + id + " rejected: missing required field or callback.");
            return false;
        }

        RegistrationResult result = GearShiftRuntime.Registry.Register(new SlotDescriptor(slot.Id, slot.DisplayNameToken, slot.Order));
        if (result != RegistrationResult.Accepted)
        {
            Log.Warning("API slot " + slot.Id + " rejected: " + result + ".");
            return false;
        }

        ApiSlots.Add(slot);
        Log.Info("API slot " + slot.Id + " registered.");
        return true;
    }

    internal static void RaiseSwitchCompleted(string setName)
    {
        Action<string>? handlers = SwitchCompleted;
        if (handlers == null)
        {
            return;
        }

        Delegate[] list = handlers.GetInvocationList();
        for (int i = 0; i < list.Length; i++)
        {
            try
            {
                ((Action<string>)list[i])(setName);
            }
            catch (Exception ex)
            {
                Log.Warning("SwitchCompleted handler threw: " + ex.Message);
            }
        }
    }
}
