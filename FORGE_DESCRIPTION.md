## Quest Checkmarks Redux

Customize quest checkmarks with five icon packs, independent status styles, live F12 controls and texture resolution up to 10x.

**Requires All Quests Checkmarks by ZGFueDkx / danx91, installed separately with its client and server components and dependencies.** Redux itself is a client plugin.

### Features

- Five minimalist packs: Symbols, Outline, Badges, Circle Check and Small Check.
- Mix packs independently for found-in-raid, active quests, future FiR, future non-FiR, squad, enough items, Collector and trader completion.
- Select Original separately for every category.
- Texture resolution from 1.0x to 10.0x, preserving the icon's screen size.
- Live F12 changes and bounded horizontal/vertical item badge offsets.
- English settings by default, with a live English / Русский language selector. Translated sections, labels, tooltips and pack/style choices.
- Trader completion marks and optional replacement of existing FiR badges on current and follow-up quest rewards.

All Quests Checkmarks decides which status applies and which items are needed. Redux customizes the visual result. Item status colors remain controlled by AQC.

**At 1.0x the original texture is used. Select a resolution above 1.0x for new packs.**

To change language, open **F12 → ahav4ik-QuestCheckmarksRedux → 00 General / Общие → Language / Язык** and choose **English** or **Русский**. English is the default. Language changes apply without restarting the game. Existing 1.4.0 settings are preserved.

### Install

1. Close the game.
2. Install All Quests Checkmarks and its dependencies according to its author's instructions.
3. Remove any old `Codex.SharperQuestCheckmarks.dll` private build.
4. Extract this ZIP into your SPT game folder.
5. Check `BepInEx/plugins/QuestCheckmarksRedux/ahav4ik.QuestCheckmarksRedux.dll`.
6. Start the game and open F12 → **ahav4ik-QuestCheckmarksRedux**.

To uninstall, close the game and remove the QuestCheckmarksRedux plugin folder.

### Compatibility

Target: SPT 4.1.6 / EFT 40743. Supported AQC targets: 1.4.0 and 1.4.1.
Optional hooks support Interface10 / Interface11Backport.
MoreCheckmarks conflicts with AQC; Redux does not resolve that conflict.
Live Fika co-op compatibility has not been verified. Do not install Redux on a dedicated/headless host.

### Credits and license

Created by **ahav4ik** with OpenAI Codex assistance.
Requires **[All Quests Checkmarks by ZGFueDkx / danx91](https://github.com/danx91/AllQuestsCheckmarks)**.
Unofficial extension; not endorsed by the AQC author.
GNU GPLv3. Original AQC files are not included.

<!-- Publication draft: complete RELEASE_CHECKLIST.md before posting. -->
