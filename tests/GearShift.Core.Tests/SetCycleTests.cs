using Xunit;

namespace GearShift.Core.Tests;

public sealed class SetCycleTests
{
    private static readonly ItemRef Helmet = new ItemRef("HelmetBronze", 1, 0, 0L);

    private static SetStore StoreWith(params bool[] nonEmpty)
    {
        var store = new SetStore();
        store.EnsureCount(nonEmpty.Length);
        for (int i = 0; i < nonEmpty.Length; i++)
        {
            if (nonEmpty[i])
            {
                store.SetEntry(i, VanillaSlotIds.Helmet, Helmet);
            }
        }
        return store;
    }

    private static int Next(SetStore store, int visibleCount, int activeIndex)
    {
        return SetCycle.Next(store.Sets, visibleCount, activeIndex, VanillaSlotIds.All);
    }

    [Fact]
    public void Next_FromNone_ReturnsFirstNonEmpty()
    {
        Assert.Equal(1, Next(StoreWith(false, true, true), 3, -1));
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 2)]
    [InlineData(2, 0)]
    public void Next_AdvancesAndWraps(int active, int expected)
    {
        Assert.Equal(expected, Next(StoreWith(true, true, true), 3, active));
    }

    [Fact]
    public void Next_SkipsEmpty()
    {
        Assert.Equal(2, Next(StoreWith(true, false, true), 3, 0));
    }

    [Fact]
    public void Next_OnlyActiveNonEmpty_ReturnsActive()
    {
        Assert.Equal(1, Next(StoreWith(false, true, false), 3, 1));
    }

    [Fact]
    public void Next_AllEmpty_ReturnsMinusOne()
    {
        Assert.Equal(-1, Next(StoreWith(false, false, false), 3, 0));
    }

    [Fact]
    public void Next_HiddenSetsAreNotCandidates()
    {
        Assert.Equal(0, Next(StoreWith(true, false, false, true), 3, 0));
    }

    [Fact]
    public void Next_ActiveHidden_StartsFromFirst()
    {
        Assert.Equal(0, Next(StoreWith(true, true, false, true), 2, 3));
    }

    [Fact]
    public void Next_SetWithOnlyUnregisteredSlots_IsSkipped()
    {
        var store = StoreWith(false, true);
        store.SetEntry(0, "com.gone.ring", Helmet);

        Assert.Equal(1, Next(store, 2, -1));
    }

    [Fact]
    public void Next_VisibleCountLargerThanSets_IsClamped()
    {
        Assert.Equal(0, Next(StoreWith(true), 5, 0));
    }

    [Fact]
    public void Next_NoSets_ReturnsMinusOne()
    {
        Assert.Equal(-1, Next(new SetStore(), 3, -1));
    }
}
