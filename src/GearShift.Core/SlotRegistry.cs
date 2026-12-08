using System;
using System.Collections.Generic;

namespace GearShift.Core;

public sealed class SlotRegistry
{
    private readonly HashSet<string> _registeredIds = new HashSet<string>(StringComparer.Ordinal);
    private readonly List<SlotEntry> _entries = new List<SlotEntry>();
    private int _sequenceCounter;

    public bool IsLocked { get; private set; }

    public RegistrationResult Register(SlotDescriptor slot, bool isVanilla = false)
    {
        if (slot == null)
        {
            throw new ArgumentNullException(nameof(slot));
        }

        if (IsLocked)
        {
            return RegistrationResult.Locked;
        }

        if (!SlotIdRules.IsValid(slot.Id))
        {
            return RegistrationResult.InvalidId;
        }

        if (isVanilla && !IsVanillaSlotId(slot.Id))
        {
            return RegistrationResult.InvalidId;
        }

        if (!isVanilla && slot.Id.StartsWith(VanillaSlotIds.ReservedPrefix, StringComparison.Ordinal))
        {
            return RegistrationResult.ReservedPrefix;
        }

        if (string.IsNullOrEmpty(slot.DisplayNameToken))
        {
            return RegistrationResult.InvalidToken;
        }

        if (_registeredIds.Contains(slot.Id))
        {
            return RegistrationResult.Duplicate;
        }

        _registeredIds.Add(slot.Id);
        _entries.Add(new SlotEntry(slot, isVanilla, _sequenceCounter++));
        return RegistrationResult.Accepted;
    }

    public void Lock()
    {
        IsLocked = true;
    }

    public bool Contains(string slotId)
    {
        if (slotId == null)
        {
            return false;
        }

        return _registeredIds.Contains(slotId);
    }

    public IReadOnlyList<SlotDescriptor> Slots
    {
        get
        {
            var result = new List<SlotDescriptor>(_entries.Count);

            for (int i = 0; i < VanillaSlotIds.All.Count; i++)
            {
                string vanillaId = VanillaSlotIds.All[i];
                for (int j = 0; j < _entries.Count; j++)
                {
                    if (_entries[j].IsVanilla && string.Equals(_entries[j].Descriptor.Id, vanillaId, StringComparison.Ordinal))
                    {
                        result.Add(_entries[j].Descriptor);
                        break;
                    }
                }
            }

            var nonVanilla = new List<SlotEntry>();
            for (int i = 0; i < _entries.Count; i++)
            {
                if (!_entries[i].IsVanilla)
                {
                    nonVanilla.Add(_entries[i]);
                }
            }

            nonVanilla.Sort((a, b) =>
            {
                int cmp = a.Descriptor.Order.CompareTo(b.Descriptor.Order);
                if (cmp != 0)
                {
                    return cmp;
                }

                return a.Sequence.CompareTo(b.Sequence);
            });

            for (int i = 0; i < nonVanilla.Count; i++)
            {
                result.Add(nonVanilla[i].Descriptor);
            }

            return result;
        }
    }

    public IReadOnlyList<string> SlotIds
    {
        get
        {
            var slots = Slots;
            var ids = new string[slots.Count];
            for (int i = 0; i < slots.Count; i++)
            {
                ids[i] = slots[i].Id;
            }

            return ids;
        }
    }

    private static bool IsVanillaSlotId(string id)
    {
        for (int i = 0; i < VanillaSlotIds.All.Count; i++)
        {
            if (string.Equals(VanillaSlotIds.All[i], id, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }

    private sealed class SlotEntry
    {
        public SlotEntry(SlotDescriptor descriptor, bool isVanilla, int sequence)
        {
            Descriptor = descriptor;
            IsVanilla = isVanilla;
            Sequence = sequence;
        }

        public SlotDescriptor Descriptor { get; }
        public bool IsVanilla { get; }
        public int Sequence { get; }
    }
}
