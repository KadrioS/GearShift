using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GearShift.Core;

public static class NameList
{
    public const int DefaultMax = 3;

    public static string Format(IReadOnlyList<string?> names, int max)
    {
        if (names == null)
        {
            throw new ArgumentNullException(nameof(names));
        }

        if (max < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(max));
        }

        List<string> validNames = new List<string>();
        for (int i = 0; i < names.Count; i++)
        {
            string? name = names[i];
            if (name != null && name.Length > 0)
            {
                validNames.Add(name);
            }
        }

        if (validNames.Count == 0)
        {
            return string.Empty;
        }

        int shownCount = Math.Min(validNames.Count, max);
        int extraCount = validNames.Count - shownCount;

        StringBuilder sb = new StringBuilder();
        for (int i = 0; i < shownCount; i++)
        {
            if (i > 0)
            {
                sb.Append(", ");
            }

            sb.Append(validNames[i]);
        }

        if (extraCount > 0)
        {
            sb.Append(" +");
            sb.Append(extraCount.ToString(CultureInfo.InvariantCulture));
        }

        return sb.ToString();
    }
}
