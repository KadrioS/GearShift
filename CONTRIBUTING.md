# Contributing

Thanks for taking the time. Translations are the contribution this mod benefits from most, and they are the easiest
to get started with.

## Translations

Language files live in [`src/GearShift/Translations/`](src/GearShift/Translations/), one JSON file per language. The
file name has to match Valheim's own name for that language, for example `Turkish.json` or
`Portuguese_Brazilian.json`. They are built into the DLL, so a player never sees a separate language folder.

[`English.json`](src/GearShift/Translations/English.json) is the reference. To fix or add a translation, change the
text, never the key.

**The rules that matter:**

1. **Exactly the same keys as `English.json`.** A missing key does not crash anything; the game shows the raw key
   instead, and a half-translated file looks fine until someone opens that screen.
2. **Keep the placeholders.** Some values contain `$1` or `$2`, for example `"gearshift_msg_switched": "$1 equipped"`.
   The mod puts the set's name there. Translate around them; do not remove, renumber or translate them.
3. **Window button labels stay short.** The window's buttons have a fixed width, so a label longer than the longest
   English one is cut off. Prefer a short word over a precise phrase.

Save as UTF-8 without a BOM. Line endings do not matter: `.gitattributes` normalizes them.

The unit tests check every language file against `English.json` (keys and placeholders), so `dotnet test` (below)
tells you before a pull request does.

## Reporting a bug

Please use the issue templates. They ask for the mod version, the BepInEx log and your other mods, which usually
decides whether a report can be acted on. Turn on `EnableDebugLogging` in the config's `Debug` section before you
reproduce the problem: the log then shows what each switch planned and did.

## Code changes

Please **open an issue before writing code**.

Development happens in a separate private repository; this one is the copy players see. A pull request against the
source here cannot be merged directly: the change has to be carried over by hand, and if it conflicts with work in
progress it may not be usable at all. An issue first costs you nothing and saves a patch that cannot land.

Bug reports, translations, documentation fixes and suggestions do not have this problem and are always welcome.

## Building from source

You need the .NET SDK (10 or newer) and a Valheim install with BepInEx, because the mod compiles against the game's
own assemblies. Those cannot be redistributed, which is also why this repository has no build workflow.
[`Directory.Build.props`](Directory.Build.props) says how to point the build at your install.

```powershell
dotnet restore .\GearShift.slnx --locked-mode
dotnet build .\GearShift.slnx -c Release --no-restore
dotnet test .\GearShift.slnx -c Release --no-restore
```

`GearShift.Core` is plain C# with no game types, and its tests run without the game. The plugin's output is
`src/GearShift/bin/Release/net472/GearShift.dll` and `GearShift.Core.dll`; both go into `BepInEx/plugins/GearShift/`.
Jotunn is needed at runtime and is not shipped with the mod.
