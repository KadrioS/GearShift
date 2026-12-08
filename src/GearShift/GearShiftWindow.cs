using System;
using System.Collections.Generic;
using GearShift.Core;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GearShift;

internal static class GearShiftWindow
{
    private const float NameColumn = 150f;
    private const float Padding = 20f;
    private const float Header = 50f;
    private const float Footer = 100f;
    private const float RowGap = 10f;
    private const float ColumnHeader = 22f;
    // Four 130-unit footer buttons, 10 apart, inside the padding.
    private const float MinWidth = 590f;

    private const float InitialHeight = 300f;

    private static InventoryGui? _gui;
    private static GameObject? _panel;
    private static GameObject? _content;
    private static GameObject? _inventoryButton;
    private static bool _open;
    private static bool _dirty;
    private static bool _broken;
    private static bool _wasInventoryVisible;
    private static bool _confirmShown;
    private static bool _savingPosition;
    private static int _selected = -1;
    private static int _shownPending = -1;
    private static int _builtRows = -1;
    private static int _builtSlots = -1;
    private static bool _builtReadOnly;
    private static Inventory? _watchedInventory;
    private static TMP_Text? _titleText;
    private static string? _language;

    private static readonly List<GhostSlot> Slots = new List<GhostSlot>();
    private static readonly List<Text> Names = new List<Text>();
    private static readonly List<GameObject> ActiveLabels = new List<GameObject>();
    private static readonly Action OnInventoryChanged = MarkDirty;

    public static void MarkDirty()
    {
        _dirty = true;
    }

    public static void Toggle()
    {
        _open = !_open;
    }

    public static bool IsShown => _panel != null && _panel.activeSelf;

    public static bool IsConfirmShown => _confirmShown && UnifiedPopup.IsVisible();

    public static void CancelConfirm()
    {
        if (!_confirmShown)
        {
            return;
        }

        _confirmShown = false;
        if (UnifiedPopup.IsVisible())
        {
            UnifiedPopup.Pop();
        }
    }

    public static void Close()
    {
        _open = false;
    }

    public static void OpenWithInventory()
    {
        InventoryGui? gui = InventoryGui.instance;
        if (gui == null)
        {
            return;
        }

        if (!InventoryGui.IsVisible())
        {
            gui.Show(null);
            _open = true;
        }
        else
        {
            Toggle();
        }
    }

    public static void Tick()
    {
        try
        {
            if (_broken)
            {
                return;
            }

            InventoryGui? gui = InventoryGui.instance;
            if (gui == null)
            {
                _gui = null;
                return;
            }

            if (gui != _gui || _panel == null)
            {
                Build(gui);
            }

            WatchLanguage();

            bool inventoryVisible = InventoryGui.IsVisible();
            if (_wasInventoryVisible && !inventoryVisible)
            {
                SavePosition();
                _open = false;
            }

            _wasInventoryVisible = inventoryVisible;

            WatchInventory();

            bool show = inventoryVisible && _open;
            if (!show)
            {
                // The confirmation belongs to the window: it goes when the window goes.
                CancelConfirm();
            }

            if (_panel != null)
            {
                if (_panel.activeSelf != show)
                {
                    _panel.SetActive(show);
                    if (show)
                    {
                        KeepOnScreen();
                        _dirty = true;
                    }
                    else
                    {
                        SavePosition();
                    }
                }
            }

            // Start, completion and every cancel change it; only completion marks the window dirty itself.
            int pending = EquipAdapter.PendingTargetIndex;
            if (pending != _shownPending)
            {
                _shownPending = pending;
                _dirty = true;
            }

            if (inventoryVisible && _dirty)
            {
                _dirty = false;
                Player? player = Player.m_localPlayer;
                InventorySnapshot? snapshot = player == null || !PersistenceAdapter.IsLoaded ? null : InventorySnapshot.Take(player);
                RefreshTab(snapshot);
                if (show)
                {
                    Refresh(snapshot);
                }
            }

            if (show)
            {
                foreach (GhostSlot slot in Slots)
                {
                    slot.Blink();
                }
            }
        }
        catch (Exception ex)
        {
            Log.Error("GearShift window failed: " + ex);
            CancelConfirm();
            _broken = true;
            if (_panel != null)
            {
                _panel.SetActive(false);
            }
        }
    }

    // The window's labels are written at build time, so a language change in the settings menu
    // would leave them stale until the next restart.
    private static void WatchLanguage()
    {
        if (Localization.instance == null)
        {
            return;
        }

        string language = Localization.instance.GetSelectedLanguage();
        if (language == _language)
        {
            return;
        }

        bool changed = _language != null;
        _language = language;
        if (changed)
        {
            if (_titleText != null)
            {
                _titleText.text = Notifier.Localize(Tokens.WindowTitle);
            }

            _builtRows = -1;
            _dirty = true;
        }
    }

    private static void WatchInventory()
    {
        Player? player = Player.m_localPlayer;
        Inventory? inventory = player == null ? null : player.GetInventory();
        if (inventory != _watchedInventory)
        {
            if (_watchedInventory != null)
            {
                _watchedInventory.m_onChanged -= OnInventoryChanged;
            }

            if (inventory != null)
            {
                inventory.m_onChanged += OnInventoryChanged;
            }

            _watchedInventory = inventory;
            _dirty = true;
        }
    }

    private static void Build(InventoryGui gui)
    {
        _gui = gui;
        _builtRows = -1;
        _builtSlots = -1;
        Slots.Clear();
        Names.Clear();
        ActiveLabels.Clear();
        _dirty = true;

        GearShiftConfig cfg = GearShiftRuntime.Config;
        _panel = GUIManager.Instance.CreateWoodpanel(
            gui.transform,
            new Vector2(0.5f, 0.5f),
            new Vector2(0.5f, 0.5f),
            new Vector2(cfg.WindowPositionX.Value, cfg.WindowPositionY.Value),
            400f,
            InitialHeight,
            true);

        _panel.name = "GearShiftWindow";
        _panel.transform.SetAsLastSibling();
        _panel.SetActive(false);

        // The character panel's own title, so the window reads as a vanilla panel.
        GameObject titleObj = new GameObject("GearShiftTitle", typeof(RectTransform));
        titleObj.transform.SetParent(_panel.transform, false);

        RectTransform titleRect = (RectTransform)titleObj.transform;
        titleRect.anchorMin = titleRect.anchorMax = new Vector2(0.5f, 1f);
        titleRect.pivot = new Vector2(0.5f, 0.5f);
        titleRect.anchoredPosition = new Vector2(0f, -25f);
        titleRect.sizeDelta = new Vector2(300f, 30f);

        TextMeshProUGUI titleText = titleObj.AddComponent<TextMeshProUGUI>();
        TMP_Text? vanillaTitle = gui.m_playerName;
        if (vanillaTitle != null)
        {
            titleText.font = vanillaTitle.font;
            titleText.fontSharedMaterial = vanillaTitle.fontSharedMaterial;
            titleText.fontSize = vanillaTitle.fontSize;
            titleText.fontStyle = vanillaTitle.fontStyle;
            titleText.color = vanillaTitle.color;
        }
        else
        {
            titleText.fontSize = 20f;
            titleText.color = GUIManager.Instance.ValheimOrange;
        }

        titleText.alignment = TextAlignmentOptions.Center;
        titleText.textWrappingMode = TextWrappingModes.NoWrap;
        titleText.raycastTarget = false;
        titleText.text = Notifier.Localize(Tokens.WindowTitle);
        _titleText = titleText;

        _content = new GameObject("GearShiftContent", typeof(RectTransform));
        _content.transform.SetParent(_panel.transform, false);

        RectTransform contentRect = (RectTransform)_content.transform;
        contentRect.anchorMin = Vector2.zero;
        contentRect.anchorMax = Vector2.one;
        contentRect.offsetMin = Vector2.zero;
        contentRect.offsetMax = Vector2.zero;

        _inventoryButton = InventoryButton.Create(gui);
    }

    private static void Refresh(InventorySnapshot? snapshot)
    {
        if (!PersistenceAdapter.IsLoaded)
        {
            return;
        }

        SetStore store = PersistenceAdapter.Store;
        GearShiftConfig cfg = GearShiftRuntime.Config;
        if (!store.IsReadOnly)
        {
            store.EnsureCount(cfg.SetCount.Value);
        }

        int rows = store.IsReadOnly ? 0 : Math.Min(cfg.SetCount.Value, store.Sets.Count);
        int slots = GearShiftRuntime.ActiveSlotIds.Count;

        if (rows != _builtRows || slots != _builtSlots || store.IsReadOnly != _builtReadOnly)
        {
            Layout(rows, slots, store.IsReadOnly);
        }

        if (store.IsReadOnly)
        {
            return;
        }

        if (_selected < 0 || _selected >= rows)
        {
            _selected = store.ActiveIndex >= 0 && store.ActiveIndex < rows ? store.ActiveIndex : 0;
        }

        IReadOnlyList<ItemSnapshot> items = snapshot == null ? new ItemSnapshot[0] : snapshot.Items;
        int target = EquipAdapter.PendingTargetIndex;
        SwitchPlan? pendingPlan = null;
        if (target >= 0 && target < rows)
        {
            pendingPlan = SwitchPlanner.Plan(store.Sets[target], EquipAdapter.LeavingSet(store, target), GearShiftRuntime.ActiveSlotIds, items);
        }

        for (int i = 0; i < rows; i++)
        {
            LoadoutSet set = store.Sets[i];
            Names[i].text = Notifier.DisplayName(set, i);
            Names[i].color = i == _selected ? GUIManager.Instance.ValheimOrange : GUIManager.Instance.ValheimBeige;
            ActiveLabels[i].SetActive(i == store.ActiveIndex);

            SwitchPlan plan = SwitchPlanner.Plan(set, GearShiftRuntime.ActiveSlotIds, items);
            for (int j = 0; j < slots; j++)
            {
                bool queued = false;
                if (pendingPlan != null)
                {
                    SlotOutcome pendingOutcome = pendingPlan.Slots[j].Outcome;
                    queued = (i == target && pendingOutcome == SlotOutcome.Equip) ||
                             (i == store.ActiveIndex && pendingOutcome == SlotOutcome.Unequip);
                }

                Slots[i * slots + j].Show(plan.Slots[j], snapshot, queued);
            }
        }
    }

    private static void Layout(int rows, int slots, bool readOnly)
    {
        if (_content != null)
        {
            Transform contentTransform = _content.transform;
            for (int k = contentTransform.childCount - 1; k >= 0; k--)
            {
                UnityEngine.Object.Destroy(contentTransform.GetChild(k).gameObject);
            }
        }

        Slots.Clear();
        Names.Clear();
        ActiveLabels.Clear();

        if (_gui == null || _panel == null || _content == null)
        {
            return;
        }

        float pitch = _gui.m_playerGrid.m_elementSpace;
        float width = Mathf.Max(MinWidth, Padding + NameColumn + RowGap + slots * pitch + Padding);
        float height = Header + ColumnHeader + rows * (pitch + RowGap) + Footer;

        if (readOnly)
        {
            width = 500f;
            height = 120f;
        }

        RectTransform panelRect = (RectTransform)_panel.transform;
        // The pivot is the centre, so the window grows and shrinks around the point it was left at.
        panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, width);
        panelRect.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
        KeepOnScreen();

        if (readOnly)
        {
            GameObject roTextObj = GUIManager.Instance.CreateText(
                Notifier.Localize(Tokens.MsgReadonly),
                _content.transform,
                new Vector2(0.5f, 0.5f),
                new Vector2(0.5f, 0.5f),
                new Vector2(0f, -10f),
                GUIManager.Instance.AveriaSerifBold,
                16,
                GUIManager.Instance.ValheimBeige,
                true,
                Color.black,
                460f,
                60f,
                false);

            Text roText = roTextObj.GetComponent<Text>();
            if (roText != null)
            {
                roText.alignment = TextAnchor.MiddleCenter;
            }

            _builtRows = 0;
            _builtSlots = slots;
            _builtReadOnly = true;
            return;
        }

        for (int j = 0; j < slots; j++)
        {
            GameObject headerObj = GUIManager.Instance.CreateText(
                Notifier.Localize(GearShiftRuntime.SlotToken(GearShiftRuntime.ActiveSlotIds[j])),
                _content.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(Padding + NameColumn + RowGap + j * pitch + pitch / 2f, -(Header + ColumnHeader / 2f)),
                GUIManager.Instance.AveriaSerifBold,
                14,
                GUIManager.Instance.ValheimBeige,
                true,
                Color.black,
                pitch,
                ColumnHeader,
                false);

            Text headerText = headerObj.GetComponent<Text>();
            if (headerText != null)
            {
                // A long translated slot name shrinks to fit its column.
                headerText.alignment = TextAnchor.MiddleCenter;
                headerText.resizeTextForBestFit = true;
                headerText.resizeTextMinSize = 9;
                headerText.resizeTextMaxSize = 14;
                headerText.horizontalOverflow = HorizontalWrapMode.Wrap;
                headerText.verticalOverflow = VerticalWrapMode.Truncate;
            }
        }

        for (int i = 0; i < rows; i++)
        {
            float rowCenterY = -(Header + ColumnHeader + i * (pitch + RowGap) + pitch / 2f);

            GameObject nameButton = GUIManager.Instance.CreateButton(
                string.Empty,
                _content.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(Padding + NameColumn / 2f, rowCenterY + 8f),
                NameColumn,
                30f);
            MuteSelectSound(nameButton);

            Text nameText = nameButton.GetComponentInChildren<Text>();
            if (nameText != null)
            {
                Names.Add(nameText);
            }

            Button btn = nameButton.GetComponent<Button>();
            if (btn != null)
            {
                int index = i;
                btn.onClick.AddListener(() =>
                {
                    try
                    {
                        Select(index);
                    }
                    catch (Exception ex)
                    {
                        Log.Error("Set select failed: " + ex);
                    }
                });
            }

            GameObject activeObj = GUIManager.Instance.CreateText(
                Notifier.Localize(Tokens.Active),
                _content.transform,
                new Vector2(0f, 1f),
                new Vector2(0f, 1f),
                new Vector2(Padding + NameColumn / 2f, rowCenterY - 20f),
                GUIManager.Instance.AveriaSerifBold,
                14,
                GUIManager.Instance.ValheimOrange,
                true,
                Color.black,
                NameColumn,
                20f,
                false);

            Text activeText = activeObj.GetComponent<Text>();
            if (activeText != null)
            {
                activeText.alignment = TextAnchor.MiddleCenter;
            }

            ActiveLabels.Add(activeObj);
            activeObj.SetActive(false);

            for (int j = 0; j < slots; j++)
            {
                GhostSlot slot = GhostSlot.Create(
                    _gui.m_playerGrid.m_elementPrefab,
                    _content.transform,
                    new Vector2(Padding + NameColumn + RowGap + j * pitch + pitch / 2f, rowCenterY),
                    i,
                    GearShiftRuntime.ActiveSlotIds[j],
                    OnSlotLeft,
                    OnSlotRight);

                Slots.Add(slot);
            }
        }

        AddFooterButton(GUIManager.Instance.CreateButton(Notifier.Localize(Tokens.ButtonEquip), _content.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-210f, 70f), 130f, 30f), OnEquip, "Equip");
        AddFooterButton(GUIManager.Instance.CreateButton(Notifier.Localize(Tokens.ButtonCopy), _content.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-70f, 70f), 130f, 30f), OnCopyEquipped, "Copy equipped");
        AddFooterButton(GUIManager.Instance.CreateButton(Notifier.Localize(Tokens.ButtonRename), _content.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(70f, 70f), 130f, 30f), OnRename, "Rename");
        AddFooterButton(GUIManager.Instance.CreateButton(Notifier.Localize(Tokens.ButtonClear), _content.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(210f, 70f), 130f, 30f), OnClearSet, "Clear");
        AddFooterButton(GUIManager.Instance.CreateButton(Notifier.Localize(Tokens.ButtonClose), _content.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), 130f, 30f), Close, "Close");

        _builtRows = rows;
        _builtSlots = slots;
        _builtReadOnly = false;
    }

    // A stored offset may be from another resolution or an older meaning of the setting.
    private static void KeepOnScreen()
    {
        if (_panel == null)
        {
            return;
        }

        RectTransform panelRect = (RectTransform)_panel.transform;
        RectTransform? parent = panelRect.parent as RectTransform;
        if (parent == null)
        {
            return;
        }

        Rect area = parent.rect;
        if (area.width <= 0f || area.height <= 0f)
        {
            return;
        }

        Vector2 size = panelRect.rect.size;
        float maxX = Mathf.Max(0f, (area.width - size.x) / 2f);
        float maxY = Mathf.Max(0f, (area.height - size.y) / 2f);
        panelRect.anchoredPosition = new Vector2(
            Mathf.Clamp(panelRect.anchoredPosition.x, -maxX, maxX),
            Mathf.Clamp(panelRect.anchoredPosition.y, -maxY, maxY));
    }

    // Jotunn's button style adds Valheim's gamepad "select" sound; a mouse click selects a button
    // before clicking it, so the first click on each button played two sounds.
    internal static void MuteSelectSound(GameObject button)
    {
        ButtonSfx sfx = button.GetComponent<ButtonSfx>();
        if (sfx != null)
        {
            sfx.m_selectSfxPrefab = null;
        }
    }

    private static void AddFooterButton(GameObject button, Action action, string what)
    {
        MuteSelectSound(button);
        Button? btn = button.GetComponent<Button>();
        if (btn != null)
        {
            btn.onClick.AddListener(() =>
            {
                try
                {
                    action();
                }
                catch (Exception ex)
                {
                    Log.Error(what + " failed: " + ex);
                }
            });
        }
    }

    private static bool TryGetEditableStore(out SetStore store)
    {
        store = PersistenceAdapter.Store;
        return PersistenceAdapter.IsLoaded && !store.IsReadOnly;
    }

    private static void Commit()
    {
        EquipAdapter.CancelForEdit();
        SetStore store = PersistenceAdapter.Store;
        int active = store.ActiveIndex;
        if (active >= 0 && active < store.Sets.Count && !store.Sets[active].HasEntryIn(GearShiftRuntime.ActiveSlotIds))
        {
            store.SetActive(-1);
        }

        PersistenceAdapter.Save();
        MarkDirty();
    }

    private static void Select(int index)
    {
        _selected = index;
        _dirty = true;
    }

    private static void OnSlotLeft(GhostSlot slot)
    {
        Select(slot.SetIndex);

        InventoryGui? gui = InventoryGui.instance;
        if (gui == null)
        {
            return;
        }

        ItemDrop.ItemData? carried = InventoryDrag.Carried(gui);
        if (carried == null)
        {
            return;
        }

        if (!TryGetEditableStore(out SetStore store))
        {
            return;
        }

        Player? player = Player.m_localPlayer;
        if (player == null)
        {
            return;
        }

        if (InventoryDrag.CarriedFrom(gui) != player.GetInventory())
        {
            // Centre, as vanilla's own inventory refusals: the top-left area is under the inventory.
            Log.Debug("Assign refused: carried item is not from the player's inventory.");
            Notifier.Show(Notifier.Localize(Tokens.MsgInventoryOnly), MessageHud.MessageType.Center);
            return;
        }

        bool fits = SlotAdapter.Fits(carried, slot.SlotId);

        if (!fits)
        {
            Log.Debug("Assign refused: " + carried.m_shared.m_name + " does not fit " + slot.SlotId + ".");
            Notifier.Show(Notifier.Localize(Tokens.MsgDoesNotFit, Notifier.Localize(carried.m_shared.m_name)), MessageHud.MessageType.Center);
            return;
        }

        ItemRef? itemRef = InventorySnapshot.RefOf(carried);
        if (itemRef == null)
        {
            return;
        }

        if (store.SetEntry(slot.SetIndex, slot.SlotId, itemRef))
        {
            InventoryDrag.Release(gui);
            Commit();
        }
    }

    private static void OnSlotRight(GhostSlot slot)
    {
        if (!TryGetEditableStore(out SetStore store))
        {
            return;
        }

        Select(slot.SetIndex);

        if (store.ClearEntry(slot.SetIndex, slot.SlotId))
        {
            Commit();
        }
    }

    private static void OnCopyEquipped()
    {
        if (!TryGetEditableStore(out SetStore store) || _selected < 0 || _selected >= store.Sets.Count)
        {
            return;
        }

        Player? player = Player.m_localPlayer;
        if (player == null)
        {
            return;
        }

        InventorySnapshot snapshot = InventorySnapshot.Take(player);
        EquippedCapture.Capture(store, _selected, GearShiftRuntime.ActiveSlotIds, snapshot.Items);
        Commit();
    }

    private static void OnEquip()
    {
        if (!PersistenceAdapter.IsLoaded || _selected < 0)
        {
            return;
        }

        Player? player = Player.m_localPlayer;
        if (player == null)
        {
            return;
        }

        InputController.SwitchTo(player, _selected);
    }

    private static void OnRename()
    {
        if (!TryGetEditableStore(out SetStore store) || _selected < 0 || _selected >= store.Sets.Count)
        {
            return;
        }

        TextInput? input = TextInput.instance;
        if (input == null)
        {
            Log.Warning("Rename unavailable: no text input.");
            return;
        }

        input.RequestText(new RenameReceiver(store, _selected), Tokens.RenameTopic, SetNameRules.MaxLength);
    }

    private static void OnClearSet()
    {
        if (!TryGetEditableStore(out SetStore store) || _selected < 0 || _selected >= store.Sets.Count)
        {
            return;
        }

        int index = _selected;
        LoadoutSet set = store.Sets[index];
        if (!set.HasEntryIn(GearShiftRuntime.ActiveSlotIds))
        {
            return;
        }

        if (!UnifiedPopup.IsAvailable())
        {
            Log.Warning("Clear unavailable: no popup.");
            return;
        }

        CancelConfirm();
        _confirmShown = true;
        // localizeText false: the header is the player's own set name. No coverBackground: vanilla's
        // cover is a full-screen picture, not a dimmer.
        UnifiedPopup.Push(new YesNoPopup(
            Notifier.DisplayName(set, index),
            Notifier.Localize(Tokens.ConfirmClear),
            () => OnClearConfirmed(index),
            CancelConfirm,
            false,
            false));
    }

    private static void OnClearConfirmed(int index)
    {
        try
        {
            CancelConfirm();
            if (!TryGetEditableStore(out SetStore store) || index < 0 || index >= store.Sets.Count)
            {
                return;
            }

            if (store.ClearSet(index, GearShiftRuntime.ActiveSlotIds))
            {
                Commit();
            }
        }
        catch (Exception ex)
        {
            Log.Error("Clear failed: " + ex);
        }
    }

    private static void SavePosition()
    {
        if (_panel == null)
        {
            return;
        }

        GearShiftConfig cfg = GearShiftRuntime.Config;
        RectTransform panelRect = (RectTransform)_panel.transform;
        float x = panelRect.anchoredPosition.x;
        float y = panelRect.anchoredPosition.y;
        _savingPosition = true;
        try
        {
            if (!Mathf.Approximately(cfg.WindowPositionX.Value, x))
            {
                cfg.WindowPositionX.Value = x;
            }

            if (!Mathf.Approximately(cfg.WindowPositionY.Value, y))
            {
                cfg.WindowPositionY.Value = y;
            }
        }
        finally
        {
            _savingPosition = false;
        }
    }

    // The configuration manager, or a hand edit of the file, changed an offset: move the window now.
    internal static void ApplyPosition()
    {
        if (_panel == null || _savingPosition)
        {
            return;
        }

        GearShiftConfig cfg = GearShiftRuntime.Config;
        RectTransform panelRect = (RectTransform)_panel.transform;
        Vector2 target = new Vector2(cfg.WindowPositionX.Value, cfg.WindowPositionY.Value);
        if (Mathf.Approximately(panelRect.anchoredPosition.x, target.x)
            && Mathf.Approximately(panelRect.anchoredPosition.y, target.y))
        {
            return;
        }

        panelRect.anchoredPosition = target;
        KeepOnScreen();
    }

    private static void RefreshTab(InventorySnapshot? snapshot)
    {
        if (!PersistenceAdapter.IsLoaded)
        {
            return;
        }

        InventoryButton.Refresh(PersistenceAdapter.Store, GearShiftRuntime.ActiveSlotIds, snapshot);
    }
}
