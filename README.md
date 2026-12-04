# Quest Checkmarks Redux

Client-side visual customization for **All Quests Checkmarks** by **ZGFueDkx (danx91)**.
Made by **ahav4ik**, with OpenAI Codex assistance.

Redux changes the appearance of checkmarks. All Quests Checkmarks remains responsible for quest eligibility, item counts, tooltips, status priority, visibility and item checkmark colors.

## Features

- Texture resolution from **1.0x to 10.0x**, without increasing the on-screen icon size.
- Five procedural icon packs: Symbols, Outline, Badges, Circle Check and Small Check.
- Independent pack selection for found-in-raid, active quests, future quests (FiR and non-FiR separately), squad, enough items, Collector, and trader quest completion.
- Original icons available independently for all eight selections.
- Live changes through F12. No raid restart is needed for configuration changes.
- Item checkmark position sliders, constrained to the item rectangle. Both default to zero.
- Trader completion markers, plus an optional switch for existing FiR markers in current and follow-up quest rewards.

**1.0x always uses the original texture.** Choose a value above 1.0x to see a replacement pack. An individual `Оригинал` selection preserves that icon's original texture at any resolution. The resolution setting changes texture detail, not the size of a mark on screen. Raster enlargement in `Исходная форма` mode cannot recreate lost original detail; the new packs are drawn again at the selected resolution.

## Requirements and compatibility

- Target: **SPT 4.1.6 / EFT build 40743**, Windows, BepInEx.
- **All Quests Checkmarks 1.4.0 or 1.4.1**, properly installed with its own client and server parts and dependencies.
- Redux itself is **client-only**. It has no server DLL; do not install it on a dedicated server/headless host.
- Optional: Interface10 / Interface11Backport (GUID `com.grifm0le.interface11backport`). Special hooks cover its quest rows, completion headers and follow-up rewards.
- MoreCheckmarks is incompatible with the required base mod. Redux does not fix that conflict.
- AQC's Fika support does not prove Redux co-op compatibility. Redux has **not** been tested in a live Fika session.
- Future AQC versions are not guaranteed compatible: Redux observes an internal AQC patch, not a public extension API.

Automated checks cover actual Harmony patch targets, AQC 1.4.0 and 1.4.1 status observation, resolution choices, pack shapes and position bounds. They do not replace an in-game visual check. See `RELEASE_CHECKLIST.md` in the source tree for the release validation status.

## Installation

1. Close the game.
2. Install All Quests Checkmarks and its dependencies using the original author's instructions. Redux does not include them.
3. If upgrading from the private **Sharper Quest Checkmarks** build, remove `BepInEx/plugins/Codex.SharperQuestCheckmarks.dll` first. Keep its config if you want settings imported. The two plugins must not run together.
4. Extract the Redux ZIP into the SPT folder containing `EscapeFromTarkov.exe`.
5. Confirm the file is at `BepInEx/plugins/QuestCheckmarksRedux/ahav4ik.QuestCheckmarksRedux.dll`.
6. Start the game. Press **F12**, open **ahav4ik-QuestCheckmarksRedux**, then choose your resolution and packs.

## Configuration

The current F12 labels are Russian:

| F12 section / option | Meaning |
| --- | --- |
| `Галочки` / `Разрешение галочек` | Texture resolution, 1.0 to 10.0 |
| `Галочки` / `Стиль галочек` | New shapes or enlargement of the source shape |
| `Паки значков` | Separate pack selection for each status |
| `Положение на предмете` | Horizontal and vertical movement within the item bounds; reset both to 0 for the default position |
| `Награды у торговцев` / `Подменять значки в наградах` | Optional reward badge replacement; off by default |

`Символы` = Symbols; `Контур` = Outline; `Плашки` = Badges; `Галочка в круге` = Circle Check; `Маленькая галочка` = Small Check; `Оригинал` = Original.

Config: `BepInEx/config/com.ahav4ik.questcheckmarksredux.cfg`.
On first use, the legacy `local.codex.spt.sharperquestcheckmarks.cfg` is copied if the new config does not exist. An existing Redux config is never overwritten by migration, and the legacy file is retained.

The reward option replaces only existing FiR badges in quest reward views. It does not fabricate quest requirements or guarantee priority over every possible third-party renderer. The available pack colors for AQC item statuses continue to come from AQC's own settings.

## Removal

Close the game and remove `BepInEx/plugins/QuestCheckmarksRedux`. Optionally remove the Redux config. This does not uninstall All Quests Checkmarks or change player profiles.

## Build

Windows with .NET Framework 4.x compiler and a local SPT 4.1.6 installation:

```powershell
.\build.ps1 -GamePath 'D:\Games\SPT'
.\package.ps1
```

The build references BepInEx, Harmony and Unity assemblies from your local game. No game assemblies or AQC binaries are distributed. `package.ps1` creates install and source ZIPs under `artifacts/release`.

Plugin GUID: `com.ahav4ik.questcheckmarksredux`.
Plugin metadata name: `ahav4ik-QuestCheckmarksRedux`.
Version: **1.4.0** (continuing the private Sharper Quest Checkmarks version sequence).

## License and credits

Quest Checkmarks Redux is distributed under **GNU GPL v3.0**, see `LICENSE`.
All Quests Checkmarks is a separate work by **ZGFueDkx / danx91**, also distributed under GPLv3: <https://github.com/danx91/AllQuestsCheckmarks>.
Redux is an unofficial visual extension and is not endorsed by the AQC author. AQC's binaries, source files and artwork are not bundled in this release. New glyph shapes are generated by Redux code.
