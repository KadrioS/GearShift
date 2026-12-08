using System;
using Xunit;

namespace GearShift.Core.Tests;

public sealed class ItemRefTests
{
    [Fact]
    public void Equals_SameFields_AreEqual()
    {
        var a = new ItemRef("HelmetBronze", 2, 0, 42L);
        var b = new ItemRef("HelmetBronze", 2, 0, 42L);

        Assert.True(a.Equals(b));
        Assert.True(a == b);
        Assert.False(a != b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
    }

    [Theory]
    [InlineData("HelmetIron", 2, 0, 42L)]
    [InlineData("HelmetBronze", 3, 0, 42L)]
    [InlineData("HelmetBronze", 2, 1, 42L)]
    [InlineData("HelmetBronze", 2, 0, 43L)]
    [InlineData("helmetbronze", 2, 0, 42L)]
    public void Equals_AnyFieldDiffers_AreNotEqual(string prefab, int quality, int variant, long crafter)
    {
        var a = new ItemRef("HelmetBronze", 2, 0, 42L);
        var b = new ItemRef(prefab, quality, variant, crafter);

        Assert.False(a.Equals(b));
        Assert.True(a != b);
    }

    [Fact]
    public void Equals_Null_IsFalse()
    {
        var a = new ItemRef("CapeWolf", 1, 0, 0L);

        Assert.False(a.Equals(null));
        Assert.False(a == null);
        Assert.True(a != null);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public void Constructor_EmptyPrefab_Throws(string? prefab)
    {
        Assert.ThrowsAny<ArgumentException>(() => new ItemRef(prefab!, 1, 0, 0L));
    }

    [Fact]
    public void ToString_NamesAllFields()
    {
        Assert.Equal("CapeWolf q3 v1 c77", new ItemRef("CapeWolf", 3, 1, 77L).ToString());
    }
}
