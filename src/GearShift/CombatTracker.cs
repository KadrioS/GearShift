using System;
using UnityEngine;

namespace GearShift;

internal static class CombatTracker
{
    private static readonly Action<float, Character> OnDamaged = HandleDamaged;

    private static Player? _watched;

    public static float LastDamageTime { get; private set; } = float.NegativeInfinity;
    public static float LastCombatTime { get; private set; } = float.NegativeInfinity;

    public static void MarkCombat()
    {
        LastCombatTime = Time.time;
    }

    public static void Tick()
    {
        try
        {
            Player? player = Player.m_localPlayer;
            if (player != _watched)
            {
                if (_watched != null)
                {
                    _watched.m_onDamaged -= OnDamaged;
                }

                if (player != null)
                {
                    player.m_onDamaged += OnDamaged;
                }

                _watched = player;
                LastDamageTime = float.NegativeInfinity;
                LastCombatTime = float.NegativeInfinity;
            }
        }
        catch (Exception ex)
        {
            Log.Error("Combat tracking failed: " + ex);
        }
    }

    private static void HandleDamaged(float damage, Character attacker)
    {
        LastDamageTime = Time.time;
    }

    // A hit by or on the local player (CharacterDamagePatch), blocked or not; swings at air do not count.
    public static bool InCombat(float seconds)
    {
        return Time.time - LastCombatTime < seconds;
    }
}
