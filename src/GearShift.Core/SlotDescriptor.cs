using System;

namespace GearShift.Core;

public sealed class SlotDescriptor
{
    public SlotDescriptor(string id, string displayNameToken, int order)
    {
        Id = id ?? throw new ArgumentNullException(nameof(id));
        DisplayNameToken = displayNameToken ?? throw new ArgumentNullException(nameof(displayNameToken));
        Order = order;
    }

    public string Id { get; }
    public string DisplayNameToken { get; }
    public int Order { get; }
}
