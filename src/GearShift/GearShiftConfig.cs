using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using UnityEngine;

namespace GearShift;

internal sealed class GearShiftConfig
{
    public ConfigEntry<int> SetCount { get; }

    public ConfigEntry<float> SwitchDurationMultiplier { get; }

    public ConfigEntry<bool> AllowSwitching { get; }

    public ConfigEntry<bool> BlockInCombat { get; }

    public ConfigEntry<int> CombatSeconds { get; }

    public ConfigEntry<bool> CancelOnMove { get; }

    public ConfigEntry<bool> CancelOnDamage { get; }

    public ConfigEntry<bool> UnequipPreviousSet { get; }

    public ConfigEntry<KeyCode> CycleKey { get; }

    public ConfigEntry<KeyCode> WindowKey { get; }

    public IReadOnlyList<ConfigEntry<KeyCode>> SetKeys { get; }

    public ConfigEntry<float> WindowPositionX { get; }

    public ConfigEntry<float> WindowPositionY { get; }

    public ConfigEntry<float> InventoryButtonOffsetX { get; }

    public ConfigEntry<float> InventoryButtonOffsetY { get; }

    public ConfigEntry<bool> EnableDebugLogging { get; }

    public GearShiftConfig(ConfigFile config)
    {
        if (config == null)
        {
            throw new ArgumentNullException(nameof(config));
        }

        SetCount = config.Bind(
            "General",
            "SetCount",
            3,
            Synced("Number of loadout sets. Lowering it hides sets; it never deletes them.", new AcceptableValueRange<int>(2, 5)));

        SwitchDurationMultiplier = config.Bind(
            "General",
            "SwitchDurationMultiplier",
            1f,
            Synced("Multiplies the vanilla equip duration of a set switch.", new AcceptableValueRange<float>(0f, 5f)));

        AllowSwitching = config.Bind(
            "General",
            "AllowSwitching",
            true,
            Synced("Allows switching sets at all. Editing sets in the window is always allowed.", null));

        BlockInCombat = config.Bind(
            "General",
            "BlockInCombat",
            false,
            Synced("Refuses a switch while in combat: within CombatSeconds of a hit by or on you, blocked or not. Swinging at nothing does not count.", null));

        CombatSeconds = config.Bind(
            "General",
            "CombatSeconds",
            10,
            Synced("How many seconds after a hit by or on you count as combat for BlockInCombat.", new AcceptableValueRange<int>(1, 60)));

        CancelOnMove = config.Bind(
            "General",
            "CancelOnMove",
            false,
            Synced("Cancels a running switch when the player moves.", null));

        CancelOnDamage = config.Bind(
            "General",
            "CancelOnDamage",
            false,
            Synced("Cancels a running switch when the player takes damage.", null));

        UnequipPreviousSet = config.Bind(
            "Switching",
            "UnequipPreviousSet",
            false,
            new ConfigDescription("Takes off what the previous set put on in slots the new set leaves empty. A piece put on by hand is never taken off. Your own setting; the server does not change it."));

        CycleKey = config.Bind(
            "Input",
            "CycleKey",
            KeyCode.H,
            new ConfigDescription("Switches to the next saved set."));

        WindowKey = config.Bind(
            "Input",
            "WindowKey",
            KeyCode.J,
            new ConfigDescription("Opens the GearShift window together with the inventory."));

        var setKeys = new ConfigEntry<KeyCode>[5];
        for (int n = 1; n <= 5; n++)
        {
            setKeys[n - 1] = config.Bind(
                "Input",
                "Set" + n + "Key",
                KeyCode.None,
                new ConfigDescription("Switches straight to set " + n + ". Unbound by default."));
        }

        SetKeys = setKeys;

        WindowPositionX = config.Bind(
            "UI",
            "WindowPositionX",
            0f,
            new ConfigDescription("Window offset from the centre of the screen, horizontal; positive moves it right. Applies at once. Written when the window is moved."));

        WindowPositionY = config.Bind(
            "UI",
            "WindowPositionY",
            0f,
            new ConfigDescription("Window offset from the centre of the screen, vertical; positive moves it up. Applies at once. Written when the window is moved."));

        InventoryButtonOffsetX = config.Bind(
            "UI",
            "InventoryButtonOffsetX",
            0f,
            new ConfigDescription("Set tab adjustment from its place at the left edge of the character panel, horizontal. Applied immediately."));

        InventoryButtonOffsetY = config.Bind(
            "UI",
            "InventoryButtonOffsetY",
            0f,
            new ConfigDescription("Set tab adjustment from its place at the left edge of the character panel, vertical. Applied immediately."));

        EnableDebugLogging = config.Bind(
            "Debug",
            "EnableDebugLogging",
            false,
            new ConfigDescription("Writes detailed GearShift lines to the BepInEx log."));

        Log.DebugEnabled = EnableDebugLogging.Value;
        EnableDebugLogging.SettingChanged += (s, e) => Log.DebugEnabled = EnableDebugLogging.Value;
    }

    private static ConfigDescription Synced(string description, AcceptableValueBase? range)
    {
        return new ConfigDescription(
            description + " Set by the server when it runs GearShift.",
            range,
            new ConfigurationManagerAttributes { IsAdminOnly = true });
    }
}
