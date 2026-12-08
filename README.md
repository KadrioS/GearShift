<h1 align="center">GearShift</h1>

<h3 align="center">Swap your whole armor set with one key.</h3>

**Valheim makes you re-equip every piece by hand every time the fight changes. GearShift remembers the outfit and puts it on in one go.**

Save your helmet, chest, legs, cape, utility and trinket as named sets, then switch between them with a single key — a frost set for the mountains, a sneaky set for the swamp, a heavy set for the boss. The switch uses the game's own equip animation and timing, so it is quick, but it is not a cheat.

> **Built for Valheim 1.0.** Tested on Valheim 1.0.32.

---

## ⭐ What It Does

### 🔁 One key, the whole outfit

Press `H` and GearShift moves to your next saved set and puts it on. The switch plays one vanilla equip animation, as long as the slowest piece in the set takes to put on, and when it finishes every piece is on at once.

Sprinting, jumping or dodging cancel it the way they cancel any equip in Valheim, and then **nothing changes** — you never end up half in one set and half in another.

A set only touches the slots it has something for. A cold-weather set can hold just a helmet and a cape and leave the rest of your armor alone. If a piece is missing — sold, stored in a chest, left in a grave — the rest still goes on, and the message names what was missing.

### 🪟 Build your sets in a window

Press `J` (or click the set tab, below) and the GearShift window opens in the middle of the screen. Drag it anywhere you like; it remembers where you left it. Each set is one row, with a ghost slot for each piece.

<p align="center"><img src="https://cdn.jsdelivr.net/gh/KadrioS/GearShift@1.0.0/assets/images/Window.png" alt="The GearShift window with three sets"></p>

* **Copy equipped** turns what you are wearing right now into that set. This is the fastest way to start.
* **Assign one piece:** pick up an item in your inventory and click a ghost slot. The item stays where it is — a set remembers which item it is, it never holds the item itself.
* **Right-click** a ghost slot to clear it. **Rename** and **Clear** work on the whole set.
* **Equip** switches to the selected set, exactly as its key does. **Close** closes the window.
* A piece in your inventory shows at full colour, a missing or unusable one is dimmed with a red outline, a broken one shows the game's red durability bar, and a piece you are wearing gets the game's equipped background. While a switch runs, the pieces it is about to put on are marked the way the game marks a queued equip.

Everything saves the moment you change it. There is no Save button.

### 🛡️ The set tab

A tab on the left edge of the character panel shows your active set's name and the icon of its first piece. Hover it to see the whole set — missing pieces in red — and your keys. Click it to open the window.

<p align="center"><img src="https://cdn.jsdelivr.net/gh/KadrioS/GearShift@1.0.0/assets/images/SetTab.png" alt="The set tab on the character panel"></p>

### ⌨️ Keys where you can see them

The cycle key and the window key show up in the game's own button-hint bar, next to Valheim's entries, and follow your keys if you rebind them. With a weapon out, the combat bar shows the cycle key too.

Want a set on its own key? `Set1Key` to `Set5Key` switch straight to that set. They are unbound by default, so they never steal a key you already use.

<p align="center"><img src="https://cdn.jsdelivr.net/gh/KadrioS/GearShift@1.0.0/assets/images/KeyHints.png" alt="GearShift's keys in the button-hint bar"></p>

### 🧹 Optional: take off what the last set put on

By default, a set leaves a slot it has nothing for exactly as it is. Turn on `UnequipPreviousSet` and switching also takes off what the **previous** set put in a slot the new set leaves empty — swap from your Megingjord set to a set without a belt, and the belt comes off.

It only ever takes off the exact piece the previous set put on. A piece you put on by hand stays. It is your own setting; a server does not change it.

### 🏰 Server rules

Run GearShift on a dedicated server and its admin can set the rules for everyone who has the mod:

* `AllowSwitching` — turn set switching off entirely. Editing sets in the window is always allowed.
* `BlockInCombat` — refuse a switch while in combat: within `CombatSeconds` of hitting something or being hit.
* `CancelOnMove`, `CancelOnDamage` — cancel a running switch when the player moves or takes damage.
* `SetCount` — 2 to 5 sets. Lowering it hides sets; it never deletes them.
* `SwitchDurationMultiplier` — make switching faster or slower than the vanilla equip time.

The restrictions are all off by default and the equip time is the vanilla one: out of the box, GearShift adds no rule the game does not already have. Without GearShift on the server, each player uses their own values.

### 🌍 Every language Valheim speaks

GearShift follows the language you play in, all 36 of the game's languages, and switches the moment you change it in the settings menu — no restart.

Most of those translations are AI-assisted, so one may read awkwardly in your language. If it does, please tell me the better wording (see **Support And Feedback**) and it goes into the next version.

<p align="center"><img src="https://cdn.jsdelivr.net/gh/KadrioS/GearShift@1.0.0/assets/images/Turkish.png" alt="The GearShift window in Turkish"></p>

---

## ✅ Requirements And Compatibility

| | |
| :--- | :--- |
| **Game version** | **Valheim 1.0 or newer.** Tested on 1.0.32. |
| **Needs** | [BepInExPack Valheim](https://valheim.thunderstore.io/package/denikson/BepInExPack_Valheim/) 5.4.2360 or newer and [Jotunn](https://valheim.thunderstore.io/package/ValheimModding/Jotunn/) 2.30.2 or newer. |
| **Install on** | Your own game. It works on its own, in single player and in multiplayer, and players without it can still join you. Put it on a dedicated server too if you want the server rules above. |
| **Optional** | [Configuration Manager](https://valheim.thunderstore.io/package/Azumatt/Official_BepInEx_ConfigurationManager/), to change every setting in-game. |
| **Other mods** | The set tab sits on the character panel, clear of the inventory column that mods like Quick Stack Store, CurrencyPocket and Jewelcrafting use, and the window opens in the middle of the screen. If another mod's panel sits there, drag the window away once and it stays where you put it; the set tab has an offset setting. If something still overlaps, please report it and name the other mod. |

---

## 🔧 Installation

**With a mod manager** — [Thunderstore Mod Manager](https://www.overwolf.com/app/thunderstore-thunderstore_mod_manager), [r2modman](https://thunderstore.io/c/valheim/p/ebkr/r2modman/) or [Gale](https://thunderstore.io/c/valheim/p/Kesomannen/GaleModManager/) (recommended). Easiest, and it installs BepInEx and Jotunn for you.

**By hand** — install [BepInExPack Valheim](https://valheim.thunderstore.io/package/denikson/BepInExPack_Valheim/) and [Jotunn](https://valheim.thunderstore.io/package/ValheimModding/Jotunn/) first, then put both DLLs together in `Valheim/BepInEx/plugins/GearShift/`:

```text
BepInEx/
└── plugins/
    └── GearShift/
        ├── GearShift.dll
        └── GearShift.Core.dll
```

The languages are inside the DLL, so there is no other folder to keep track of.

---

## 🕹️ Getting Started

**Save your first set.** Put on the gear you want, open your inventory, press `J`, select a set and click **Copy equipped**. That set is now your current outfit.

**Save a second one.** Change into different gear, select another set and click **Copy equipped** again. **Rename** gives each set a name you will recognise in the message.

**Switch.** Close the inventory and press `H`. GearShift plays one equip animation and puts the next set on. Press `H` again to go on to the next one; empty sets are skipped.

That is all you need. Everything below is controls, settings and details.

---

## 🎮 Controls

| Action | Default |
| :--- | :--- |
| Switch to the next set | `H` |
| Open the GearShift window | `J`, or click the set tab |
| Switch straight to set 1–5 | `Set1Key` … `Set5Key`, unbound |
| Assign a piece | Pick up an item in your inventory, click a ghost slot |
| Clear a piece | Right-click its ghost slot |
| Close the window | `Esc` or the **Close** button (a second `Esc` closes the inventory) |

Every key can be rebound in the config. Keys are ignored while chat, the console or a text field has focus. GearShift is keyboard and mouse only for now; gamepad support is on the ideas list.

---

## 🖼️ More Screenshots

<details>
<summary><b>Click to expand</b></summary>

<br>

<p align="center">The message after a switch, naming a piece that was missing.</p>

<p align="center"><img src="https://cdn.jsdelivr.net/gh/KadrioS/GearShift@1.0.0/assets/images/Messages.png" alt="The switch message naming a missing piece"></p>

<p align="center">A per-set key, bound in Configuration Manager.</p>

<p align="center"><img src="https://cdn.jsdelivr.net/gh/KadrioS/GearShift@1.0.0/assets/images/PerSetKey.png" alt="Binding Set1Key in Configuration Manager"></p>

</details>

---

## ⚙️ Configuration

Install [Official BepInEx ConfigurationManager](https://valheim.thunderstore.io/package/Azumatt/Official_BepInEx_ConfigurationManager/) and press `F1` in-game. Editing `BepInEx/config/com.Kadrio.GearShift.cfg` by hand works too, and deleting that file restores every default on the next launch.

<details>
<summary><b>Every section, and what it covers</b></summary>

<br>

| Section | What it covers |
| :--- | :--- |
| **General** | The server rules: `AllowSwitching`, `BlockInCombat`, `CombatSeconds`, `CancelOnMove`, `CancelOnDamage`, `SetCount`, `SwitchDurationMultiplier`. Set by the server when it runs GearShift. |
| **Switching** | `UnequipPreviousSet`: take off what the previous set put on. Your own setting. |
| **Input** | `CycleKey`, `WindowKey` and `Set1Key` to `Set5Key`. |
| **UI** | Where the window sits (written when you drag it) and an adjustment for the set tab's position, both applied immediately. |
| **Debug** | Detailed logging. Off by default; turn it on before reporting a bug. |

</details>

---

## ❓ FAQ

<details>
<summary><b>Will this mod disable my achievements?</b></summary>

Valheim switches achievements off while **any** mod is installed. That is the game's own check and every mod trips it, GearShift included — but it is not permanent. The modded flag only exists in the running game, so removing your mods turns achievements back on.

What *is* permanent is the game's own cheat marking: console cheats, spawned items and world modifiers. GearShift does none of these — it equips your own items through the game's own equip calls.

Since Valheim 1.0.12 you can also opt back in while still modded. With the console enabled, run:

`yesiuseddevcommandsbutiwantmyachievementsanyway`

</details>

<details>
<summary><b>Do I need this on a server, or do my friends need it?</b></summary>

No to both. GearShift works on your own game, and other players see your new gear through the game's normal equipment sync. Friends without it can play with you as usual.

Put it on a dedicated server only if you want the server rules (`AllowSwitching`, `BlockInCombat` and the rest) to apply to everyone who has the mod.

</details>

<details>
<summary><b>Can I lose items?</b></summary>

No. A set stores which items it means, never the items themselves, so nothing moves into or out of your inventory. A piece that is missing when you switch is skipped and named in the message, and whatever is in that slot stays.

</details>

<details>
<summary><b>Why does a set not take off what it does not have?</b></summary>

On purpose: an empty slot in a set means "leave this alone", so a small set (just a helmet and a cape) can sit on top of whatever else you are wearing. If you would rather have a switch take off what the previous set put on, turn on `UnequipPreviousSet`.

</details>

<details>
<summary><b>More questions</b></summary>

<br>

**Can the same item be in two sets?** Yes. A set only remembers the item, so your favourite cape can be in every set you have. Switching between two sets that share it leaves it on.

**I carry two identical helmets. Which one does it use?** GearShift tells items apart by type, quality, style and who crafted them. If two are identical in all of those, it uses the one you are already wearing, otherwise the one in the best condition. Data another mod adds to an item, such as an Epic Loot enchantment or a Jewelcrafting gem, is not part of this, so two helmets that differ only there count as the same helmet.

**Does it work with ExtraSlots and other slot mods?** They run side by side. If a slot mod's panel overlaps the GearShift window, drag the window away once; it stays there. A set covers the six vanilla slots — helmet, chest, legs, cape, utility and trinket — and not the extra slots another mod adds. Built-in support for those is on the ideas list.

**Where are my sets saved?** On your character, so they travel with it to every world and server. Each character has its own sets.

**Is it safe to remove?** Yes. Your sets stay in your character file untouched, and they are there again if you reinstall GearShift.

**Can a server force the rules?** Yes, with the server rules above, as long as the server runs GearShift.

</details>

---

## 🐞 Known Issues

* **Keyboard and mouse only.** The window and the keys cannot be used with a gamepad yet.
* **Other mods' slots are not part of a set** (see the FAQ).
* **Items that differ only in another mod's data look the same to a set.** If you carry two copies of a piece that differ only in, say, an Epic Loot enchantment or a Jewelcrafting gem, a switch may put on the other copy. Keep only the copy you want in your inventory when it matters (see the FAQ).

Anything else, please report it — see **Support And Feedback** below.

---

## 🧭 Future Ideas

Things I may build next. No promises on any of them.

* **Mod support**, so a set can include the extra equipment slots other mods add, and any mod that adds a slot can make it part of a set.
* **Gamepad support** for the window and the keys.
* **Transmog**: wear one set's protection while showing another set's look.
* **Weapons and shields in a set**, so a set can be a whole loadout, not just the armor.
* **Copy sets between characters**, so a set you built once is there on your other characters too.

---

## 🤖 AI-Assisted Development

GearShift is marked **AI-Generated** on Thunderstore. That label is there by choice: AI assistance is a real part of how this mod is built, from the design to the code and the translations.

What it is not is unattended. Every release is reviewed, tested in game and judged by me before it goes out, and anything that breaks is mine to answer for.

---

## 💬 Support And Feedback

Found a bug, a bad translation, or a mod this one fights with? Tell me and name the other mod — that is usually the whole diagnosis.

Discord: **kadrio** · [GitHub Issues](https://github.com/KadrioS/GearShift/issues)

---

## 🔗 Mirrors

Same mod, same version — every site is updated at the same time.

[![Thunderstore](https://img.shields.io/badge/Thunderstore-Download-blue?style=for-the-badge)](https://thunderstore.io/c/valheim/p/KadrioS/GearShift/) [![Hexium](https://img.shields.io/badge/Hexium-Download-purple?style=for-the-badge)](https://valheim.hexium.gg/mods/KadrioS/GearShift) [![NexusMods](https://img.shields.io/badge/NexusMods-Download-orange?style=for-the-badge)](https://www.nexusmods.com/valheim/mods/5122)

---

## 📄 Documentation

* [Changelog](CHANGELOG.md) — full version history
* [Contributing](CONTRIBUTING.md) — translations, bug reports and building from source
* [License](LICENSE) — MIT

### Building From Source

Requires the .NET SDK 10 or newer and a Valheim install with BepInEx: the mod compiles against the game's own assemblies.

```powershell
dotnet restore .\GearShift.slnx --locked-mode
dotnet build .\GearShift.slnx -c Release --no-restore
dotnet test .\GearShift.slnx -c Release --no-restore
```

The output is `src/GearShift/bin/Release/net472/GearShift.dll` and `GearShift.Core.dll`. If Valheim or BepInEx is not in the default Steam location, [`Directory.Build.props`](Directory.Build.props) shows how to point the build at yours.

---

**Save it. Name it. Swap it.**

See you in Valheim.
