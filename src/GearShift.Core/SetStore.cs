using System;
using System.Collections.Generic;

namespace GearShift.Core;

public sealed class SetStore
{
    public const int MaxSets = 5;

    private readonly List<LoadoutSet> _sets = new List<LoadoutSet>();

    public SetStore()
    {
        IsReadOnly = false;
        ActiveIndex = -1;
    }

    private SetStore(bool isReadOnly)
    {
        IsReadOnly = isReadOnly;
        ActiveIndex = -1;
    }

    public static SetStore CreateReadOnly()
    {
        return new SetStore(isReadOnly: true);
    }

    public bool IsReadOnly { get; }

    public IReadOnlyList<LoadoutSet> Sets => _sets;

    public int ActiveIndex { get; private set; }

    public void EnsureCount(int count)
    {
        if (IsReadOnly)
        {
            return;
        }

        int targetCount = Math.Min(count, MaxSets);
        while (_sets.Count < targetCount)
        {
            _sets.Add(new LoadoutSet(string.Empty));
        }
    }

    public bool Rename(int index, string name)
    {
        if (IsReadOnly || index < 0 || index >= _sets.Count)
        {
            return false;
        }

        _sets[index].SetName(name);
        return true;
    }

    public bool SetEntry(int index, string slotId, ItemRef item)
    {
        if (item == null)
        {
            throw new ArgumentNullException(nameof(item));
        }

        if (IsReadOnly || index < 0 || index >= _sets.Count || !SlotIdRules.IsValid(slotId))
        {
            return false;
        }

        _sets[index].SetEntry(slotId, item);
        return true;
    }

    public bool ClearEntry(int index, string slotId)
    {
        if (IsReadOnly || index < 0 || index >= _sets.Count || !SlotIdRules.IsValid(slotId))
        {
            return false;
        }

        return _sets[index].RemoveEntry(slotId);
    }

    public bool ClearSet(int index, IEnumerable<string> slotIds)
    {
        if (IsReadOnly || index < 0 || index >= _sets.Count)
        {
            return false;
        }

        if (slotIds != null)
        {
            foreach (string slotId in slotIds)
            {
                if (slotId != null)
                {
                    _sets[index].RemoveEntry(slotId);
                }
            }
        }

        return true;
    }

    public bool SetActive(int index)
    {
        if (IsReadOnly)
        {
            return false;
        }

        if (index != -1 && (index < 0 || index >= _sets.Count))
        {
            return false;
        }

        ActiveIndex = index;
        return true;
    }

    internal LoadoutSet AddLoadedSet(string name)
    {
        var set = new LoadoutSet(name);
        _sets.Add(set);
        return set;
    }

    internal void SetActiveUnchecked(int index)
    {
        ActiveIndex = index;
    }
}
