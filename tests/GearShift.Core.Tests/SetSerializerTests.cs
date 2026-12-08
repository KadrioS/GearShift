using System;
using System.Linq;
using Xunit;

namespace GearShift.Core.Tests;

public sealed class SetSerializerTests
{
    private static readonly ItemRef Helmet = new ItemRef("HelmetBronze", 1, 0, 0L);
    private static readonly ItemRef Cape = new ItemRef("CapeWolf", 4, 2, 123456789012L);
    private static readonly ItemRef Ring = new ItemRef("RingGold", 1, 0, -7L);

    [Fact]
    public void Read_Null_IsEmpty()
    {
        ReadResult result = SetSerializer.Read(null);

        Assert.Equal(ReadStatus.Empty, result.Status);
        Assert.False(result.Store.IsReadOnly);
        Assert.Empty(result.Store.Sets);
        Assert.Null(result.Error);
    }

    [Fact]
    public void Read_EmptyString_IsEmpty()
    {
        Assert.Equal(ReadStatus.Empty, SetSerializer.Read("").Status);
    }

    [Fact]
    public void Write_ExactFormat()
    {
        var store = new SetStore();
        store.EnsureCount(1);
        store.Rename(0, "Tank");
        store.SetEntry(0, VanillaSlotIds.Helmet, Helmet);
        store.SetEntry(0, VanillaSlotIds.Cape, Cape);
        store.SetActive(0);

        Assert.Equal(
            "v=1\nactive=0\nset=Tank\ne=vanilla.cape\tCapeWolf\t4\t2\t123456789012\ne=vanilla.helmet\tHelmetBronze\t1\t0\t0",
            SetSerializer.Write(store));
    }

    [Fact]
    public void RoundTrip_PreservesEverything()
    {
        var store = new SetStore();
        store.EnsureCount(3);
        store.Rename(0, "Tank");
        store.SetEntry(0, VanillaSlotIds.Helmet, Helmet);
        store.SetEntry(0, VanillaSlotIds.Cape, Cape);
        store.SetEntry(0, "com.gone.ring", Ring);
        store.Rename(2, "Cold");
        store.SetEntry(2, VanillaSlotIds.Helmet, Helmet);
        store.SetActive(2);

        ReadResult result = SetSerializer.Read(SetSerializer.Write(store));

        Assert.Equal(ReadStatus.Ok, result.Status);
        Assert.Equal(1, result.Version);
        Assert.Equal(3, result.Store.Sets.Count);
        Assert.Equal(2, result.Store.ActiveIndex);
        Assert.Equal("Tank", result.Store.Sets[0].Name);
        Assert.Equal("", result.Store.Sets[1].Name);
        Assert.Equal("Cold", result.Store.Sets[2].Name);
        Assert.Equal(3, result.Store.Sets[0].Entries.Count);
        Assert.Equal(Cape, result.Store.Sets[0].Get(VanillaSlotIds.Cape));
        Assert.Equal(Ring, result.Store.Sets[0].Get("com.gone.ring"));
        Assert.Empty(result.Store.Sets[1].Entries);
        Assert.Equal(Helmet, result.Store.Sets[2].Get(VanillaSlotIds.Helmet));
    }

    [Fact]
    public void RoundTrip_EscapesSpecialCharacters()
    {
        var odd = new ItemRef("Odd\\Name\tX\nY\rZ", 1, 0, 0L);
        var store = new SetStore();
        store.EnsureCount(1);
        store.Rename(0, "A\\B");
        store.SetEntry(0, VanillaSlotIds.Helmet, odd);

        string text = SetSerializer.Write(store);
        ReadResult result = SetSerializer.Read(text);

        Assert.Equal(ReadStatus.Ok, result.Status);
        Assert.Equal("A\\B", result.Store.Sets[0].Name);
        Assert.Equal(odd, result.Store.Sets[0].Get(VanillaSlotIds.Helmet));
        Assert.Equal(3, text.Count(c => c == '\n'));
    }

    [Fact]
    public void Read_CrLfAndTrailingNewline_Accepted()
    {
        ReadResult result = SetSerializer.Read("v=1\r\nactive=-1\r\nset=A\r\n");

        Assert.Equal(ReadStatus.Ok, result.Status);
        Assert.Equal("A", Assert.Single(result.Store.Sets).Name);
    }

    [Fact]
    public void Read_NewerVersion_IsReadOnlyAndUnparsed()
    {
        ReadResult result = SetSerializer.Read("v=2\nanything goes here");

        Assert.Equal(ReadStatus.Newer, result.Status);
        Assert.Equal(2, result.Version);
        Assert.True(result.Store.IsReadOnly);
        Assert.Empty(result.Store.Sets);
    }

    [Theory]
    [InlineData("garbage")]
    [InlineData("v=x\nactive=0")]
    [InlineData("v=0\nactive=0")]
    [InlineData("v=1")]
    [InlineData("v=1\nactive=zero")]
    [InlineData("v=1\nactive=0\nfoo=bar")]
    [InlineData("v=1\nactive=0\ne=vanilla.helmet\tHelmetBronze\t1\t0\t0")]
    [InlineData("v=1\nactive=0\nset=A\ne=vanilla.helmet\tHelmetBronze\t1\t0")]
    [InlineData("v=1\nactive=0\nset=A\ne=vanilla.helmet\tHelmetBronze\tone\t0\t0")]
    [InlineData("v=1\nactive=0\nset=A\ne=vanilla.helmet\t\t1\t0\t0")]
    [InlineData("v=1\nactive=0\nset=A\ne=helmet\tHelmetBronze\t1\t0\t0")]
    [InlineData("v=1\nactive=0\nset=A\ne=vanilla.helmet\tA\t1\t0\t0\ne=vanilla.helmet\tB\t1\t0\t0")]
    [InlineData("v=1\nactive=0\nset=A\\q")]
    [InlineData("v=1\nactive=0\nset=A\\")]
    [InlineData("v=1\nactive=0\nset=A\nset=B\nset=C\nset=D\nset=E\nset=F")]
    [InlineData("v=1\nactive=0\n\nset=A")]
    public void Read_Corrupt_Cases(string raw)
    {
        ReadResult result = SetSerializer.Read(raw);

        Assert.Equal(ReadStatus.Corrupt, result.Status);
        Assert.False(string.IsNullOrEmpty(result.Error));
        Assert.False(result.Store.IsReadOnly);
        Assert.Empty(result.Store.Sets);
    }

    [Fact]
    public void Read_TooManyEntries_Corrupt()
    {
        string raw = "v=1\nactive=0\nset=A";
        for (int i = 0; i <= SetSerializer.MaxEntriesPerSet; i++)
        {
            raw += "\ne=com.x.s" + i + "\tRingGold\t1\t0\t0";
        }

        Assert.Equal(ReadStatus.Corrupt, SetSerializer.Read(raw).Status);
    }

    [Fact]
    public void Read_MaxEntries_Ok()
    {
        string raw = "v=1\nactive=0\nset=A";
        for (int i = 0; i < SetSerializer.MaxEntriesPerSet; i++)
        {
            raw += "\ne=com.x.s" + i + "\tRingGold\t1\t0\t0";
        }

        ReadResult result = SetSerializer.Read(raw);

        Assert.Equal(ReadStatus.Ok, result.Status);
        Assert.Equal(SetSerializer.MaxEntriesPerSet, result.Store.Sets[0].Entries.Count);
    }

    [Theory]
    [InlineData("v=1\nactive=7\nset=A", -1)]
    [InlineData("v=1\nactive=-2\nset=A", -1)]
    [InlineData("v=1\nactive=-1\nset=A", -1)]
    [InlineData("v=1\nactive=0\nset=A", 0)]
    public void Read_ActiveOutOfRange_BecomesNone(string raw, int expected)
    {
        ReadResult result = SetSerializer.Read(raw);

        Assert.Equal(ReadStatus.Ok, result.Status);
        Assert.Equal(expected, result.Store.ActiveIndex);
    }

    [Fact]
    public void Read_NameIsNormalized()
    {
        Assert.Equal("Tank", SetSerializer.Read("v=1\nactive=0\nset=  Tank$  ").Store.Sets[0].Name);
    }

    [Fact]
    public void Write_ReadOnlyStore_Throws()
    {
        Assert.Throws<InvalidOperationException>(() => SetSerializer.Write(SetStore.CreateReadOnly()));
    }

    [Fact]
    public void Write_Null_Throws()
    {
        Assert.Throws<ArgumentNullException>(() => SetSerializer.Write(null!));
    }

    [Theory]
    [InlineData("\0")]
    [InlineData("v=")]
    [InlineData("v=99999999999999999999")]
    [InlineData("v=1\nactive=0\nset=\\\\\\")]
    [InlineData("v=1\nactive=0\nset=A\ne=")]
    [InlineData("v=1\nactive=0\nset=A\ne=\t\t\t\t")]
    [InlineData("v=1\nactive=0\nset=A\ne=a.b\tX\t1\t0\t99999999999999999999")]
    public void Read_NeverThrows(string raw)
    {
        Assert.Null(Record.Exception(() => SetSerializer.Read(raw)));
    }
}
