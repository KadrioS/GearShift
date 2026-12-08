using System.Text.RegularExpressions;

namespace GearShift.Core;

public static class SlotIdRules
{
    public const int MaxLength = 128;

    // \z, not $: in .NET, $ also matches before a trailing newline.
    private static readonly Regex SlotIdRegex = new Regex(@"^[A-Za-z0-9_-]+(\.[A-Za-z0-9_-]+)+\z", RegexOptions.Compiled);

    public static bool IsValid(string? slotId)
    {
        if (slotId == null || slotId.Length == 0 || slotId.Length > MaxLength)
        {
            return false;
        }

        return SlotIdRegex.IsMatch(slotId);
    }
}
