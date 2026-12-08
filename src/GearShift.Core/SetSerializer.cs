using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace GearShift.Core;

public static class SetSerializer
{
    public const int CurrentVersion = 1;
    public const int MaxEntriesPerSet = 64;

    public static string Write(SetStore store)
    {
        if (store == null)
        {
            throw new ArgumentNullException(nameof(store));
        }

        if (store.IsReadOnly)
        {
            throw new InvalidOperationException("Cannot serialize a read-only store.");
        }

        var sb = new StringBuilder();
        sb.Append("v=");
        sb.Append(CurrentVersion.ToString(CultureInfo.InvariantCulture));
        sb.Append('\n');
        sb.Append("active=");
        sb.Append(store.ActiveIndex.ToString(CultureInfo.InvariantCulture));

        for (int i = 0; i < store.Sets.Count; i++)
        {
            LoadoutSet set = store.Sets[i];
            sb.Append('\n');
            sb.Append("set=");
            sb.Append(Escape(set.Name));

            var entryKeys = new List<string>(set.Entries.Keys);
            entryKeys.Sort(StringComparer.Ordinal);

            for (int j = 0; j < entryKeys.Count; j++)
            {
                string slotId = entryKeys[j];
                ItemRef item = set.Entries[slotId];

                sb.Append('\n');
                sb.Append("e=");
                sb.Append(Escape(slotId));
                sb.Append('\t');
                sb.Append(Escape(item.PrefabName));
                sb.Append('\t');
                sb.Append(item.Quality.ToString(CultureInfo.InvariantCulture));
                sb.Append('\t');
                sb.Append(item.Variant.ToString(CultureInfo.InvariantCulture));
                sb.Append('\t');
                sb.Append(item.CrafterId.ToString(CultureInfo.InvariantCulture));
            }
        }

        return sb.ToString();
    }

    public static ReadResult Read(string? raw)
    {
        try
        {
            if (raw == null || raw.Length == 0)
            {
                return new ReadResult(ReadStatus.Empty, new SetStore(), 0, null);
            }

            string[] lines = raw.Split('\n');
            int lineCount = lines.Length;

            for (int i = 0; i < lineCount; i++)
            {
                string line = lines[i];
                if (line.Length > 0 && line[line.Length - 1] == '\r')
                {
                    lines[i] = line.Substring(0, line.Length - 1);
                }
            }

            if (lineCount > 0 && lines[lineCount - 1].Length == 0)
            {
                lineCount--;
            }

            if (lineCount == 0)
            {
                return new ReadResult(ReadStatus.Empty, new SetStore(), 0, null);
            }

            string line1 = lines[0];
            if (!line1.StartsWith("v=", StringComparison.Ordinal))
            {
                return CorruptResult(1, "Line 1 must start with v=");
            }

            string vStr = line1.Substring(2);
            if (!int.TryParse(vStr, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int version))
            {
                return CorruptResult(1, "Invalid version format");
            }

            if (version < 1)
            {
                return CorruptResult(1, "Version must be >= 1");
            }

            if (version > CurrentVersion)
            {
                return new ReadResult(ReadStatus.Newer, SetStore.CreateReadOnly(), version, null);
            }

            if (lineCount < 2)
            {
                return CorruptResult(2, "Missing active index line");
            }

            string line2 = lines[1];
            if (!line2.StartsWith("active=", StringComparison.Ordinal))
            {
                return CorruptResult(2, "Line 2 must start with active=");
            }

            string activeStr = line2.Substring(7);
            if (!int.TryParse(activeStr, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int activeRaw))
            {
                return CorruptResult(2, "Invalid active index format");
            }

            var store = new SetStore();
            LoadoutSet? currentSet = null;
            int currentSetEntryCount = 0;
            var currentSetSlots = new HashSet<string>(StringComparer.Ordinal);

            for (int i = 2; i < lineCount; i++)
            {
                int lineNumber = i + 1;
                string line = lines[i];

                if (line.Length == 0)
                {
                    return CorruptResult(lineNumber, "Unexpected empty line");
                }

                if (line.StartsWith("set=", StringComparison.Ordinal))
                {
                    if (store.Sets.Count >= SetStore.MaxSets)
                    {
                        return CorruptResult(lineNumber, "Exceeded maximum sets limit");
                    }

                    string rawName = line.Substring(4);
                    string name = Unescape(rawName, out bool validEscaping);
                    if (!validEscaping)
                    {
                        return CorruptResult(lineNumber, "Invalid character escaping in set name");
                    }

                    currentSet = store.AddLoadedSet(name);
                    currentSetEntryCount = 0;
                    currentSetSlots.Clear();
                }
                else if (line.StartsWith("e=", StringComparison.Ordinal))
                {
                    if (currentSet == null)
                    {
                        return CorruptResult(lineNumber, "Entry defined before any set");
                    }

                    string payload = line.Substring(2);
                    string[] fields = payload.Split('\t');
                    if (fields.Length != 5)
                    {
                        return CorruptResult(lineNumber, "Entry line must contain exactly 5 tab-separated fields");
                    }

                    string slotId = Unescape(fields[0], out bool valid0);
                    if (!valid0 || !SlotIdRules.IsValid(slotId))
                    {
                        return CorruptResult(lineNumber, "Invalid slot ID");
                    }

                    if (!currentSetSlots.Add(slotId))
                    {
                        return CorruptResult(lineNumber, "Duplicate slot ID in set");
                    }

                    string prefabName = Unescape(fields[1], out bool valid1);
                    if (!valid1 || prefabName.Length == 0)
                    {
                        return CorruptResult(lineNumber, "Invalid prefab name");
                    }

                    string qStr = Unescape(fields[2], out bool valid2);
                    if (!valid2 || !int.TryParse(qStr, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int quality))
                    {
                        return CorruptResult(lineNumber, "Invalid quality value");
                    }

                    string variantStr = Unescape(fields[3], out bool valid3);
                    if (!valid3 || !int.TryParse(variantStr, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out int variant))
                    {
                        return CorruptResult(lineNumber, "Invalid variant value");
                    }

                    string cStr = Unescape(fields[4], out bool valid4);
                    if (!valid4 || !long.TryParse(cStr, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long crafterId))
                    {
                        return CorruptResult(lineNumber, "Invalid crafter ID value");
                    }

                    if (currentSetEntryCount >= MaxEntriesPerSet)
                    {
                        return CorruptResult(lineNumber, "Exceeded maximum entries per set");
                    }

                    ItemRef item = new ItemRef(prefabName, quality, variant, crafterId);
                    currentSet.SetEntry(slotId, item);
                    currentSetEntryCount++;
                }
                else
                {
                    return CorruptResult(lineNumber, "Unrecognized line format");
                }
            }

            int targetActive = (activeRaw >= 0 && activeRaw < store.Sets.Count) ? activeRaw : -1;
            store.SetActiveUnchecked(targetActive);
            return new ReadResult(ReadStatus.Ok, store, version, null);
        }
        catch (Exception ex)
        {
            return CorruptResult(1, ex.Message);
        }
    }

    private static ReadResult CorruptResult(int lineNumber, string message)
    {
        return new ReadResult(ReadStatus.Corrupt, new SetStore(), 0, $"Corrupt at line {lineNumber}: {message}");
    }

    private static string Escape(string? value)
    {
        if (value == null || value.Length == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(value.Length);
        for (int i = 0; i < value.Length; i++)
        {
            char c = value[i];
            switch (c)
            {
                case '\\':
                    sb.Append(@"\\");
                    break;
                case '\t':
                    sb.Append(@"\t");
                    break;
                case '\n':
                    sb.Append(@"\n");
                    break;
                case '\r':
                    sb.Append(@"\r");
                    break;
                default:
                    sb.Append(c);
                    break;
            }
        }

        return sb.ToString();
    }

    private static string Unescape(string input, out bool isValid)
    {
        if (input.Length == 0)
        {
            isValid = true;
            return string.Empty;
        }

        if (input.IndexOf('\\') < 0)
        {
            isValid = true;
            return input;
        }

        var sb = new StringBuilder(input.Length);
        for (int i = 0; i < input.Length; i++)
        {
            char c = input[i];
            if (c == '\\')
            {
                if (i + 1 >= input.Length)
                {
                    isValid = false;
                    return string.Empty;
                }

                char next = input[i + 1];
                switch (next)
                {
                    case '\\':
                        sb.Append('\\');
                        break;
                    case 't':
                        sb.Append('\t');
                        break;
                    case 'n':
                        sb.Append('\n');
                        break;
                    case 'r':
                        sb.Append('\r');
                        break;
                    default:
                        isValid = false;
                        return string.Empty;
                }

                i++;
            }
            else
            {
                sb.Append(c);
            }
        }

        isValid = true;
        return sb.ToString();
    }
}
