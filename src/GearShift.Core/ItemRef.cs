using System;

namespace GearShift.Core;

public sealed class ItemRef : IEquatable<ItemRef>
{
    public ItemRef(string prefabName, int quality, int variant, long crafterId)
    {
        if (string.IsNullOrEmpty(prefabName))
        {
            throw new ArgumentException("Prefab name cannot be null or empty.", nameof(prefabName));
        }

        PrefabName = prefabName;
        Quality = quality;
        Variant = variant;
        CrafterId = crafterId;
    }

    public string PrefabName { get; }
    public int Quality { get; }
    public int Variant { get; }
    public long CrafterId { get; }

    public bool Equals(ItemRef? other)
    {
        if (other is null)
        {
            return false;
        }

        if (ReferenceEquals(this, other))
        {
            return true;
        }

        return string.Equals(PrefabName, other.PrefabName, StringComparison.Ordinal)
            && Quality == other.Quality
            && Variant == other.Variant
            && CrafterId == other.CrafterId;
    }

    public override bool Equals(object? obj)
    {
        return Equals(obj as ItemRef);
    }

    public override int GetHashCode()
    {
        unchecked
        {
            int hash = 17;
            hash = (hash * 31) + StringComparer.Ordinal.GetHashCode(PrefabName);
            hash = (hash * 31) + Quality.GetHashCode();
            hash = (hash * 31) + Variant.GetHashCode();
            hash = (hash * 31) + CrafterId.GetHashCode();
            return hash;
        }
    }

    public override string ToString()
    {
        return $"{PrefabName} q{Quality} v{Variant} c{CrafterId}";
    }

    public static bool operator ==(ItemRef? left, ItemRef? right)
    {
        if (ReferenceEquals(left, right))
        {
            return true;
        }

        if (left is null || right is null)
        {
            return false;
        }

        return left.Equals(right);
    }

    public static bool operator !=(ItemRef? left, ItemRef? right)
    {
        return !(left == right);
    }
}
