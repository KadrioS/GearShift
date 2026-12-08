using System;
using Xunit;

namespace GearShift.Core.Tests;

public sealed class NameListTests
{
    [Fact]
    public void Format_NoNames_ReturnsEmpty()
    {
        Assert.Equal(string.Empty, NameList.Format(new string?[0], 3));
    }

    [Fact]
    public void Format_OneName_ReturnsIt()
    {
        Assert.Equal("Bronze helmet", NameList.Format(new string?[] { "Bronze helmet" }, 3));
    }

    [Fact]
    public void Format_ExactlyMax_NoSuffix()
    {
        Assert.Equal("A, B, C", NameList.Format(new string?[] { "A", "B", "C" }, 3));
    }

    [Fact]
    public void Format_FiveNamesMaxThree_ShowsThreePlusTwo()
    {
        string?[] names = { "A", "B", "C", "D", "E" };

        Assert.Equal(3, NameList.DefaultMax);
        Assert.Equal("A, B, C +2", NameList.Format(names, NameList.DefaultMax));
    }

    [Fact]
    public void Format_SkipsNullAndEmpty_CountExcludesThem()
    {
        string?[] names = { "A", null, "", "B", "C", "D" };

        Assert.Equal("A, B, C +1", NameList.Format(names, 3));
    }

    [Fact]
    public void Format_NullList_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => NameList.Format(null!, 3));
    }

    [Fact]
    public void Format_MaxBelowOne_Throws()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => NameList.Format(new string?[] { "A" }, 0));
    }
}
