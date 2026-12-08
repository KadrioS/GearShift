using System;
using System.Globalization;
using GearShift.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace GearShift;

internal sealed class GhostSlot
{
    public int SetIndex { get; }
    public string SlotId { get; }
    public GameObject Root { get; }

    private readonly InventoryElement? _element;
    private bool _blinking;

    private GhostSlot(int setIndex, string slotId, GameObject root, InventoryElement? element)
    {
        SetIndex = setIndex;
        SlotId = slotId ?? string.Empty;
        Root = root;
        _element = element;
    }

    public static GhostSlot Create(
        GameObject prefab,
        Transform parent,
        Vector2 center,
        int setIndex,
        string slotId,
        Action<GhostSlot> onLeft,
        Action<GhostSlot> onRight)
    {
        GameObject go = UnityEngine.Object.Instantiate(prefab, parent);
        go.name = "GearShiftGhost";

        // The slot prefab's hotbar number; vanilla's grid disables it off its first row.
        Transform binding = go.transform.Find("binding");
        if (binding != null)
        {
            TMP_Text label = binding.GetComponent<TMP_Text>();
            if (label != null)
            {
                label.enabled = false;
            }
        }

        RectTransform rect = (RectTransform)go.transform;
        rect.anchorMin = rect.anchorMax = new Vector2(0f, 1f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = center;

        InventoryElement? element = go.GetComponent<InventoryElement>();
        if (element != null)
        {
            if (element.m_amount != null)
            {
                element.m_amount.gameObject.SetActive(false);
            }

            if (element.m_quality != null)
            {
                element.m_quality.enabled = false;
            }

            if (element.m_durability != null)
            {
                element.m_durability.gameObject.SetActive(false);
            }

            if (element.m_queued != null)
            {
                element.m_queued.enabled = false;
            }

            if (element.m_food != null)
            {
                element.m_food.enabled = false;
            }

            if (element.m_noteleport != null)
            {
                element.m_noteleport.enabled = false;
            }

            if (element.m_selected != null)
            {
                element.m_selected.SetActive(false);
            }

            if (element.m_equiped != null)
            {
                element.m_equiped.enabled = false;
            }

            if (element.m_icon != null)
            {
                element.m_icon.enabled = false;
            }

            if (element.m_dropFocus != null)
            {
                element.m_dropFocus.color = Color.clear;
            }
        }

        GhostSlot slot = new GhostSlot(setIndex, slotId, go, element);

        UIInputHandler? input = go.GetComponentInChildren<UIInputHandler>();
        if (input != null)
        {
            input.m_onLeftDown += h => slot.InvokeHandler(onLeft);
            input.m_onRightDown += h => slot.InvokeHandler(onRight);
        }

        return slot;
    }

    private void InvokeHandler(Action<GhostSlot> action)
    {
        try
        {
            action(this);
        }
        catch (Exception ex)
        {
            Log.Error("Ghost slot action failed: " + ex);
        }
    }

    public void Show(PlannedSlot planned, InventorySnapshot? snapshot, bool queued)
    {
        string slotName = Notifier.Localize(GearShiftRuntime.SlotToken(SlotId));
        _blinking = false;

        if (planned.Wanted == null)
        {
            if (_element != null)
            {
                if (_element.m_icon != null)
                {
                    _element.m_icon.enabled = false;
                }

                if (_element.m_equiped != null)
                {
                    _element.m_equiped.enabled = false;
                }

                if (_element.m_queued != null)
                {
                    _element.m_queued.enabled = false;
                }

                if (_element.m_dropFocus != null)
                {
                    _element.m_dropFocus.color = Color.clear;
                }

                if (_element.m_quality != null)
                {
                    _element.m_quality.enabled = false;
                }

                if (_element.m_durability != null)
                {
                    _element.m_durability.gameObject.SetActive(false);
                }

                if (_element.m_tooltip != null)
                {
                    _element.m_tooltip.Set(slotName, string.Empty);
                }
            }

            return;
        }

        ItemDrop.ItemData? inInventory = planned.Item == null || snapshot == null ? null : snapshot.Resolve(planned.Item.Handle);
        ItemDrop.ItemData? data = inInventory ?? PrefabData(planned.Wanted);
        Sprite? sprite = ItemIcons.For(planned.Wanted, inInventory);

        if (_element != null)
        {
            if (_element.m_icon != null)
            {
                _element.m_icon.sprite = sprite;
                _element.m_icon.enabled = sprite != null;
                bool available = planned.Outcome == SlotOutcome.AlreadyWorn || planned.Outcome == SlotOutcome.Equip;
                _element.m_icon.color = new Color(1f, 1f, 1f, available ? 1f : 0.6f);
            }

            if (_element.m_equiped != null)
            {
                _element.m_equiped.enabled = planned.Outcome == SlotOutcome.AlreadyWorn;
            }

            if (_element.m_queued != null)
            {
                _element.m_queued.enabled = queued;
            }

            if (_element.m_dropFocus != null)
            {
                // A broken piece is told by its red durability bar; the outline means missing or not usable.
                bool broken = planned.Outcome == SlotOutcome.Refused && inInventory != null &&
                              inInventory.m_shared.m_useDurability && inInventory.m_durability <= 0f;
                bool isProblem = !broken &&
                                 (planned.Outcome == SlotOutcome.Missing || planned.Outcome == SlotOutcome.DoesNotFit || planned.Outcome == SlotOutcome.Refused);
                _element.m_dropFocus.color = isProblem ? Color.red : Color.clear;
            }

            if (_element.m_quality != null)
            {
                bool showQuality = data != null && data.m_shared.m_maxQuality > 1;
                _element.m_quality.enabled = showQuality;
                if (showQuality && data != null)
                {
                    _element.m_quality.text = data.m_quality.ToString(CultureInfo.InvariantCulture);
                }
            }

            if (_element.m_durability != null)
            {
                bool showBar = inInventory != null && inInventory.m_shared.m_useDurability && inInventory.m_durability < inInventory.GetMaxDurability();
                _element.m_durability.gameObject.SetActive(showBar);
                if (showBar && inInventory != null)
                {
                    // The window redraws only on a change, so Blink recolours a broken bar each frame.
                    if (inInventory.m_durability <= 0f)
                    {
                        _element.m_durability.SetValue(1f);
                        _blinking = true;
                        Blink();
                    }
                    else
                    {
                        _element.m_durability.SetValue(inInventory.GetDurabilityPercentage());
                        _element.m_durability.ResetColor();
                    }
                }
            }

            if (_element.m_tooltip != null)
            {
                if (data != null)
                {
                    _element.m_tooltip.Set(data.m_shared.m_name, data.GetTooltip());
                }
                else
                {
                    _element.m_tooltip.Set(Notifier.ItemName(planned.Wanted), slotName);
                }
            }
        }
    }

    // Vanilla's blink for a broken bar (InventoryGrid.UpdateGui).
    public void Blink()
    {
        if (_blinking && _element != null && _element.m_durability != null)
        {
            _element.m_durability.SetColor(Mathf.Sin(Time.time * 10f) > 0f ? Color.red : Color.clear);
        }
    }

    // A missing piece's tooltip is the prefab's at the stored quality; the prefab itself is never changed.
    private static ItemDrop.ItemData? PrefabData(ItemRef item)
    {
        if (ObjectDB.instance == null)
        {
            return null;
        }

        GameObject prefab = ObjectDB.instance.GetItemPrefab(item.PrefabName);
        if (prefab == null)
        {
            return null;
        }

        ItemDrop drop = prefab.GetComponent<ItemDrop>();
        if (drop == null)
        {
            return null;
        }

        ItemDrop.ItemData copy = drop.m_itemData.Clone();
        copy.m_quality = Math.Max(1, item.Quality);
        copy.m_variant = item.Variant;
        copy.m_durability = copy.GetMaxDurability();
        return copy;
    }
}
