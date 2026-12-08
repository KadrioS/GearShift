using System;
using System.Collections.Generic;

namespace GearShift.Core;

public static class SetCycle
{
    public static int Next(IReadOnlyList<LoadoutSet> sets, int visibleCount, int activeIndex, IReadOnlyCollection<string> activeSlotIds)
    {
        if (sets == null || sets.Count == 0 || visibleCount <= 0 || activeSlotIds == null || activeSlotIds.Count == 0)
        {
            return -1;
        }

        int n = Math.Min(visibleCount, sets.Count);
        if (n <= 0)
        {
            return -1;
        }

        if (activeIndex >= 0 && activeIndex < n)
        {
            for (int k = 1; k <= n; k++)
            {
                int idx = (activeIndex + k) % n;
                if (sets[idx].HasEntryIn(activeSlotIds))
                {
                    return idx;
                }
            }
        }
        else
        {
            for (int i = 0; i < n; i++)
            {
                if (sets[i].HasEntryIn(activeSlotIds))
                {
                    return i;
                }
            }
        }

        return -1;
    }
}
