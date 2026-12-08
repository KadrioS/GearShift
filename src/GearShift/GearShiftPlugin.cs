using System;
using System.IO;
using BepInEx;
using HarmonyLib;
using Jotunn.Managers;
using Jotunn.Utils;

namespace GearShift;

[BepInPlugin(PluginInfo.Guid, PluginInfo.Name, PluginInfo.Version)]
[BepInDependency(Jotunn.Main.ModGuid)]
[NetworkCompatibility(CompatibilityLevel.VersionCheckOnly, VersionStrictness.Minor)]
[SynchronizationMode(AdminOnlyStrictness.IfOnServer)]
public sealed class GearShiftPlugin : BaseUnityPlugin
{
    private void Awake()
    {
        Log.Init(Logger);
        Log.Info(PluginInfo.Name + " " + PluginInfo.Version + " loaded (Valheim "
            + global::Version.GetVersionString() + ", Jotunn "
            // Jotunn.Main.Version is a const, so it would name the Jotunn this was built against.
            + BepInEx.Bootstrap.Chainloader.PluginInfos[Jotunn.Main.ModGuid].Metadata.Version + ")");

        GearShiftRuntime.Init(new GearShiftConfig(Config));
        // A server sync can change it mid-session; the window rebuilds its rows.
        GearShiftRuntime.Config.SetCount.SettingChanged += (s, e) => OnSetCountChanged();
        // The set tab's tooltip names these keys and the cycle line depends on AllowSwitching.
        GearShiftRuntime.Config.CycleKey.SettingChanged += (s, e) => GearShiftWindow.MarkDirty();
        GearShiftRuntime.Config.WindowKey.SettingChanged += (s, e) => GearShiftWindow.MarkDirty();
        GearShiftRuntime.Config.AllowSwitching.SettingChanged += (s, e) => GearShiftWindow.MarkDirty();
        GearShiftRuntime.Config.WindowPositionX.SettingChanged += (s, e) => GearShiftWindow.ApplyPosition();
        GearShiftRuntime.Config.WindowPositionY.SettingChanged += (s, e) => GearShiftWindow.ApplyPosition();
        LoadTranslations();
        VanillaSlots.Register(GearShiftRuntime.Registry);
        new Harmony(PluginInfo.Guid).PatchAll(typeof(GearShiftPlugin).Assembly);
    }

    private void Update()
    {
        CombatTracker.Tick();
        InputController.Tick();
        EquipAdapter.Tick();
        GearShiftWindow.Tick();
        KeyHintInjector.Tick();
    }

    // New sets are needed at once, or a set key for them does nothing until the window refreshes.
    private static void OnSetCountChanged()
    {
        try
        {
            if (PersistenceAdapter.IsLoaded && !PersistenceAdapter.Store.IsReadOnly)
            {
                PersistenceAdapter.Store.EnsureCount(GearShiftRuntime.Config.SetCount.Value);
            }

            GearShiftWindow.MarkDirty();
        }
        catch (Exception ex)
        {
            Log.Error("Set count change failed: " + ex);
        }
    }

    private const string TranslationPrefix = "GearShift.Translations.";

    // One embedded file per game language, named as the game names it (Chinese_Trad, ...).
    private static void LoadTranslations()
    {
        foreach (string name in typeof(GearShiftPlugin).Assembly.GetManifestResourceNames())
        {
            if (name.StartsWith(TranslationPrefix, StringComparison.Ordinal) && name.EndsWith(".json", StringComparison.Ordinal))
            {
                LoadLanguage(name.Substring(TranslationPrefix.Length, name.Length - TranslationPrefix.Length - ".json".Length));
            }
        }
    }

    private static void LoadLanguage(string language)
    {
        using Stream? stream = typeof(GearShiftPlugin).Assembly.GetManifestResourceStream(TranslationPrefix + language + ".json");
        if (stream == null)
        {
            Log.Error("Embedded " + language + " translations are missing.");
            return;
        }

        using StreamReader reader = new StreamReader(stream);
        string text = reader.ReadToEnd();
        LocalizationManager.Instance.GetLocalization().AddJsonFile(language, text);
    }
}
