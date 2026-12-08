using System.Collections.Generic;

namespace GearShift.Core;

public static class VanillaSlotIds
{
    public const string ReservedPrefix = "vanilla.";
    public const string Helmet = "vanilla.helmet";
    public const string Chest = "vanilla.chest";
    public const string Legs = "vanilla.legs";
    public const string Cape = "vanilla.cape";
    public const string Utility = "vanilla.utility";
    public const string Trinket = "vanilla.trinket";

    public static IReadOnlyList<string> All { get; } = new[]
    {
        Helmet,
        Chest,
        Legs,
        Cape,
        Utility,
        Trinket
    };
}
