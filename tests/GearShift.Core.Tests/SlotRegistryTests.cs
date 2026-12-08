using System;
using System.Linq;
using Xunit;

namespace GearShift.Core.Tests;

public sealed class SlotRegistryTests
{
    private static SlotDescriptor Slot(string id, int order = 0)
    {
        return new SlotDescriptor(id, "$gs_slot_" + id.Replace('.', '_'), order);
    }

    [Fact]
    public void Register_ValidExternal_Accepted()
    {
        var registry = new SlotRegistry();

        Assert.Equal(RegistrationResult.Accepted, registry.Register(Slot("com.x.ring")));
        Assert.True(registry.Contains("com.x.ring"));
    }

    [Fact]
    public void Register_Duplicate_RejectedAndFirstStands()
    {
        var registry = new SlotRegistry();
        registry.Register(Slot("com.x.ring", 5));

        Assert.Equal(RegistrationResult.Duplicate, registry.Register(Slot("com.x.ring", 1)));
        Assert.Equal(5, Assert.Single(registry.Slots).Order);
    }

    [Fact]
    public void Register_InvalidId_Rejected()
    {
        var registry = new SlotRegistry();

        Assert.Equal(RegistrationResult.InvalidId, registry.Register(Slot("ring")));
        Assert.False(registry.Contains("ring"));
    }

    [Fact]
    public void Register_EmptyToken_Rejected()
    {
        var registry = new SlotRegistry();

        Assert.Equal(RegistrationResult.InvalidToken, registry.Register(new SlotDescriptor("com.x.ring", "", 0)));
        Assert.Empty(registry.Slots);
    }

    [Fact]
    public void Register_ReservedPrefixFromExternal_Rejected()
    {
        var registry = new SlotRegistry();

        Assert.Equal(RegistrationResult.ReservedPrefix, registry.Register(Slot("vanilla.helmet")));
    }

    [Theory]
    [InlineData("vanilla.gloves")]
    [InlineData("com.x.ring")]
    public void Register_VanillaFlagWithNonVanillaId_Rejected(string id)
    {
        var registry = new SlotRegistry();

        Assert.Equal(RegistrationResult.InvalidId, registry.Register(Slot(id), isVanilla: true));
    }

    [Fact]
    public void Register_AfterLock_Rejected()
    {
        var registry = new SlotRegistry();
        registry.Lock();

        Assert.True(registry.IsLocked);
        Assert.Equal(RegistrationResult.Locked, registry.Register(Slot("com.x.ring")));
    }

    [Fact]
    public void Register_NullSlot_Throws()
    {
        var registry = new SlotRegistry();

        Assert.Throws<ArgumentNullException>(() => registry.Register(null!));
    }

    [Fact]
    public void Slots_VanillaFirstThenOrderThenSequence()
    {
        var registry = new SlotRegistry();
        registry.Register(Slot("com.b.two", 10));
        registry.Register(Slot("com.a.one", 10));
        registry.Register(Slot("com.c.zero", -5));
        foreach (string id in VanillaSlotIds.All.Reverse())
        {
            Assert.Equal(RegistrationResult.Accepted, registry.Register(Slot(id, 99), isVanilla: true));
        }

        var expected = VanillaSlotIds.All.Concat(new[] { "com.c.zero", "com.b.two", "com.a.one" }).ToArray();
        Assert.Equal(expected, registry.SlotIds);
        Assert.Equal(expected, registry.Slots.Select(s => s.Id));
    }
}
