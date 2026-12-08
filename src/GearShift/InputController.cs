using System;
using System.Collections.Generic;
using BepInEx.Configuration;
using GearShift.Core;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace GearShift;

internal static class InputController
{
    private const int SetKeyCount = 5;
    private static int _skipIndex = -1;

    public static void ResetSkip()
    {
        _skipIndex = -1;
    }

    public static void Tick()
    {
        // Every key is read directly: Jotunn refuses to register a button whose key is unbound
        // (None), and a key bound later would never fire.
        GearShiftConfig cfg = GearShiftRuntime.Config;
        bool cycle = KeyDown(cfg.CycleKey.Value);
        bool window = KeyDown(cfg.WindowKey.Value);
        int setKey = -1;
        IReadOnlyList<ConfigEntry<KeyCode>> setKeys = cfg.SetKeys;
        for (int i = 0; i < SetKeyCount && i < setKeys.Count; i++)
        {
            if (KeyDown(setKeys[i].Value))
            {
                setKey = i;
                break;
            }
        }

        if (!cycle && !window && setKey < 0)
        {
            return;
        }

        try
        {
            Player? player = Player.m_localPlayer;
            if (player == null || !CanTakeInput(player))
            {
                Log.Debug("Cycle key ignored: no player or input blocked.");
                return;
            }

            if (window)
            {
                GearShiftWindow.OpenWithInventory();
            }

            if (cycle)
            {
                Cycle(player);
            }

            if (setKey >= 0 && !cycle)
            {
                SwitchTo(player, setKey);
            }
        }
        catch (Exception ex)
        {
            Log.Error("Cycle key failed: " + ex);
        }
    }

    private static bool KeyDown(KeyCode key)
    {
        return key != KeyCode.None && ZInput.GetKeyDown(key, false);
    }

    private static bool CanTakeInput(Player player)
    {
        if (Chat.instance != null && Chat.instance.HasFocus())
        {
            return false;
        }

        if (global::Console.IsVisible())
        {
            return false;
        }

        if (TextInput.IsVisible())
        {
            return false;
        }

        if (UnifiedPopup.IsVisible())
        {
            return false;
        }

        if (StoreGui.IsVisible())
        {
            return false;
        }

        if (Menu.IsVisible())
        {
            return false;
        }

        if (TextViewer.instance != null && TextViewer.instance.IsVisible())
        {
            return false;
        }

        if (Minimap.IsOpen())
        {
            return false;
        }

        if (GameCamera.InFreeFly())
        {
            return false;
        }

        if (PlayerCustomizaton.IsBarberGuiVisible())
        {
            return false;
        }

        if (Hud.instance != null && Hud.instance.m_buildUi != null && Hud.instance.m_buildUi.SearchFieldFocused)
        {
            return false;
        }

        if (TextFieldFocused())
        {
            return false;
        }

        if (player.IsDead())
        {
            return false;
        }

        if (player.InCutscene())
        {
            return false;
        }

        if (player.IsTeleporting())
        {
            return false;
        }

        return true;
    }

    // Another mod's search box in the open inventory: keys are ignored there too.
    private static bool TextFieldFocused()
    {
        EventSystem? events = EventSystem.current;
        if (events == null)
        {
            return false;
        }

        GameObject? selected = events.currentSelectedGameObject;
        if (selected == null)
        {
            return false;
        }

        InputField? field = selected.GetComponent<InputField>();
        if (field != null && field.isFocused)
        {
            return true;
        }

        TMP_InputField? tmpField = selected.GetComponent<TMP_InputField>();
        return tmpField != null && tmpField.isFocused;
    }

    private static bool SwitchAllowed(Player player)
    {
        GearShiftConfig cfg = GearShiftRuntime.Config;
        if (!cfg.AllowSwitching.Value)
        {
            Notifier.Show(Notifier.Localize(Tokens.MsgDisabled));
            return false;
        }

        if (cfg.BlockInCombat.Value && CombatTracker.InCombat(cfg.CombatSeconds.Value))
        {
            Notifier.Show(Notifier.Localize(Tokens.MsgInCombat));
            return false;
        }

        return true;
    }

    private static void Cycle(Player player)
    {
        if (EquipAdapter.IsSwitching || !PersistenceAdapter.IsLoaded)
        {
            return;
        }

        SetStore store = PersistenceAdapter.Store;
        if (store.IsReadOnly)
        {
            Notifier.Show(Notifier.Localize(Tokens.MsgReadonly));
            return;
        }

        if (!SwitchAllowed(player))
        {
            return;
        }

        int from = _skipIndex >= 0 ? _skipIndex : store.ActiveIndex;
        int next = SetCycle.Next(store.Sets, GearShiftRuntime.Config.SetCount.Value, from, GearShiftRuntime.ActiveSlotIds);
        if (next < 0)
        {
            Notifier.Show(Notifier.Localize(Tokens.MsgNoSets));
            return;
        }

        SwitchStartResult result = EquipAdapter.TryStart(player, next);
        switch (result)
        {
            case SwitchStartResult.NothingToEquip:
                _skipIndex = next;
                break;

            case SwitchStartResult.Started:
                // EquipAdapter.Complete resets it; a cancelled switch keeps the position.
                break;

            case SwitchStartResult.AlreadyEquipped:
                _skipIndex = -1;
                break;

            case SwitchStartResult.Blocked:
            case SwitchStartResult.Busy:
                break;
        }
    }

    internal static void SwitchTo(Player player, int index)
    {
        if (EquipAdapter.IsSwitching || !PersistenceAdapter.IsLoaded)
        {
            return;
        }

        SetStore store = PersistenceAdapter.Store;
        if (store.IsReadOnly)
        {
            Notifier.Show(Notifier.Localize(Tokens.MsgReadonly));
            return;
        }

        if (index >= GearShiftRuntime.Config.SetCount.Value || index >= store.Sets.Count)
        {
            return;
        }

        if (!SwitchAllowed(player))
        {
            return;
        }

        SwitchStartResult result = EquipAdapter.TryStart(player, index);
        if (result == SwitchStartResult.Started || result == SwitchStartResult.AlreadyEquipped)
        {
            _skipIndex = -1;
        }
    }
}
