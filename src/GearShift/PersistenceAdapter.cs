using System;
using System.Globalization;
using GearShift.Core;

namespace GearShift;

internal static class PersistenceAdapter
{
    public const string Key = "GearShift.Sets";
    public const string CorruptKey = "GearShift.Sets.corrupt";

    private static Player? _loadedFor;

    public static SetStore Store { get; private set; } = SetStore.CreateReadOnly();

    public static bool IsLoaded => _loadedFor != null && _loadedFor == Player.m_localPlayer;

    public static void Load(Player player)
    {
        if (player == null)
        {
            return;
        }

        string? raw = null;
        player.m_customData.TryGetValue(Key, out raw);

        ReadResult result = SetSerializer.Read(raw);
        SetStore store;

        switch (result.Status)
        {
            case ReadStatus.Empty:
            case ReadStatus.Ok:
                store = result.Store;
                store.EnsureCount(GearShiftRuntime.Config.SetCount.Value);
                break;

            case ReadStatus.Newer:
                store = result.Store;
                Log.Warning("Character sets use schema version " + result.Version + ", newer than this build supports (" + SetSerializer.CurrentVersion + "). Sets are read-only for this character.");
                break;

            case ReadStatus.Corrupt:
                if (!player.m_customData.ContainsKey(CorruptKey))
                {
                    player.m_customData[CorruptKey] = raw ?? string.Empty;
                    Log.Warning("Character sets could not be read (" + result.Error + "). The raw value was copied to " + CorruptKey + "; starting with empty sets.");
                }
                else
                {
                    Log.Warning("Character sets could not be read (" + result.Error + "). " + CorruptKey + " already exists and was left unchanged; starting with empty sets.");
                }

                store = new SetStore();
                store.EnsureCount(GearShiftRuntime.Config.SetCount.Value);
                break;

            default:
                store = new SetStore();
                store.EnsureCount(GearShiftRuntime.Config.SetCount.Value);
                break;
        }

        Store = store;
        _loadedFor = player;

        Log.Info("Sets loaded: " + result.Status + ", " + store.Sets.Count + " sets, active " + (store.ActiveIndex < 0 ? "none" : (store.ActiveIndex + 1).ToString(CultureInfo.InvariantCulture)) + (store.IsReadOnly ? ", read-only" : string.Empty));
        GearShiftWindow.MarkDirty();
    }

    public static bool Save()
    {
        if (!IsLoaded)
        {
            Log.Debug("Save skipped: no loaded character.");
            return false;
        }

        if (Store.IsReadOnly)
        {
            Log.Debug("Save skipped: sets are read-only.");
            return false;
        }

        Player? targetPlayer = _loadedFor;
        if (targetPlayer == null)
        {
            return false;
        }

        targetPlayer.m_customData[Key] = SetSerializer.Write(Store);
        return true;
    }
}
