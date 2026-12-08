using Xunit;

namespace GearShift.Core.Tests;

public sealed class SetNameRulesTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("  Tank  ", "Tank")]
    [InlineData("Cold$Set", "ColdSet")]
    [InlineData("A\tB\nC", "ABC")]
    [InlineData("123456789012345678901234", "12345678901234567890")]
    public void Normalize_Cases(string? input, string expected)
    {
        Assert.Equal(expected, SetNameRules.Normalize(input));
    }

    [Fact]
    public void Normalize_DoesNotSplitSurrogatePair()
    {
        string input = new string('a', 19) + "\U0001F6E1" + "b";

        Assert.Equal(new string('a', 19), SetNameRules.Normalize(input));
    }

    [Fact]
    public void Normalize_TrimsAfterTruncation()
    {
        string input = new string('a', 19) + " b";

        Assert.Equal(new string('a', 19), SetNameRules.Normalize(input));
    }
}
