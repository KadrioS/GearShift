using BepInEx.Logging;

namespace GearShift;

// Every line carries the "[GearShift]" prefix, so this mod's lines can be picked out of a shared log.
internal static class Log
{
    private const string Prefix = "[GearShift] ";

    private static ManualLogSource? _source;

    public static bool DebugEnabled { get; set; }

    public static void Init(ManualLogSource source)
    {
        _source = source;
    }

    public static void Debug(string message)
    {
        if (DebugEnabled)
        {
            _source?.LogInfo(Prefix + message);
        }
    }

    public static void Info(string message)
    {
        _source?.LogInfo(Prefix + message);
    }

    public static void Warning(string message)
    {
        _source?.LogWarning(Prefix + message);
    }

    public static void Error(string message)
    {
        _source?.LogError(Prefix + message);
    }
}
