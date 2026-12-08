using System.Collections.Generic;
using GearShift.Core;

namespace GearShift;

internal static class VanillaSlots
{
    private static readonly string[] Helmet = new string[] { VanillaSlotIds.Helmet };
    private static readonly string[] Chest = new string[] { VanillaSlotIds.Chest };
    private static readonly string[] Legs = new string[] { VanillaSlotIds.Legs };
    private static readonly string[] Cape = new string[] { VanillaSlotIds.Cape };
    private static readonly string[] Utility = new string[] { VanillaSlotIds.Utility };
    private static readonly string[] Trinket = new string[] { VanillaSlotIds.Trinket };
    private static readonly string[] None = new string[0];

    public static void Register(SlotRegistry registry)
    {
        RegisterOne(registry, VanillaSlotIds.Helmet, Tokens.SlotHelmet, 0);
        RegisterOne(registry, VanillaSlotIds.Chest, Tokens.SlotChest, 1);
        RegisterOne(registry, VanillaSlotIds.Legs, Tokens.SlotLegs, 2);
        RegisterOne(registry, VanillaSlotIds.Cape, Tokens.SlotCape, 3);
        RegisterOne(registry, VanillaSlotIds.Utility, Tokens.SlotUtility, 4);
        RegisterOne(registry, VanillaSlotIds.Trinket, Tokens.SlotTrinket, 5);
    }

    private static void RegisterOne(SlotRegistry registry, string id, string displayNameToken, int order)
    {
        SlotDescriptor descriptor = new SlotDescriptor(id, displayNameToken, order);
        RegistrationResult result = registry.Register(descriptor, isVanilla: true);
        if (result != RegistrationResult.Accepted)
        {
            Log.Error("Vanilla slot " + id + " rejected: " + result);
        }
    }

    public static string? SlotIdFor(ItemDrop.ItemData.ItemType type)
    {
        switch (type)
        {
            case ItemDrop.ItemData.ItemType.Helmet:
                return VanillaSlotIds.Helmet;
            case ItemDrop.ItemData.ItemType.Chest:
                return VanillaSlotIds.Chest;
            case ItemDrop.ItemData.ItemType.Legs:
                return VanillaSlotIds.Legs;
            case ItemDrop.ItemData.ItemType.Shoulder:
                return VanillaSlotIds.Cape;
            case ItemDrop.ItemData.ItemType.Utility:
                return VanillaSlotIds.Utility;
            case ItemDrop.ItemData.ItemType.Trinket:
                return VanillaSlotIds.Trinket;
            default:
                return null;
        }
    }

    public static IReadOnlyCollection<string> FitsFor(ItemDrop.ItemData.ItemType type)
    {
        switch (type)
        {
            case ItemDrop.ItemData.ItemType.Helmet:
                return Helmet;
            case ItemDrop.ItemData.ItemType.Chest:
                return Chest;
            case ItemDrop.ItemData.ItemType.Legs:
                return Legs;
            case ItemDrop.ItemData.ItemType.Shoulder:
                return Cape;
            case ItemDrop.ItemData.ItemType.Utility:
                return Utility;
            case ItemDrop.ItemData.ItemType.Trinket:
                return Trinket;
            default:
                return None;
        }
    }
}
