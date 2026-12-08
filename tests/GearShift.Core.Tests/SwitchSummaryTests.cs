using System;
using Xunit;

namespace GearShift.Core.Tests;

public sealed class SwitchSummaryTests
{
    private static readonly ItemRef Helmet = new ItemRef("HelmetBronze", 1, 0, 0L);
    private static readonly ItemRef Chest = new ItemRef("ArmorBronzeChest", 1, 0, 0L);
    private static readonly ItemRef Cape = new ItemRef("CapeWolf", 1, 0, 0L);
    private static readonly ItemRef Trinket = new ItemRef("TrinketBronzeHealth", 1, 0, 0L);

    private static ItemSnapshot Item(int handle, ItemRef item, string fits, string? equippedIn = null,
        bool usable = true, float durability = 100f)
    {
        return new ItemSnapshot(handle, item, durability, handle, 1f, usable, equippedIn, new[] { fits });
    }

    private static SwitchPlan Plan(ItemSnapshot[] inventory, params (string Slot, ItemRef Item)[] entries)
    {
        var store = new SetStore();
        store.EnsureCount(1);
        foreach (var (slot, item) in entries)
        {
            store.SetEntry(0, slot, item);
        }

        return SwitchPlanner.Plan(store.Sets[0], VanillaSlotIds.All, inventory);
    }

    [Fact]
    public void From_AllWorn_HasNoProblems()
    {
        SwitchPlan plan = Plan(
            new[] { Item(1, Helmet, VanillaSlotIds.Helmet, equippedIn: VanillaSlotIds.Helmet) },
            (VanillaSlotIds.Helmet, Helmet));

        SwitchSummary summary = SwitchSummary.From(plan);

        Assert.Empty(summary.Missing);
        Assert.Empty(summary.Broken);
        Assert.Empty(summary.Refused);
        Assert.Empty(summary.DoesNotFitSlotIds);
        Assert.False(summary.HasProblems);
    }

    [Fact]
    public void From_MissingPiece_InMissing()
    {
        SwitchPlan plan = Plan(
            new[] { Item(1, Cape, VanillaSlotIds.Cape) },
            (VanillaSlotIds.Helmet, Helmet), (VanillaSlotIds.Cape, Cape));

        SwitchSummary summary = SwitchSummary.From(plan);

        Assert.Equal(new[] { Helmet }, summary.Missing);
        Assert.Empty(summary.Broken);
        Assert.Empty(summary.Refused);
        Assert.Empty(summary.DoesNotFitSlotIds);
        Assert.True(summary.HasProblems);
    }

    [Fact]
    public void From_DoesNotFit_InMissingAndSlotIds()
    {
        SwitchPlan plan = Plan(
            new[] { Item(1, Helmet, "com.other.hat") },
            (VanillaSlotIds.Helmet, Helmet));

        SwitchSummary summary = SwitchSummary.From(plan);

        Assert.Equal(new[] { Helmet }, summary.Missing);
        Assert.Equal(new[] { VanillaSlotIds.Helmet }, summary.DoesNotFitSlotIds);
        Assert.True(summary.HasProblems);
    }

    [Fact]
    public void From_BrokenPiece_InBroken()
    {
        SwitchPlan plan = Plan(
            new[] { Item(1, Helmet, VanillaSlotIds.Helmet, usable: false, durability: 0f) },
            (VanillaSlotIds.Helmet, Helmet));

        SwitchSummary summary = SwitchSummary.From(plan);

        Assert.Equal(new[] { Helmet }, summary.Broken);
        Assert.Empty(summary.Refused);
        Assert.Empty(summary.Missing);
        Assert.True(summary.HasProblems);
    }

    [Fact]
    public void From_RefusedWithDurability_InRefused()
    {
        SwitchPlan plan = Plan(
            new[] { Item(1, Trinket, VanillaSlotIds.Trinket, usable: false, durability: 50f) },
            (VanillaSlotIds.Trinket, Trinket));

        SwitchSummary summary = SwitchSummary.From(plan);

        Assert.Equal(new[] { Trinket }, summary.Refused);
        Assert.Empty(summary.Broken);
        Assert.Empty(summary.Missing);
        Assert.True(summary.HasProblems);
    }

    [Fact]
    public void From_EquipAndUntouched_NotListed()
    {
        SwitchPlan plan = Plan(
            new[] { Item(1, Helmet, VanillaSlotIds.Helmet) },
            (VanillaSlotIds.Helmet, Helmet));

        SwitchSummary summary = SwitchSummary.From(plan);

        Assert.Empty(summary.Missing);
        Assert.Empty(summary.Broken);
        Assert.Empty(summary.Refused);
        Assert.False(summary.HasProblems);
    }

    [Fact]
    public void From_KeepsSlotOrder()
    {
        SwitchPlan plan = Plan(
            new ItemSnapshot[0],
            (VanillaSlotIds.Trinket, Trinket), (VanillaSlotIds.Chest, Chest), (VanillaSlotIds.Helmet, Helmet));

        SwitchSummary summary = SwitchSummary.From(plan);

        Assert.Equal(new[] { Helmet, Chest, Trinket }, summary.Missing);
    }

    [Fact]
    public void From_NullPlan_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => SwitchSummary.From(null!));
    }
}
