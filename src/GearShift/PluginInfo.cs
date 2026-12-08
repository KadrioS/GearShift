using System.Reflection;
using System.Runtime.CompilerServices;
using GearShift;

[assembly: AssemblyTitle(PluginInfo.Name)]
[assembly: AssemblyVersion(PluginInfo.Version)]
[assembly: AssemblyFileVersion(PluginInfo.Version)]
[assembly: AssemblyInformationalVersion(PluginInfo.Version)]
// A headless test harness (never shipped) drives the adapters directly.
[assembly: InternalsVisibleTo("GearShift.Harness")]
// The API is internal until a real mod asks for it; these test plugins still consume it.
[assembly: InternalsVisibleTo("GearShift.ApiProbe")]
[assembly: InternalsVisibleTo("GearShift.DevTools")]

namespace GearShift;

// The only place the version is written. BepInPlugin and the assembly attributes read it.
internal static class PluginInfo
{
    public const string Guid = "com.Kadrio.GearShift";
    public const string Name = "GearShift";
    public const string Version = "1.0.0";
}
