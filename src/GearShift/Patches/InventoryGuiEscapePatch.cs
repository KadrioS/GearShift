using System;
using HarmonyLib;
using UnityEngine;

namespace GearShift.Patches;

// InventoryGui.Update (private) closes the inventory on Esc. While the GearShift window is
// shown, that Esc closes only the window, as vanilla does for its skills panel; skipping this
// one frame of Update also keeps the pause menu shut, since it opens only without inventory.
// While the rename box is open over the window, Update is skipped altogether (see Prefix).
// While GearShift's Clear confirmation is up, Update is skipped too and Esc answers No; vanilla's popup has no Esc.
[HarmonyPatch(typeof(InventoryGui), "Update")]
internal static class InventoryGuiEscapePatch
{
    [HarmonyPrefix]
    private static bool Prefix()
    {
        try
        {
            if (GearShiftWindow.IsConfirmShown)
            {
                Player? player = Player.m_localPlayer;
                if (player == null || player.IsDead() || player.InCutscene() || player.IsTeleporting())
                {
                    GearShiftWindow.CancelConfirm();
                    return true;
                }

                if (ZInput.GetKeyDown(KeyCode.Escape) || ZInput.GetButtonDown("JoyButtonB"))
                {
                    GearShiftWindow.CancelConfirm();
                }

                return false;
            }

            // InventoryGui.Update checks no text input: typing E (Use) or Tab (Inventory), or Esc, in the
            // rename box would close the inventory. The box handles its own keys and Esc.
            if (GearShiftWindow.IsShown && TextInput.IsVisible())
            {
                return false;
            }

            if (GearShiftWindow.IsShown && ZInput.GetKeyDown(KeyCode.Escape) && !TextInput.IsVisible())
            {
                GearShiftWindow.Close();
                return false;
            }
        }
        catch (Exception ex)
        {
            Log.Error("Escape handling failed: " + ex);
        }

        return true;
    }
}
