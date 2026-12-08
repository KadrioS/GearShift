using System;
using HarmonyLib;

namespace GearShift.Patches;

// Combat for BlockInCombat: Character.Damage runs on the attacker's machine, so it sees every
// hit the local player lands; Character.RPC_Damage (private) runs on the target's owner, so it
// sees every attack that reaches the local player, before blocking and armor reduce it.
[HarmonyPatch]
internal static class CharacterDamagePatch
{
    [HarmonyPatch(typeof(Character), nameof(Character.Damage))]
    [HarmonyPrefix]
    private static void DamagePrefix(Character __instance, HitData hit)
    {
        try
        {
            Player? local = Player.m_localPlayer;
            if (local == null || hit == null)
            {
                return;
            }

            if (__instance != local && hit.GetAttacker() == local)
            {
                CombatTracker.MarkCombat();
            }
        }
        catch (Exception ex)
        {
            Log.Error("Combat hit tracking failed: " + ex);
        }
    }

    [HarmonyPatch(typeof(Character), "RPC_Damage")]
    [HarmonyPrefix]
    private static void RpcDamagePrefix(Character __instance, HitData hit)
    {
        try
        {
            Player? local = Player.m_localPlayer;
            if (local == null || hit == null)
            {
                return;
            }

            if (__instance == local && hit.HaveAttacker())
            {
                CombatTracker.MarkCombat();
            }
        }
        catch (Exception ex)
        {
            Log.Error("Combat hit tracking failed: " + ex);
        }
    }
}
