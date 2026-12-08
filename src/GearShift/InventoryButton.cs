using System;
using System.Collections.Generic;
using System.Text;
using GearShift.Core;
using Jotunn.Managers;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GearShift;

internal static class InventoryButton
{
    private static RectTransform? _rect;
    private static bool _subscribed;
    private static Vector2 _basePosition;
    private static TMP_Text? _tabText;
    private static Image? _tabIcon;
    private static UITooltip? _tabTooltip;
    private static bool _isTab;
    private static RectTransform? _infoRect;
    private static float _edgeOffset;

    public static GameObject Create(InventoryGui gui)
    {
        _tabText = null;
        _tabIcon = null;
        _tabTooltip = null;
        _isTab = false;
        _infoRect = null;
        _edgeOffset = 0f;

        GameObject? tab = TryCreateTab(gui);
        GameObject result;
        if (tab != null)
        {
            result = tab;
        }
        else
        {
            Log.Warning("Set tab could not be built; using the Sets button.");
            result = CreateFallbackButton(gui);
        }

        GearShiftConfig cfg = GearShiftRuntime.Config;
        if (!_subscribed)
        {
            cfg.InventoryButtonOffsetX.SettingChanged += OnOffsetChanged;
            cfg.InventoryButtonOffsetY.SettingChanged += OnOffsetChanged;
            _subscribed = true;
        }

        return result;
    }

    private static GameObject CreateFallbackButton(InventoryGui gui)
    {
        GearShiftConfig cfg = GearShiftRuntime.Config;
        Transform parent = gui.m_info != null ? gui.m_info : gui.m_player;
        bool onInfo = parent != gui.m_player;
        GameObject button = GUIManager.Instance.CreateButton(
            Notifier.Localize(Tokens.ButtonOpen),
            parent,
            onInfo ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f),
            onInfo ? new Vector2(0f, 0.5f) : new Vector2(1f, 0.5f),
            Vector2.zero,
            70f,
            30f);

        button.name = "GearShiftInventoryButton";
        GearShiftWindow.MuteSelectSound(button);

        _rect = (RectTransform)button.transform;
        _rect.pivot = onInfo ? new Vector2(1f, 0.5f) : new Vector2(0f, 0.5f);
        _basePosition = Vector2.zero;
        Reposition();

        Button btnComponent = button.GetComponent<Button>();
        if (btnComponent != null)
        {
            btnComponent.onClick.AddListener(OnClick);
        }

        return button;
    }

    // A mirrored copy of vanilla's weight tab on the character panel's left edge. The inventory's
    // right-edge column is laid out by other mods with hard-coded offsets, so the tab stays out of it.
    private static GameObject? TryCreateTab(InventoryGui gui)
    {
        GameObject? tab = null;
        try
        {
            TMP_Text? weight = gui.m_weight;
            RectTransform? info = gui.m_info;
            if (weight == null || info == null)
            {
                Log.Warning("Set tab: weight text or character panel missing.");
                return null;
            }

            string layout = "weight " + Describe(weight.transform) + " | info " + Describe(info);
            RectTransform? weightRect = weight.transform.parent as RectTransform;
            RectTransform? inventoryPanel = weightRect == null ? null : weightRect.parent as RectTransform;
            Transform? infoParent = info.parent;
            if (weightRect == null || inventoryPanel == null || infoParent == null)
            {
                Log.Warning("Set tab: weight tab or character panel has no parent. " + layout);
                return null;
            }

            _edgeOffset = weightRect.localPosition.x - inventoryPanel.rect.xMax;
            Vector2 size = weightRect.rect.size;

            // A child of the panel, not a sibling: the inventory's open animation moves the panel,
            // and a position computed from it mid-animation leaves the tab off-screen.
            tab = UnityEngine.Object.Instantiate(weightRect.gameObject, info);
            tab.name = "GearShiftSetTab";
            // Behind the panel's frame (Bkg), which covers the tab's inner end, but in front of its
            // wide drop shadow (Darken), which would dim it; the vanilla tabs sit the same way.
            Transform? darken = info.Find("Darken");
            tab.transform.SetSiblingIndex(darken != null ? darken.GetSiblingIndex() + 1 : 0);

            _rect = (RectTransform)tab.transform;
            _rect.anchorMin = new Vector2(0f, 0.5f);
            _rect.anchorMax = new Vector2(0f, 0.5f);
            _rect.pivot = new Vector2(weightRect.pivot.x, 0.5f);
            _rect.sizeDelta = size;
            Vector3 localScale = _rect.localScale;
            _rect.localScale = new Vector3(-localScale.x, localScale.y, localScale.z);

            _infoRect = info;
            Reposition();

            _tabText = tab.GetComponentInChildren<TMP_Text>(true);
            if (_tabText == null)
            {
                Log.Warning("Set tab: the copied tab has no text. " + layout);
                _infoRect = null;
                _edgeOffset = 0f;
                UnityEngine.Object.Destroy(tab);
                return null;
            }

            _tabText.overflowMode = TextOverflowModes.Ellipsis;
            _tabText.textWrappingMode = TextWrappingModes.NoWrap;

            // The smallest child image is the weight icon; the first one is the wood background.
            Image[] images = tab.GetComponentsInChildren<Image>(true);
            float smallest = float.MaxValue;
            for (int i = 0; i < images.Length; i++)
            {
                Rect area = images[i].rectTransform.rect;
                if (images[i].gameObject != tab && area.width * area.height < smallest)
                {
                    smallest = area.width * area.height;
                    _tabIcon = images[i];
                }
            }

            string iconMaterial = _tabIcon != null ? _tabIcon.material.name : "none";
            if (_tabIcon != null)
            {
                _tabIcon.material = null; // an item's icon, drawn like the inventory's, not with the weight icon's look
            }

            if (_tabIcon != null && _tabText.transform.IsChildOf(_tabIcon.transform))
            {
                KeepReadable(_tabIcon.rectTransform);
            }
            else if (_tabIcon != null && _tabIcon.transform.IsChildOf(_tabText.transform))
            {
                KeepReadable(_tabText.rectTransform);
            }
            else
            {
                KeepReadable(_tabText.rectTransform);
                if (_tabIcon != null)
                {
                    KeepReadable(_tabIcon.rectTransform);

                    // The weight icon sits off the text's axis; an item icon reads as off centre there.
                    Vector3 iconPosition = _tabIcon.rectTransform.localPosition;
                    _tabIcon.rectTransform.localPosition = new Vector3(_tabText.rectTransform.localPosition.x, iconPosition.y, iconPosition.z);
                }
            }

            Image? background = tab.GetComponent<Image>();
            if (background == null)
            {
                background = tab.AddComponent<Image>();
                background.color = Color.clear;
            }

            background.raycastTarget = true;

            Button? button = tab.GetComponent<Button>();
            if (button == null)
            {
                button = tab.AddComponent<Button>();
            }

            button.targetGraphic = background;
            button.onClick.AddListener(OnClick);

            _tabTooltip = tab.GetComponent<UITooltip>();
            if (_tabTooltip == null)
            {
                _tabTooltip = tab.AddComponent<UITooltip>();
            }

            if (_tabTooltip.m_tooltipPrefab == null)
            {
                InventoryElement? element = null;
                if (gui.m_playerGrid != null && gui.m_playerGrid.m_elementPrefab != null)
                {
                    element = gui.m_playerGrid.m_elementPrefab.GetComponent<InventoryElement>();
                }

                if (element != null && element.m_tooltip != null)
                {
                    _tabTooltip.m_tooltipPrefab = element.m_tooltip.m_tooltipPrefab;
                }
            }

            if (Log.DebugEnabled)
            {
                Log.Debug("Set tab built from " + weightRect.name + " on " + info.name
                    + ", icon " + (_tabIcon != null ? _tabIcon.name : "none")
                    + ", tooltip " + (_tabTooltip.m_tooltipPrefab != null)
                    + ". " + layout
                    + " | tab local " + _rect.localPosition + " size " + _rect.sizeDelta + " edge offset " + _edgeOffset
                    + " | info sibling " + info.GetSiblingIndex() + " of " + infoParent.childCount + ", info image " + (info.GetComponent<Image>() != null) + ", info mask " + (info.GetComponent<RectMask2D>() != null || info.GetComponent<Mask>() != null)
                    + " | text pivot " + _tabText.rectTransform.pivot + " local " + _tabText.rectTransform.localPosition
                    + (_tabIcon != null ? " icon pivot " + _tabIcon.rectTransform.pivot + " local " + _tabIcon.rectTransform.localPosition + " size " + _tabIcon.rectTransform.rect.size + " parent " + _tabIcon.transform.parent.name : string.Empty)
                    + " | icon material was " + iconMaterial + " | info children" + DescribeChildren(info));
            }
            _isTab = true;
            return tab;
        }
        catch (Exception ex)
        {
            Log.Error("Set tab failed: " + ex);
            if (tab != null)
            {
                UnityEngine.Object.Destroy(tab);
            }

            _tabText = null;
            _tabIcon = null;
            _tabTooltip = null;
            _isTab = false;
            _infoRect = null;
            _edgeOffset = 0f;
            return null;
        }
    }

    // Undoes the tab's mirror for text or an icon; the shift keeps an off-centre pivot in place.
    private static void KeepReadable(RectTransform element)
    {
        Vector3 scale = element.localScale;
        element.localScale = new Vector3(-scale.x, scale.y, scale.z);
        Vector3 position = element.localPosition;
        element.localPosition = new Vector3(position.x + (1f - 2f * element.pivot.x) * element.rect.width * scale.x, position.y, position.z);
    }

    // Layout diagnostic: each child in draw order, with its size and image look.
    private static string DescribeChildren(Transform parent)
    {
        var sb = new StringBuilder();
        foreach (Transform child in parent)
        {
            Image? image = child.GetComponent<Image>();
            RectTransform? rect = child as RectTransform;
            sb.Append(" [").Append(child.name).Append(' ').Append(rect != null ? rect.rect.size.ToString() : "no rect")
                .Append(image != null ? " " + image.color + " " + image.material.name : string.Empty).Append(']');
        }

        return sb.ToString();
    }

    // Layout diagnostic: the transform and three ancestors with their layout.
    private static string Describe(Transform transform)
    {
        var sb = new StringBuilder();
        Transform? current = transform;
        for (int depth = 0; depth < 4 && current != null; depth++)
        {
            var rect = current as RectTransform;
            sb.Append(depth == 0 ? string.Empty : " < ").Append(current.name);
            if (rect != null)
            {
                sb.Append(" [min ").Append(rect.anchorMin).Append(" max ").Append(rect.anchorMax)
                    .Append(" pos ").Append(rect.anchoredPosition).Append(" size ").Append(rect.sizeDelta).Append(']');
            }

            current = current.parent;
        }

        return sb.ToString();
    }

    private static void Reposition()
    {
        if (_rect == null)
        {
            return;
        }

        GearShiftConfig cfg = GearShiftRuntime.Config;
        Vector2 offset = new Vector2(cfg.InventoryButtonOffsetX.Value, cfg.InventoryButtonOffsetY.Value);
        if (_infoRect != null)
        {
            _rect.anchoredPosition = new Vector2(-_edgeOffset, 0f) + offset;
            return;
        }

        _rect.anchoredPosition = _basePosition + offset;
    }

    public static void Refresh(SetStore store, IReadOnlyList<string> slotIds, InventorySnapshot? snapshot)
    {
        if (!_isTab || _tabText == null)
        {
            return;
        }

        Reposition();
        GearShiftConfig cfg = GearShiftRuntime.Config;
        var hintText = new StringBuilder();
        if (cfg.WindowKey.Value != KeyCode.None)
        {
            hintText.Append(Notifier.Localize(Tokens.TabHintWindow, KeyHintInjector.DescribeKey(cfg.WindowKey.Value)));
        }

        if (cfg.CycleKey.Value != KeyCode.None && cfg.AllowSwitching.Value)
        {
            if (hintText.Length > 0)
            {
                hintText.Append('\n');
            }

            hintText.Append(Notifier.Localize(Tokens.TabHintCycle, KeyHintInjector.DescribeKey(cfg.CycleKey.Value)));
        }

        string hint = hintText.ToString();

        int active = store.ActiveIndex;
        if (store.IsReadOnly || active < 0 || active >= store.Sets.Count)
        {
            _tabText.text = Notifier.Localize(Tokens.TabNone);
            if (_tabIcon != null)
            {
                _tabIcon.enabled = false;
            }

            if (_tabTooltip != null)
            {
                _tabTooltip.Set(Notifier.Localize(Tokens.TabNone), hint);
            }

            return;
        }

        LoadoutSet set = store.Sets[active];
        string name = Notifier.DisplayName(set, active);
        _tabText.text = name;

        ItemRef? firstRef = null;
        for (int i = 0; i < slotIds.Count; i++)
        {
            ItemRef? itemRef = set.Get(slotIds[i]);
            if (itemRef != null)
            {
                firstRef = itemRef;
                break;
            }
        }

        Sprite? sprite = firstRef != null ? ItemIcons.For(firstRef, null) : null;
        if (_tabIcon != null)
        {
            _tabIcon.sprite = sprite;
            _tabIcon.enabled = sprite != null;
            _tabIcon.color = Color.white;
        }

        StringBuilder sb = new StringBuilder();
        IReadOnlyList<ItemSnapshot> items = snapshot == null ? new ItemSnapshot[0] : snapshot.Items;
        SwitchPlan plan = SwitchPlanner.Plan(set, slotIds, items);

        bool hasLines = false;
        for (int i = 0; i < plan.Slots.Count; i++)
        {
            PlannedSlot slot = plan.Slots[i];
            if (slot.Wanted != null)
            {
                if (hasLines)
                {
                    sb.Append('\n');
                }

                hasLines = true;
                string quality = Notifier.Quality(slot.Wanted);
                string itemName = Notifier.ItemName(slot.Wanted) + (quality.Length > 0 ? " (" + quality + ")" : string.Empty);
                if (slot.Outcome == SlotOutcome.Missing || slot.Outcome == SlotOutcome.DoesNotFit || slot.Outcome == SlotOutcome.Refused)
                {
                    sb.Append("<color=red>").Append(itemName).Append("</color>");
                }
                else
                {
                    sb.Append(itemName);
                }
            }
        }

        if (hasLines && hint.Length > 0)
        {
            sb.Append("\n\n");
        }

        sb.Append(hint);

        if (_tabTooltip != null)
        {
            _tabTooltip.Set(name, sb.ToString());
        }
    }

    private static void OnOffsetChanged(object? sender, EventArgs e)
    {
        try
        {
            Reposition();
        }
        catch (Exception ex)
        {
            Log.Error("Inventory button reposition failed: " + ex);
        }
    }

    private static void OnClick()
    {
        try
        {
            GearShiftWindow.Toggle();
        }
        catch (Exception ex)
        {
            Log.Error("Inventory button click failed: " + ex);
        }
    }
}
