using System.Collections.Generic;
using Xunit;

namespace GearShift.Core.Tests;

public sealed class ItemMatcherTests
{
    private static readonly ItemRef Helmet = new ItemRef("HelmetBronze", 1, 0, 0L);
    private static readonly ItemRef Ring = new ItemRef("RingGold", 1, 0, 0L);
    private const string Ring1 = "com.x.ring1";
    private const string Ring2 = "com.x.ring2";

    private static ItemSnapshot Item(int handle, ItemRef item, string[] fits, string? equippedIn = null,
        float durability = 100f, bool usable = true, int position = 0)
    {
        return new ItemSnapshot(handle, item, durability, position, 1f, usable, equippedIn, fits);
    }

    private static readonly string[] HelmetSlot = { VanillaSlotIds.Helmet };
    private static readonly string[] RingSlots = { Ring1, Ring2 };

    [Fact]
    public void Pick_PrefersEquippedInThisSlot()
    {
        var inventory = new[]
        {
            Item(1, Helmet, HelmetSlot, durability: 100f),
            Item(2, Helmet, HelmetSlot, equippedIn: VanillaSlotIds.Helmet, durability: 10f),
        };

        Assert.Equal(2, ItemMatcher.Pick(inventory, VanillaSlotIds.Helmet, Helmet, new HashSet<int>())!.Handle);
    }

    [Fact]
    public void Pick_PrefersFreeOverEquippedElsewhere()
    {
        var inventory = new[]
        {
            Item(1, Ring, RingSlots, equippedIn: Ring2, durability: 100f),
            Item(2, Ring, RingSlots, durability: 50f),
        };

        Assert.Equal(2, ItemMatcher.Pick(inventory, Ring1, Ring, new HashSet<int>())!.Handle);
    }

    [Fact]
    public void Pick_PrefersUsable()
    {
        var inventory = new[]
        {
            Item(1, Helmet, HelmetSlot, durability: 100f, usable: false),
            Item(2, Helmet, HelmetSlot, durability: 10f),
        };

        Assert.Equal(2, ItemMatcher.Pick(inventory, VanillaSlotIds.Helmet, Helmet, new HashSet<int>())!.Handle);
    }

    [Fact]
    public void Pick_PrefersHigherDurability()
    {
        var inventory = new[]
        {
            Item(1, Helmet, HelmetSlot, durability: 40f),
            Item(2, Helmet, HelmetSlot, durability: 90f),
        };

        Assert.Equal(2, ItemMatcher.Pick(inventory, VanillaSlotIds.Helmet, Helmet, new HashSet<int>())!.Handle);
    }

    [Fact]
    public void Pick_TieGoesToLowerPositionThenHandle()
    {
        var byPosition = new[]
        {
            Item(1, Helmet, HelmetSlot, position: 9),
            Item(2, Helmet, HelmetSlot, position: 3),
        };
        var byHandle = new[]
        {
            Item(7, Helmet, HelmetSlot, position: 3),
            Item(4, Helmet, HelmetSlot, position: 3),
        };

        Assert.Equal(2, ItemMatcher.Pick(byPosition, VanillaSlotIds.Helmet, Helmet, new HashSet<int>())!.Handle);
        Assert.Equal(4, ItemMatcher.Pick(byHandle, VanillaSlotIds.Helmet, Helmet, new HashSet<int>())!.Handle);
    }

    [Fact]
    public void Pick_IgnoresOtherItemsNonFittingAndExcluded()
    {
        var inventory = new[]
        {
            Item(1, Ring, RingSlots),
            Item(2, Helmet, new[] { VanillaSlotIds.Chest }),
            Item(3, Helmet, HelmetSlot),
        };

        Assert.Null(ItemMatcher.Pick(inventory, VanillaSlotIds.Helmet, Helmet, new HashSet<int> { 3 }));
    }
}
