using Xunit;

namespace GearShift.Core.Tests;

public sealed class SetStoreTests
{
    private static readonly ItemRef Helmet = new ItemRef("HelmetBronze", 1, 0, 0L);
    private static readonly ItemRef OtherHelmet = new ItemRef("HelmetIron", 1, 0, 0L);
    private static readonly ItemRef Cape = new ItemRef("CapeWolf", 1, 0, 0L);

    [Fact]
    public void New_IsEmptyWritableWithoutActive()
    {
        var store = new SetStore();

        Assert.Empty(store.Sets);
        Assert.False(store.IsReadOnly);
        Assert.Equal(-1, store.ActiveIndex);
    }

    [Fact]
    public void EnsureCount_AddsUnnamedEmptySets()
    {
        var store = new SetStore();
        store.EnsureCount(3);

        Assert.Equal(3, store.Sets.Count);
        foreach (LoadoutSet set in store.Sets)
        {
            Assert.Equal("", set.Name);
            Assert.Empty(set.Entries);
        }
    }

    [Fact]
    public void EnsureCount_NeverRemoves()
    {
        var store = new SetStore();
        store.EnsureCount(3);
        store.EnsureCount(2);

        Assert.Equal(3, store.Sets.Count);
    }

    [Fact]
    public void EnsureCount_ClampsToMaxSets()
    {
        var store = new SetStore();
        store.EnsureCount(9);

        Assert.Equal(SetStore.MaxSets, store.Sets.Count);
    }

    [Fact]
    public void SetEntry_ThenGet()
    {
        var store = new SetStore();
        store.EnsureCount(1);

        Assert.True(store.SetEntry(0, VanillaSlotIds.Helmet, Helmet));
        Assert.Equal(Helmet, store.Sets[0].Get(VanillaSlotIds.Helmet));
        Assert.Null(store.Sets[0].Get(VanillaSlotIds.Cape));
    }

    [Fact]
    public void SetEntry_ReplacesExisting()
    {
        var store = new SetStore();
        store.EnsureCount(1);
        store.SetEntry(0, VanillaSlotIds.Helmet, Helmet);

        Assert.True(store.SetEntry(0, VanillaSlotIds.Helmet, OtherHelmet));
        Assert.Equal(OtherHelmet, store.Sets[0].Get(VanillaSlotIds.Helmet));
        Assert.Single(store.Sets[0].Entries);
    }

    [Theory]
    [InlineData(1, "vanilla.helmet")]
    [InlineData(-1, "vanilla.helmet")]
    [InlineData(0, "helmet")]
    public void SetEntry_InvalidIndexOrSlot_ReturnsFalse(int index, string slotId)
    {
        var store = new SetStore();
        store.EnsureCount(1);

        Assert.False(store.SetEntry(index, slotId, Helmet));
        Assert.Empty(store.Sets[0].Entries);
    }

    [Fact]
    public void ClearEntry_RemovesOnlyThatSlot()
    {
        var store = new SetStore();
        store.EnsureCount(1);
        store.SetEntry(0, VanillaSlotIds.Helmet, Helmet);
        store.SetEntry(0, VanillaSlotIds.Cape, Cape);

        Assert.True(store.ClearEntry(0, VanillaSlotIds.Helmet));
        Assert.Null(store.Sets[0].Get(VanillaSlotIds.Helmet));
        Assert.Equal(Cape, store.Sets[0].Get(VanillaSlotIds.Cape));
    }

    [Fact]
    public void ClearEntry_Absent_ReturnsFalse()
    {
        var store = new SetStore();
        store.EnsureCount(1);

        Assert.False(store.ClearEntry(0, VanillaSlotIds.Helmet));
    }

    [Fact]
    public void ClearSet_KeepsEntriesOutsideGivenSlots()
    {
        var store = new SetStore();
        store.EnsureCount(1);
        store.SetEntry(0, VanillaSlotIds.Helmet, Helmet);
        store.SetEntry(0, "com.gone.ring", Cape);

        Assert.True(store.ClearSet(0, VanillaSlotIds.All));
        Assert.Null(store.Sets[0].Get(VanillaSlotIds.Helmet));
        Assert.Equal(Cape, store.Sets[0].Get("com.gone.ring"));
    }

    [Fact]
    public void Rename_Normalizes()
    {
        var store = new SetStore();
        store.EnsureCount(1);

        Assert.True(store.Rename(0, "  Tank$ "));
        Assert.Equal("Tank", store.Sets[0].Name);
    }

    [Fact]
    public void SetActive_AcceptsValidIndexAndMinusOne()
    {
        var store = new SetStore();
        store.EnsureCount(2);

        Assert.True(store.SetActive(1));
        Assert.Equal(1, store.ActiveIndex);
        Assert.True(store.SetActive(-1));
        Assert.Equal(-1, store.ActiveIndex);
        Assert.False(store.SetActive(2));
        Assert.Equal(-1, store.ActiveIndex);
    }

    [Fact]
    public void HasEntryIn_IgnoresUnregisteredSlots()
    {
        var store = new SetStore();
        store.EnsureCount(2);
        store.SetEntry(0, "com.gone.ring", Cape);
        store.SetEntry(1, VanillaSlotIds.Helmet, Helmet);

        Assert.False(store.Sets[0].HasEntryIn(VanillaSlotIds.All));
        Assert.True(store.Sets[1].HasEntryIn(VanillaSlotIds.All));
    }

    [Fact]
    public void ReadOnly_RejectsEveryMutation()
    {
        var store = SetStore.CreateReadOnly();
        store.EnsureCount(3);

        Assert.True(store.IsReadOnly);
        Assert.Empty(store.Sets);
        Assert.False(store.SetActive(-1));
        Assert.False(store.SetEntry(0, VanillaSlotIds.Helmet, Helmet));
        Assert.False(store.Rename(0, "Tank"));
        Assert.False(store.ClearEntry(0, VanillaSlotIds.Helmet));
        Assert.False(store.ClearSet(0, VanillaSlotIds.All));
    }
}
