using System;
using System.Collections.Generic;
using System.Text;
using GearShift.Core;
using HarmonyLib;
using UnityEngine;

namespace GearShift;

internal static class EquipAdapter
{
    private static readonly AccessTools.FieldRef<Player, List<Player.MinorActionData>> ActionQueue =
        AccessTools.FieldRefAccess<Player, List<Player.MinorActionData>>("m_actionQueue");

    private static GearShiftSwitchAction? _pending;
    private static Player? _pendingPlayer;
    private static float _pendingStartTime;
    private static readonly HashSet<string> LoggedDoesNotFit = new HashSet<string>(StringComparer.Ordinal);

    public static bool IsSwitching => _pending != null;

    // -1 while no switch runs; the window marks the set being put on.
    public static int PendingTargetIndex => _pending == null ? -1 : _pending.TargetIndex;

    public static void Reset()
    {
        _pending = null;
        _pendingPlayer = null;
    }

    private static bool IsQueued(Player player, GearShiftSwitchAction action)
    {
        List<Player.MinorActionData>? queue = ActionQueue(player);
        if (queue == null)
        {
            return false;
        }

        for (int i = 0; i < queue.Count; i++)
        {
            if (ReferenceEquals(queue[i], action))
            {
                return true;
            }
        }

        return false;
    }

    internal static LoadoutSet? LeavingSet(SetStore store, int targetIndex)
    {
        if (!GearShiftRuntime.Config.UnequipPreviousSet.Value ||
            store.ActiveIndex < 0 ||
            store.ActiveIndex >= store.Sets.Count ||
            store.ActiveIndex == targetIndex)
        {
            return null;
        }

        return store.Sets[store.ActiveIndex];
    }

    public static SwitchStartResult TryStart(Player player, int index)
    {
        if (IsSwitching)
        {
            return SwitchStartResult.Busy;
        }

        SetStore store = PersistenceAdapter.Store;
        if (!PersistenceAdapter.IsLoaded || store.IsReadOnly || index < 0 || index >= store.Sets.Count)
        {
            Log.Debug("Switch refused: no usable set " + (index + 1));
            return SwitchStartResult.Blocked;
        }

        if (player.InAttack() || player.InDodge() || (player.IsSwimming() && !player.IsOnGround()))
        {
            Notifier.Show(Notifier.Localize(Tokens.MsgBlocked));
            return SwitchStartResult.Blocked;
        }

        LoadoutSet set = store.Sets[index];
        string name = Notifier.DisplayName(set, index);
        InventorySnapshot snapshot = InventorySnapshot.Take(player);
        SwitchPlan plan = SwitchPlanner.Plan(set, LeavingSet(store, index), GearShiftRuntime.ActiveSlotIds, snapshot.Items);
        SwitchSummary summary = SwitchSummary.From(plan);
        LogDoesNotFit(plan);

        if (plan.Kind == PlanKind.AlreadyEquipped)
        {
            if (Log.DebugEnabled)
            {
                Log.Debug("Switch not needed: set " + (index + 1) + " already equipped;" + DescribeSlots(plan));
            }

            store.SetActive(index);
            PersistenceAdapter.Save();
            GearShiftWindow.MarkDirty();
            Notifier.Show(Notifier.Localize(Tokens.MsgAlready, name));
            return SwitchStartResult.AlreadyEquipped;
        }

        if (plan.Kind == PlanKind.Switch && plan.Slowest != null)
        {
            ItemDrop.ItemData? slowest = snapshot.Resolve(plan.Slowest.Handle);
            if (slowest != null)
            {
                List<Player.MinorActionData>? queue = ActionQueue(player);
                if (queue == null)
                {
                    Log.Error("Player.m_actionQueue is null; switch not started.");
                    return SwitchStartResult.Blocked;
                }

                // Vanilla runs the queue in order: behind the player's own equip a switch would wait, or play twice.
                if (HasOtherAction(queue))
                {
                    Notifier.Show(Notifier.Localize(Tokens.MsgBlocked));
                    Log.Debug("Switch refused: another action is queued.");
                    return SwitchStartResult.Blocked;
                }

                // Tick would cancel it on the next frame.
                if (GearShiftRuntime.Config.CancelOnMove.Value && player.GetMoveDir().sqrMagnitude > 0.01f)
                {
                    Notifier.Show(Notifier.Localize(Tokens.MsgBlocked));
                    Log.Debug("Switch refused: moving with CancelOnMove.");
                    return SwitchStartResult.Blocked;
                }

                float duration = slowest.m_shared.m_equipDuration * GearShiftRuntime.Config.SwitchDurationMultiplier.Value;
                ItemDrop.ItemData? queued = QueuedItem(plan, snapshot, SlotOutcome.Equip);
                Player.MinorActionData.ActionType type = Player.MinorActionData.ActionType.Equip;
                if (queued == null)
                {
                    ItemDrop.ItemData? takeOff = QueuedItem(plan, snapshot, SlotOutcome.Unequip);
                    if (takeOff != null)
                    {
                        queued = takeOff;
                        type = Player.MinorActionData.ActionType.Unequip;
                    }
                }

                var action = new GearShiftSwitchAction(index, name)
                {
                    m_type = type,
                    m_item = queued,
                    m_duration = duration,
                    m_animation = "equipping",
                    m_progressText = Notifier.Localize(Tokens.Progress, name)
                };
                if (duration >= 1f)
                {
                    action.m_startEffect = player.m_equipStartEffects;
                }

                // As vanilla QueueEquipAction does (Player.CancelReloadAction): an equip ends a crossbow reload.
                RemoveReload(queue);
                queue.Add(action);
                _pending = action;
                _pendingPlayer = player;
                _pendingStartTime = Time.time;

                Log.Debug("Switch started: set " + (index + 1) + ", slowest " + slowest.m_shared.m_name + ", " + duration + " s");
                return SwitchStartResult.Started;
            }
        }

        Notifier.Show(Notifier.Localize(Tokens.MsgNothing, name));
        Notifier.ShowProblems(summary, null);
        return SwitchStartResult.NothingToEquip;
    }

    private static bool HasOtherAction(List<Player.MinorActionData> queue)
    {
        for (int i = 0; i < queue.Count; i++)
        {
            if (queue[i].m_type != Player.MinorActionData.ActionType.Reload)
            {
                return true;
            }
        }

        return false;
    }

    private static void RemoveReload(List<Player.MinorActionData> queue)
    {
        for (int i = queue.Count - 1; i >= 0; i--)
        {
            if (queue[i].m_type == Player.MinorActionData.ActionType.Reload)
            {
                queue.RemoveAt(i);
            }
        }
    }

    // An API-slot item must never be the queued item because vanilla would equip it into a vanilla slot on completion.
    private static ItemDrop.ItemData? QueuedItem(SwitchPlan plan, InventorySnapshot snapshot, SlotOutcome outcome)
    {
        ItemSnapshot? best = null;
        for (int i = 0; i < plan.Slots.Count; i++)
        {
            PlannedSlot slot = plan.Slots[i];
            if (slot.Outcome == outcome && slot.Item != null && SlotAdapter.IsVanilla(slot.SlotId))
            {
                if (best == null || slot.Item.EquipDuration > best.EquipDuration)
                {
                    best = slot.Item;
                }
            }
        }

        return best == null ? null : snapshot.Resolve(best.Handle);
    }

    public static bool BeforeQueue(Player player)
    {
        GearShiftSwitchAction? pending = _pending;
        if (pending == null || player != _pendingPlayer)
        {
            return false;
        }

        return IsQueued(player, pending);
    }

    public static void AfterQueue(Player player, bool wasQueued)
    {
        if (!wasQueued)
        {
            return;
        }

        GearShiftSwitchAction? pending = _pending;
        if (pending == null || player != _pendingPlayer)
        {
            return;
        }

        if (IsQueued(player, pending))
        {
            return;
        }

        Complete(player, pending);
    }

    private static void Complete(Player player, GearShiftSwitchAction action)
    {
        _pending = null;
        _pendingPlayer = null;

        SetStore store = PersistenceAdapter.Store;
        if (!PersistenceAdapter.IsLoaded || store.IsReadOnly || action.TargetIndex >= store.Sets.Count)
        {
            Log.Debug("Switch completion ignored: invalid store state.");
            return;
        }

        InventorySnapshot snapshot = InventorySnapshot.Take(player);
        SwitchPlan plan = SwitchPlanner.Plan(store.Sets[action.TargetIndex], LeavingSet(store, action.TargetIndex), GearShiftRuntime.ActiveSlotIds, snapshot.Items);
        SwitchSummary summary = SwitchSummary.From(plan);
        LogDoesNotFit(plan);

        var extraRefused = new List<ItemRef>();
        int worn = 0;
        for (int i = 0; i < plan.Slots.Count; i++)
        {
            PlannedSlot slot = plan.Slots[i];
            if (slot.Outcome == SlotOutcome.AlreadyWorn)
            {
                worn++;
            }
            else if (slot.Outcome == SlotOutcome.Equip)
            {
                ItemDrop.ItemData? item = slot.Item == null ? null : snapshot.Resolve(slot.Item.Handle);
                if (item != null && SlotAdapter.Equip(player, item, slot.SlotId))
                {
                    worn++;
                }
                else if (slot.Wanted != null)
                {
                    extraRefused.Add(slot.Wanted);
                }
            }
        }

        // With nothing of the target on (vanilla refuses every equip while
        // swimming), there is no switch, so no leftover comes off and the active set stays.
        if (worn == 0)
        {
            GearShiftWindow.MarkDirty();
            Notifier.Show(Notifier.Localize(Tokens.MsgNothing, action.DisplayName));
            Notifier.ShowProblems(summary, extraRefused);
            Log.Debug("Switch completion put nothing on: set " + (action.TargetIndex + 1) + ", " + extraRefused.Count + " refused at completion");
            return;
        }

        for (int i = 0; i < plan.Slots.Count; i++)
        {
            PlannedSlot slot = plan.Slots[i];
            if (slot.Outcome == SlotOutcome.Unequip)
            {
                ItemDrop.ItemData? item = slot.Item == null ? null : snapshot.Resolve(slot.Item.Handle);
                if (item != null && item.m_equipped)
                {
                    SlotAdapter.Unequip(player, item);
                    Log.Debug("Took off " + item.m_shared.m_name + " from " + slot.SlotId + " (previous set)");
                }
            }
        }

        store.SetActive(action.TargetIndex);
        InputController.ResetSkip();
        PersistenceAdapter.Save();
        GearShiftWindow.MarkDirty();
        Notifier.Show(Notifier.Localize(Tokens.MsgSwitched, action.DisplayName));
        Notifier.ShowProblems(summary, extraRefused);
        Log.Debug("Switch completed: set " + (action.TargetIndex + 1) + ", " + extraRefused.Count + " refused at completion");
        GearShiftApi.RaiseSwitchCompleted(action.DisplayName);
    }

    public static void Tick()
    {
        try
        {
            GearShiftSwitchAction? pending = _pending;
            if (pending == null)
            {
                return;
            }

            Player? player = _pendingPlayer;
            if (player == null || player != Player.m_localPlayer)
            {
                Reset();
                Log.Debug("Switch dropped: player gone.");
                return;
            }

            if (!IsQueued(player, pending))
            {
                Reset();
                Notifier.Show(Notifier.Localize(Tokens.MsgCancelled, pending.DisplayName));
                Log.Debug("Switch cancelled.");
                return;
            }

            GearShiftConfig cfg = GearShiftRuntime.Config;
            string? reason = null;
            if (cfg.CancelOnMove.Value && player.GetMoveDir().sqrMagnitude > 0.01f)
            {
                reason = "moved";
            }
            else if (cfg.CancelOnDamage.Value && CombatTracker.LastDamageTime >= _pendingStartTime)
            {
                reason = "damaged";
            }

            if (reason != null)
            {
                Cancel(player, pending, reason, MessageHud.MessageType.TopLeft);
            }
        }
        catch (Exception ex)
        {
            Reset();
            Log.Error("Switch tick failed: " + ex);
        }
    }

    private static void Cancel(Player player, GearShiftSwitchAction pending, string reason, MessageHud.MessageType messageType)
    {
        List<Player.MinorActionData>? queue = ActionQueue(player);
        if (queue != null)
        {
            // Player.ClearActionQueue is protected; removing our own entry stops the animation next frame.
            queue.Remove(pending);
        }

        Reset();
        Notifier.Show(Notifier.Localize(Tokens.MsgCancelled, pending.DisplayName), messageType);
        Log.Debug("Switch cancelled: " + reason + ".");
    }

    // The window calls this after any set edit: completion re-plans from the sets after vanilla has
    // already put on the queued piece, so an edit could leave that piece on alone.
    public static void CancelForEdit()
    {
        GearShiftSwitchAction? pending = _pending;
        if (pending == null)
        {
            return;
        }

        Player? player = _pendingPlayer;
        if (player == null)
        {
            Reset();
            return;
        }

        // Centre: the open inventory covers the top-left message area.
        Cancel(player, pending, "set edited", MessageHud.MessageType.Center);
    }

    // Names each slot's outcome, so a press that changes nothing shows which slot read as worn.
    private static string DescribeSlots(SwitchPlan plan)
    {
        var text = new StringBuilder();
        for (int i = 0; i < plan.Slots.Count; i++)
        {
            PlannedSlot slot = plan.Slots[i];
            text.Append(' ').Append(slot.SlotId).Append('=').Append(slot.Outcome);
            if (slot.Wanted != null)
            {
                text.Append(' ').Append(slot.Wanted.PrefabName);
            }

            text.Append(';');
        }

        return text.ToString();
    }

    private static void LogDoesNotFit(SwitchPlan plan)
    {
        for (int i = 0; i < plan.Slots.Count; i++)
        {
            PlannedSlot slot = plan.Slots[i];
            if (slot.Outcome == SlotOutcome.DoesNotFit && slot.Wanted != null)
            {
                string key = slot.SlotId + "|" + slot.Wanted.PrefabName;
                if (LoggedDoesNotFit.Add(key))
                {
                    Log.Warning("Item " + slot.Wanted.PrefabName + " no longer fits slot " + slot.SlotId + "; it is skipped.");
                }
            }
        }
    }
}
