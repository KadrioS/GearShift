using System;
using HarmonyLib;

namespace GearShift.Patches;

// Player.OnSpawned runs after Player.Load has restored m_customData, on first spawn and on
// every respawn, so it is the first point where this player's sets are known to be loaded.
[HarmonyPatch(typeof(Player), nameof(Player.OnSpawned))]
internal static class PlayerOnSpawnedPatch
{
    [HarmonyPostfix]
    private static void Postfix(Player __instance)
    {
        try
        {
            if (__instance == null || __instance != Player.m_localPlayer)
            {
                return;
            }

            GearShiftRuntime.LockSlots();
            PersistenceAdapter.Load(__instance);
            EquipAdapter.Reset();
            InputController.ResetSkip();
        }
        catch (Exception ex)
        {
            Log.Error("Loading sets failed: " + ex);
        }
    }
}
