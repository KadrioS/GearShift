using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace GearShift.Core.Tests;

public sealed class SwitchPlannerTests
{
    private static readonly ItemRef Helmet = new ItemRef("HelmetBronze", 1, 0, 0L);
    private static readonly ItemRef Chest = new ItemRef("ArmorBronzeChest", 1, 0, 0L);
    private static readonly ItemRef Legs = new ItemRef("ArmorBronzeLegs", 1, 0, 0L);
    private static readonly ItemRef Cape = new ItemRef("CapeWolf", 1, 0, 0L);
    private static readonly ItemRef Ring = new ItemRef("RingGold", 1, 0, 0L);
    private const string Ring1 = "com.x.ring1";
    private const string Ring2 = "com.x.ring2";

    private static ItemSnapshot Item(int handle, ItemRef item, string fits, string? equippedIn = null,
        bool usable = true, float equipDuration = 1f)
    {
        return new ItemSnapshot(handle, item, 100f, handle, equipDuration, usable, equippedIn, new[] { fits });
    }

    private static LoadoutSet SetOf(params (string Slot, ItemRef Item)[] entries)
    {
        var store = new SetStore();
        store.EnsureCount(1);
        foreach (var (slot, item) in entries)
        {
            store.SetEntry(0, slot, item);
        }
        return store.Sets[0];
    }

    private static SwitchPlan Plan(LoadoutSet set, params ItemSnapshot[] inventory)
    {
        return SwitchPlanner.Plan(set, VanillaSlotIds.All, inventory);
    }

    private static PlannedSlot SlotOf(SwitchPlan plan, string slotId)
    {
        return plan.Slots.Single(s => s.SlotId == slotId);
    }

    [Fact]
    public void Plan_EmptySet()
    {
        SwitchPlan plan = Plan(SetOf());

        Assert.Equal(PlanKind.EmptySet, plan.Kind);
        Assert.All(plan.Slots, s => Assert.Equal(SlotOutcome.Untouched, s.Outcome));
        Assert.Null(plan.Slowest);
    }

    [Fact]
    public void Plan_SlotsFollowActiveOrder()
    {
        SwitchPlan plan = Plan(SetOf());

        Assert.Equal(VanillaSlotIds.All, plan.Slots.Select(s => s.SlotId));
    }

    [Fact]
    public void Plan_AllWorn_AlreadyEquipped()
    {
        SwitchPlan plan = Plan(
            SetOf((VanillaSlotIds.Helmet, Helmet), (VanillaSlotIds.Cape, Cape)),
            Item(1, Helmet, VanillaSlotIds.Helmet, equippedIn: VanillaSlotIds.Helmet),
            Item(2, Cape, VanillaSlotIds.Cape, equippedIn: VanillaSlotIds.Cape));

        Assert.Equal(PlanKind.AlreadyEquipped, plan.Kind);
        Assert.Equal(SlotOutcome.AlreadyWorn, SlotOf(plan, VanillaSlotIds.Helmet).Outcome);
        Assert.Equal(2, SlotOf(plan, VanillaSlotIds.Cape).Item!.Handle);
        Assert.Null(plan.Slowest);
    }

    [Fact]
    public void Plan_AllMissing_NothingToEquip()
    {
        SwitchPlan plan = Plan(SetOf((VanillaSlotIds.Helmet, Helmet), (VanillaSlotIds.Cape, Cape)));

        Assert.Equal(PlanKind.NothingToEquip, plan.Kind);
        Assert.Equal(SlotOutcome.Missing, SlotOf(plan, VanillaSlotIds.Helmet).Outcome);
        Assert.Equal(Cape, SlotOf(plan, VanillaSlotIds.Cape).Wanted);
        Assert.Null(SlotOf(plan, VanillaSlotIds.Cape).Item);
    }

    [Fact]
    public void Plan_PartiallyMissing_Switch()
    {
        SwitchPlan plan = Plan(
            SetOf((VanillaSlotIds.Helmet, Helmet), (VanillaSlotIds.Cape, Cape)),
            Item(1, Helmet, VanillaSlotIds.Helmet));

        Assert.Equal(PlanKind.Switch, plan.Kind);
        Assert.Equal(SlotOutcome.Equip, SlotOf(plan, VanillaSlotIds.Helmet).Outcome);
        Assert.Equal(SlotOutcome.Missing, SlotOf(plan, VanillaSlotIds.Cape).Outcome);
        Assert.Equal(1, plan.Slowest!.Handle);
    }

    [Fact]
    public void Plan_BrokenOnly_Refused()
    {
        SwitchPlan plan = Plan(
            SetOf((VanillaSlotIds.Helmet, Helmet)),
            Item(1, Helmet, VanillaSlotIds.Helmet, usable: false));

        PlannedSlot slot = SlotOf(plan, VanillaSlotIds.Helmet);
        Assert.Equal(SlotOutcome.Refused, slot.Outcome);
        Assert.Equal(1, slot.Item!.Handle);
        Assert.Equal(PlanKind.NothingToEquip, plan.Kind);
    }

    [Fact]
    public void Plan_ItemNoLongerFits_DoesNotFit()
    {
        SwitchPlan plan = Plan(
            SetOf((VanillaSlotIds.Helmet, Helmet)),
            Item(1, Helmet, VanillaSlotIds.Chest));

        Assert.Equal(SlotOutcome.DoesNotFit, SlotOf(plan, VanillaSlotIds.Helmet).Outcome);
        Assert.Equal(PlanKind.NothingToEquip, plan.Kind);
    }

    [Fact]
    public void Plan_SlotsNotInSet_AreUntouched()
    {
        SwitchPlan plan = Plan(SetOf((VanillaSlotIds.Helmet, Helmet)), Item(1, Helmet, VanillaSlotIds.Helmet));

        Assert.Equal(5, plan.Slots.Count(s => s.Outcome == SlotOutcome.Untouched));
        Assert.Null(SlotOf(plan, VanillaSlotIds.Chest).Wanted);
    }

    [Fact]
    public void Plan_EntryForInactiveSlot_IsIgnored()
    {
        SwitchPlan plan = Plan(SetOf(("com.gone.ring", Ring)), Item(1, Ring, "com.gone.ring"));

        Assert.Equal(PlanKind.EmptySet, plan.Kind);
        Assert.Equal(VanillaSlotIds.All.Count, plan.Slots.Count);
    }

    [Fact]
    public void Plan_WornPlusMissing_NothingToEquip()
    {
        SwitchPlan plan = Plan(
            SetOf((VanillaSlotIds.Helmet, Helmet), (VanillaSlotIds.Cape, Cape)),
            Item(1, Helmet, VanillaSlotIds.Helmet, equippedIn: VanillaSlotIds.Helmet));

        Assert.Equal(PlanKind.NothingToEquip, plan.Kind);
    }

    [Fact]
    public void Plan_SlowestIsLongestDurationEarliestSlotOnTie()
    {
        SwitchPlan plan = Plan(
            SetOf((VanillaSlotIds.Helmet, Helmet), (VanillaSlotIds.Chest, Chest), (VanillaSlotIds.Legs, Legs)),
            Item(1, Helmet, VanillaSlotIds.Helmet, equipDuration: 1f),
            Item(2, Chest, VanillaSlotIds.Chest, equipDuration: 2.5f),
            Item(3, Legs, VanillaSlotIds.Legs, equipDuration: 2.5f));

        Assert.Equal(2, plan.Slowest!.Handle);
    }

    [Fact]
    public void Plan_SameItemIsNotUsedTwice()
    {
        var set = SetOf((Ring1, Ring), (Ring2, Ring));
        var ring = new ItemSnapshot(1, Ring, 100f, 0, 1f, true, null, new[] { Ring1, Ring2 });

        SwitchPlan plan = SwitchPlanner.Plan(set, new[] { Ring1, Ring2 }, new[] { ring });

        Assert.Equal(SlotOutcome.Equip, plan.Slots[0].Outcome);
        Assert.Equal(SlotOutcome.Missing, plan.Slots[1].Outcome);
    }

    [Fact]
    public void Plan_WornItemIsReservedBeforeOthersPick()
    {
        var set = SetOf((Ring1, Ring), (Ring2, Ring));
        var worn = new ItemSnapshot(1, Ring, 100f, 0, 1f, true, Ring2, new[] { Ring1, Ring2 });
        var free = new ItemSnapshot(2, Ring, 10f, 1, 1f, true, null, new[] { Ring1, Ring2 });

        SwitchPlan plan = SwitchPlanner.Plan(set, new[] { Ring1, Ring2 }, new[] { worn, free });

        Assert.Equal(SlotOutcome.Equip, plan.Slots[0].Outcome);
        Assert.Equal(2, plan.Slots[0].Item!.Handle);
        Assert.Equal(SlotOutcome.AlreadyWorn, plan.Slots[1].Outcome);
        Assert.Equal(1, plan.Slots[1].Item!.Handle);
    }

    [Fact]
    public void Plan_NullArguments_Throw()
    {
        var set = SetOf();

        Assert.Throws<System.ArgumentNullException>(() => SwitchPlanner.Plan(null!, VanillaSlotIds.All, new List<ItemSnapshot>()));
        Assert.Throws<System.ArgumentNullException>(() => SwitchPlanner.Plan(set, null!, new List<ItemSnapshot>()));
        Assert.Throws<System.ArgumentNullException>(() => SwitchPlanner.Plan(set, VanillaSlotIds.All, null!));
    }
}
