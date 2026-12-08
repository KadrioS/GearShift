using System.Collections.Generic;
using System.Linq;
using Xunit;

namespace GearShift.Core.Tests;

// UnequipPreviousSet: the piece the set being left put in a slot the target leaves empty.
public sealed class SwitchPlannerLeavingTests
{
    private static readonly ItemRef Helmet = new ItemRef("HelmetBronze", 1, 0, 0L);
    private static readonly ItemRef Chest = new ItemRef("ArmorBronzeChest", 1, 0, 0L);
    private static readonly ItemRef Belt = new ItemRef("BeltStrength", 1, 0, 0L);
    private static readonly ItemRef Wishbone = new ItemRef("Wishbone", 1, 0, 0L);
    private static readonly ItemRef Ring = new ItemRef("RingGold", 1, 0, 0L);
    private const string Ring1 = "com.x.ring1";

    private static ItemSnapshot Item(int handle, ItemRef item, string fits, string? equippedIn = null,
        float equipDuration = 1f)
    {
        return new ItemSnapshot(handle, item, 100f, handle, equipDuration, true, equippedIn, new[] { fits });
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

    private static SwitchPlan Plan(LoadoutSet target, LoadoutSet? leaving, params ItemSnapshot[] inventory)
    {
        return SwitchPlanner.Plan(target, leaving, VanillaSlotIds.All, inventory);
    }

    private static PlannedSlot SlotOf(SwitchPlan plan, string slotId)
    {
        return plan.Slots.Single(s => s.SlotId == slotId);
    }

    [Fact]
    public void Leaving_WornPieceInSlotTargetLeavesEmpty_IsUnequipped()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility);
        ItemSnapshot helmet = Item(2, Helmet, VanillaSlotIds.Helmet);

        SwitchPlan plan = Plan(target, leaving, belt, helmet);

        Assert.Equal(PlanKind.Switch, plan.Kind);
        Assert.Equal(SlotOutcome.Unequip, SlotOf(plan, VanillaSlotIds.Utility).Outcome);
        Assert.Same(belt, SlotOf(plan, VanillaSlotIds.Utility).Item);
        Assert.Null(SlotOf(plan, VanillaSlotIds.Utility).Wanted);
        Assert.Equal(SlotOutcome.Equip, SlotOf(plan, VanillaSlotIds.Helmet).Outcome);
    }

    [Fact]
    public void Leaving_Null_LeavesTheSlotUntouched()
    {
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility);
        ItemSnapshot helmet = Item(2, Helmet, VanillaSlotIds.Helmet);

        SwitchPlan withNull = Plan(target, null, belt, helmet);
        SwitchPlan threeArgs = SwitchPlanner.Plan(target, VanillaSlotIds.All, new[] { belt, helmet });

        Assert.Equal(SlotOutcome.Untouched, SlotOf(withNull, VanillaSlotIds.Utility).Outcome);
        Assert.Equal(SlotOutcome.Untouched, SlotOf(threeArgs, VanillaSlotIds.Utility).Outcome);
    }

    [Fact]
    public void Leaving_PiecePutOnByHand_IsLeftAlone()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility);
        ItemSnapshot wishbone = Item(2, Wishbone, VanillaSlotIds.Utility, VanillaSlotIds.Utility);
        ItemSnapshot helmet = Item(3, Helmet, VanillaSlotIds.Helmet);

        SwitchPlan plan = Plan(target, leaving, belt, wishbone, helmet);

        Assert.Equal(SlotOutcome.Untouched, SlotOf(plan, VanillaSlotIds.Utility).Outcome);
        Assert.Null(SlotOf(plan, VanillaSlotIds.Utility).Item);
    }

    [Fact]
    public void Leaving_PieceNotWorn_IsLeftAlone()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility);
        ItemSnapshot helmet = Item(2, Helmet, VanillaSlotIds.Helmet);

        SwitchPlan plan = Plan(target, leaving, belt, helmet);

        Assert.Equal(SlotOutcome.Untouched, SlotOf(plan, VanillaSlotIds.Utility).Outcome);
    }

    [Fact]
    public void Leaving_TargetFillsTheSlot_EquipsItsOwnPiece()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Utility, Wishbone));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility);
        ItemSnapshot wishbone = Item(2, Wishbone, VanillaSlotIds.Utility);

        SwitchPlan plan = Plan(target, leaving, belt, wishbone);

        Assert.Equal(SlotOutcome.Equip, SlotOf(plan, VanillaSlotIds.Utility).Outcome);
        Assert.Same(wishbone, SlotOf(plan, VanillaSlotIds.Utility).Item);
    }

    [Fact]
    public void Leaving_TargetAllWornWithLeftover_IsSwitchNotAlreadyEquipped()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Helmet, Helmet), (VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot helmet = Item(1, Helmet, VanillaSlotIds.Helmet, VanillaSlotIds.Helmet);
        ItemSnapshot belt = Item(2, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility, equipDuration: 2f);

        SwitchPlan plan = Plan(target, leaving, helmet, belt);

        Assert.Equal(PlanKind.Switch, plan.Kind);
        Assert.Equal(SlotOutcome.AlreadyWorn, SlotOf(plan, VanillaSlotIds.Helmet).Outcome);
        Assert.Equal(SlotOutcome.Unequip, SlotOf(plan, VanillaSlotIds.Utility).Outcome);
        Assert.Same(belt, plan.Slowest);
    }

    [Fact]
    public void Leaving_TargetAllMissing_ChangesNothing()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility);

        SwitchPlan plan = Plan(target, leaving, belt);

        Assert.Equal(PlanKind.NothingToEquip, plan.Kind);
        Assert.Equal(SlotOutcome.Untouched, SlotOf(plan, VanillaSlotIds.Utility).Outcome);
        Assert.Null(SlotOf(plan, VanillaSlotIds.Utility).Item);
        Assert.Null(plan.Slowest);
    }

    [Fact]
    public void Leaving_TargetWornPlusMissingWithLeftover_IsSwitch()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet), (VanillaSlotIds.Chest, Chest));
        ItemSnapshot helmet = Item(1, Helmet, VanillaSlotIds.Helmet, VanillaSlotIds.Helmet);
        ItemSnapshot belt = Item(2, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility);

        SwitchPlan plan = Plan(target, leaving, helmet, belt);

        Assert.Equal(PlanKind.Switch, plan.Kind);
        Assert.Equal(SlotOutcome.Missing, SlotOf(plan, VanillaSlotIds.Chest).Outcome);
        Assert.Equal(SlotOutcome.Unequip, SlotOf(plan, VanillaSlotIds.Utility).Outcome);
    }

    [Fact]
    public void Leaving_EmptyTarget_ChangesNothing()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility);

        SwitchPlan plan = Plan(SetOf(), leaving, belt);

        Assert.Equal(PlanKind.EmptySet, plan.Kind);
        Assert.All(plan.Slots, s => Assert.Equal(SlotOutcome.Untouched, s.Outcome));
    }

    [Fact]
    public void Leaving_SlowestCountsAnUnequip()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility, equipDuration: 3f);
        ItemSnapshot helmet = Item(2, Helmet, VanillaSlotIds.Helmet, equipDuration: 1f);

        SwitchPlan plan = Plan(target, leaving, belt, helmet);

        Assert.Same(belt, plan.Slowest);
    }

    [Fact]
    public void Leaving_SlowestOnTieIsTheEarliestSlot()
    {
        LoadoutSet leaving = SetOf((VanillaSlotIds.Utility, Belt));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot belt = Item(1, Belt, VanillaSlotIds.Utility, VanillaSlotIds.Utility, equipDuration: 2f);
        ItemSnapshot helmet = Item(2, Helmet, VanillaSlotIds.Helmet, equipDuration: 2f);

        SwitchPlan plan = Plan(target, leaving, belt, helmet);

        Assert.Same(helmet, plan.Slowest);
    }

    [Fact]
    public void Leaving_NonVanillaSlot_IsNeverUnequipped()
    {
        LoadoutSet leaving = SetOf((Ring1, Ring));
        LoadoutSet target = SetOf((VanillaSlotIds.Helmet, Helmet));
        ItemSnapshot ring = Item(1, Ring, Ring1, Ring1);
        ItemSnapshot helmet = Item(2, Helmet, VanillaSlotIds.Helmet);
        var slots = new List<string>(VanillaSlotIds.All) { Ring1 };

        SwitchPlan plan = SwitchPlanner.Plan(target, leaving, slots, new[] { ring, helmet });

        Assert.Equal(SlotOutcome.Untouched, SlotOf(plan, Ring1).Outcome);
    }

    [Fact]
    public void Leaving_NullArguments_Throw()
    {
        LoadoutSet set = SetOf();

        Assert.Throws<System.ArgumentNullException>(() => SwitchPlanner.Plan(null!, set, VanillaSlotIds.All, new List<ItemSnapshot>()));
        Assert.Throws<System.ArgumentNullException>(() => SwitchPlanner.Plan(set, set, null!, new List<ItemSnapshot>()));
        Assert.Throws<System.ArgumentNullException>(() => SwitchPlanner.Plan(set, set, VanillaSlotIds.All, null!));
    }
}
