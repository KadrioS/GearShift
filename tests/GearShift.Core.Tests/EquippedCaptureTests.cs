using System;
using Xunit;

namespace GearShift.Core.Tests;

public sealed class EquippedCaptureTests
{
    private static readonly ItemRef Helmet = new ItemRef("HelmetBronze", 1, 0, 0L);
    private static readonly ItemRef Chest = new ItemRef("ArmorBronzeChest", 1, 0, 0L);
    private static readonly ItemRef Legs = new ItemRef("ArmorBronzeLegs", 1, 0, 0L);
    private static readonly ItemRef Cape = new ItemRef("CapeWolf", 1, 0, 0L);
    private static readonly ItemRef Ring = new ItemRef("RingGold", 1, 0, 0L);
    private const string OtherSlot = "com.other.ring";

    private static ItemSnapshot Item(int handle, ItemRef item, string fits, string? equippedIn = null)
    {
        return new ItemSnapshot(handle, item, 100f, handle, 1f, true, equippedIn, new[] { fits });
    }

    private static SetStore StoreOf(int count)
    {
        var store = new SetStore();
        store.EnsureCount(count);
        return store;
    }

    [Fact]
    public void Capture_WritesEachEquippedActiveSlot()
    {
        SetStore store = StoreOf(2);
        ItemSnapshot[] inventory =
        {
            Item(1, Helmet, VanillaSlotIds.Helmet, equippedIn: VanillaSlotIds.Helmet),
            Item(2, Chest, VanillaSlotIds.Chest),
            Item(3, Cape, VanillaSlotIds.Cape, equippedIn: VanillaSlotIds.Cape)
        };

        int written = EquippedCapture.Capture(store, 0, VanillaSlotIds.All, inventory);

        Assert.Equal(2, written);
        Assert.Equal(2, store.Sets[0].Entries.Count);
        Assert.Equal(Helmet, store.Sets[0].Get(VanillaSlotIds.Helmet));
        Assert.Equal(Cape, store.Sets[0].Get(VanillaSlotIds.Cape));
        Assert.Empty(store.Sets[1].Entries);
    }

    [Fact]
    public void Capture_ClearsActiveSlotsThatAreNotEquipped()
    {
        SetStore store = StoreOf(1);
        store.SetEntry(0, VanillaSlotIds.Legs, Legs);
        ItemSnapshot[] inventory =
        {
            Item(1, Helmet, VanillaSlotIds.Helmet, equippedIn: VanillaSlotIds.Helmet),
            Item(2, Legs, VanillaSlotIds.Legs)
        };

        int written = EquippedCapture.Capture(store, 0, VanillaSlotIds.All, inventory);

        Assert.Equal(1, written);
        Assert.Null(store.Sets[0].Get(VanillaSlotIds.Legs));
        Assert.Equal(Helmet, store.Sets[0].Get(VanillaSlotIds.Helmet));
    }

    [Fact]
    public void Capture_PreservesUnknownSlotIds()
    {
        SetStore store = StoreOf(1);
        store.SetEntry(0, OtherSlot, Ring);
        ItemSnapshot[] inventory = { Item(1, Helmet, VanillaSlotIds.Helmet, equippedIn: VanillaSlotIds.Helmet) };

        EquippedCapture.Capture(store, 0, VanillaSlotIds.All, inventory);

        Assert.Equal(Ring, store.Sets[0].Get(OtherSlot));
        Assert.Equal(Helmet, store.Sets[0].Get(VanillaSlotIds.Helmet));
    }

    [Fact]
    public void Capture_IgnoresItemEquippedOutsideActiveSlots()
    {
        SetStore store = StoreOf(1);
        ItemSnapshot[] inventory = { Item(1, Ring, OtherSlot, equippedIn: OtherSlot) };

        int written = EquippedCapture.Capture(store, 0, VanillaSlotIds.All, inventory);

        Assert.Equal(0, written);
        Assert.Empty(store.Sets[0].Entries);
    }

    [Fact]
    public void Capture_NothingEquipped_ReturnsZero()
    {
        SetStore store = StoreOf(1);
        store.SetEntry(0, VanillaSlotIds.Helmet, Helmet);
        ItemSnapshot[] inventory = { Item(1, Helmet, VanillaSlotIds.Helmet) };

        int written = EquippedCapture.Capture(store, 0, VanillaSlotIds.All, inventory);

        Assert.Equal(0, written);
        Assert.Empty(store.Sets[0].Entries);
    }

    [Fact]
    public void Capture_ReadOnlyStore_ReturnsMinusOneUnchanged()
    {
        SetStore store = SetStore.CreateReadOnly();
        ItemSnapshot[] inventory = { Item(1, Helmet, VanillaSlotIds.Helmet, equippedIn: VanillaSlotIds.Helmet) };

        int written = EquippedCapture.Capture(store, 0, VanillaSlotIds.All, inventory);

        Assert.Equal(-1, written);
        Assert.Empty(store.Sets);
    }

    [Fact]
    public void Capture_IndexOutOfRange_ReturnsMinusOne()
    {
        SetStore store = StoreOf(2);
        store.SetEntry(1, VanillaSlotIds.Legs, Legs);
        ItemSnapshot[] inventory = { Item(1, Helmet, VanillaSlotIds.Helmet, equippedIn: VanillaSlotIds.Helmet) };

        Assert.Equal(-1, EquippedCapture.Capture(store, 2, VanillaSlotIds.All, inventory));
        Assert.Equal(-1, EquippedCapture.Capture(store, -1, VanillaSlotIds.All, inventory));
        Assert.Empty(store.Sets[0].Entries);
        Assert.Equal(Legs, store.Sets[1].Get(VanillaSlotIds.Legs));
        Assert.Single(store.Sets[1].Entries);
    }

    [Fact]
    public void Capture_NullArguments_Throw()
    {
        SetStore store = StoreOf(1);
        ItemSnapshot[] inventory = new ItemSnapshot[0];

        Assert.Throws<ArgumentNullException>(() => EquippedCapture.Capture(null!, 0, VanillaSlotIds.All, inventory));
        Assert.Throws<ArgumentNullException>(() => EquippedCapture.Capture(store, 0, null!, inventory));
        Assert.Throws<ArgumentNullException>(() => EquippedCapture.Capture(store, 0, VanillaSlotIds.All, null!));
    }
}
