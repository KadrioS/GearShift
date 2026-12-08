using System;
using System.Collections.Generic;

namespace GearShift.Core;

public sealed class LoadoutSet
{
    private readonly Dictionary<string, ItemRef> _entries = new Dictionary<string, ItemRef>(StringComparer.Ordinal);

    internal LoadoutSet(string name)
    {
        Name = SetNameRules.Normalize(name);
    }

    public string Name { get; private set; }

    public IReadOnlyDictionary<string, ItemRef> Entries => _entries;

    public ItemRef? Get(string slotId)
    {
        if (slotId == null)
        {
            return null;
        }

        if (_entries.TryGetValue(slotId, out ItemRef item))
        {
            return item;
        }

        return null;
    }

    public bool HasEntryIn(IReadOnlyCollection<string> slotIds)
    {
        if (slotIds == null || slotIds.Count == 0 || _entries.Count == 0)
        {
            return false;
        }

        foreach (KeyValuePair<string, ItemRef> pair in _entries)
        {
            foreach (string slotId in slotIds)
            {
                if (string.Equals(pair.Key, slotId, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    internal void SetName(string name)
    {
        Name = SetNameRules.Normalize(name);
    }

    internal void SetEntry(string slotId, ItemRef item)
    {
        if (slotId == null)
        {
            throw new ArgumentNullException(nameof(slotId));
        }

        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        _entries[slotId] = item;
    }

    internal bool RemoveEntry(string slotId)
    {
        if (slotId == null)
        {
            return false;
        }

        return _entries.Remove(slotId);
    }
}
