using System;
using HarmonyLib;

namespace GearShift.Patches;

// Player.UpdateActionQueue (private) is the only place a queue entry completes: it removes
// the entry and calls EquipItem. Our entry vanishing inside it therefore means completion;
// vanishing anywhere else is a cancellation, which EquipAdapter.Tick detects.
[HarmonyPatch(typeof(Player), "UpdateActionQueue")]
internal static class PlayerUpdateActionQueuePatch
{
    [HarmonyPrefix]
    private static void Prefix(Player __instance, out bool __state)
    {
        __state = false;
        try
        {
            __state = EquipAdapter.BeforeQueue(__instance);
        }
        catch (Exception ex)
        {
            Log.Error("UpdateActionQueue prefix failed: " + ex);
        }
    }

    [HarmonyPostfix]
    private static void Postfix(Player __instance, bool __state)
    {
        try
        {
            EquipAdapter.AfterQueue(__instance, __state);
        }
        catch (Exception ex)
        {
            EquipAdapter.Reset();
            Log.Error("Completing the switch failed: " + ex);
        }
    }
}
