using System;
using HarmonyLib;

namespace GearShift.Patches;

// Equipping and unequipping do not raise Inventory.m_onChanged, so the window's equipped
// markers need this signal. Local player only; marking dirty is a flag write.
[HarmonyPatch]
internal static class HumanoidEquipPatch
{
    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.EquipItem))]
    [HarmonyPostfix]
    private static void EquipPostfix(Humanoid __instance)
    {
        Mark(__instance);
    }

    [HarmonyPatch(typeof(Humanoid), nameof(Humanoid.UnequipItem))]
    [HarmonyPostfix]
    private static void UnequipPostfix(Humanoid __instance)
    {
        Mark(__instance);
    }

    private static void Mark(Humanoid humanoid)
    {
        try
        {
            if (humanoid != null && humanoid == Player.m_localPlayer)
            {
                GearShiftWindow.MarkDirty();
            }
        }
        catch (Exception ex)
        {
            Log.Error("Humanoid equip patch failed: " + ex);
        }
    }
}
