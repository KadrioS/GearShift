using Xunit;

namespace GearShift.Core.Tests;

public sealed class SlotIdRulesTests
{
    [Theory]
    [InlineData("vanilla.helmet", true)]
    [InlineData("com.x.rings.ring1", true)]
    [InlineData("my-mod_2.slot", true)]
    [InlineData("helmet", false)]
    [InlineData("", false)]
    [InlineData(null, false)]
    [InlineData(".helmet", false)]
    [InlineData("vanilla.", false)]
    [InlineData("a..b", false)]
    [InlineData("a.b c", false)]
    [InlineData("a.b\tc", false)]
    [InlineData("a.b$", false)]
    [InlineData("a.b\n", false)]
    public void IsValid_Cases(string? slotId, bool expected)
    {
        Assert.Equal(expected, SlotIdRules.IsValid(slotId));
    }

    [Fact]
    public void IsValid_LengthLimit()
    {
        Assert.True(SlotIdRules.IsValid("a." + new string('b', 126)));
        Assert.False(SlotIdRules.IsValid("a." + new string('b', 127)));
    }

    [Fact]
    public void VanillaSlotIds_AreValidReservedAndOrdered()
    {
        Assert.Equal(
            new[] { "vanilla.helmet", "vanilla.chest", "vanilla.legs", "vanilla.cape", "vanilla.utility", "vanilla.trinket" },
            VanillaSlotIds.All);
        foreach (string id in VanillaSlotIds.All)
        {
            Assert.True(SlotIdRules.IsValid(id));
            Assert.StartsWith(VanillaSlotIds.ReservedPrefix, id);
        }
    }
}
