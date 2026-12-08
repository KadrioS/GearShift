using System.Text;

namespace GearShift.Core;

public static class SetNameRules
{
    public const int MaxLength = 20;

    public static string Normalize(string? name)
    {
        if (name == null || name.Length == 0)
        {
            return string.Empty;
        }

        var sb = new StringBuilder(name.Length);
        for (int i = 0; i < name.Length; i++)
        {
            char c = name[i];
            if (c != '$' && !char.IsControl(c))
            {
                sb.Append(c);
            }
        }

        string cleaned = sb.ToString().Trim();
        if (cleaned.Length <= MaxLength)
        {
            return cleaned;
        }

        int targetLength = MaxLength;
        if (char.IsHighSurrogate(cleaned[MaxLength - 1]))
        {
            targetLength = MaxLength - 1;
        }

        return cleaned.Substring(0, targetLength).TrimEnd();
    }
}
