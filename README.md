<p align="center">
  <img src="assets/gigabonk.png" alt="GigaBonk" width="176" height="176">
</p>

# GigaBonk

**A quality-of-life mod for MegaBonk** · Public beta 0.1.0 · Windows x64 (IL2CPP)

Which weapon is carrying your run? How long until the next swarm? GigaBonk puts the answers on your HUD. Press **F3** to choose what you see and where it goes.

[Install](#install) · [Screenshots](#screenshots) · [Player guide](GUIDE.md)

[![Calcium mid-jump with live DPS, keyboard inputs, a speed graph and the next five encounters on the HUD](assets/screenshots/gameplay.png)](assets/screenshots/gameplay.png)

## Features

| Feature | What you get |
| --- | --- |
| **Damage meter** | Switch between five-second DPS and total damage. See each source's share, your peak DPS and a gold crown for the top contributor at the end of a run. |
| **Event timeline** | Count down to minibosses, swarms and the final swarm. Keep the next five events in view or show just the next one. |
| **Character stats** | See the bonuses from Unlocks while choosing a character. Dock the panel at the bottom or have it follow the cursor. |
| **Speedometer** | Track horizontal or 3D speed with a four-second graph and peak. Calcium's Speed Demon percentage shakes as it approaches the cap. |
| **Input display** | See your movement, jump, slide and interact keys light up as you play. Optional mouse buttons show clicks. |
| **HUD editor** | Drag the four widgets, resize them from the corners and snap them into alignment. Save your layout for future runs. |
| **Faster chests** | Speed up the full reveal by 2× to 5×, skip it, or let Smart mode take the item when you're out of banishes. Keep legendary reveals if you like. |

## Pick a mode before you play

**Casual is on by default.** It enables chest controls and blocks leaderboard submissions for the run. To use faster chests, turn off **Skip Chest Animation** in MegaBonk.

**Competitive** keeps the HUD and character stats, disables chest changes and leaves score eligibility to MegaBonk. Switch to Competitive **before starting a fresh run**. Entering Casual even briefly blocks submissions for the rest of that run. Competitive mode cannot guarantee leaderboard eligibility.

[![The F3 menu with the Casual mode switch next to Close and the Scores blocked indicator](assets/screenshots/f3-menu.png)](assets/screenshots/f3-menu.png)

## Install

Close MegaBonk and choose one method.

- **Windows installer** — Download `GigaBonkSetup.exe` from Releases, select the folder containing `Megabonk.exe` and click **Install GigaBonk**. Setup installs BepInEx if needed. Requires .NET Framework 4.7.2 or later.
- **Mod manager** — Install GigaBonk in your MegaBonk profile and launch the modded game through the manager.
- **Manual** — Install [BepInEx IL2CPP 6.0.794](https://thunderstore.io/c/megabonk/p/BepInEx/BepInExPack_IL2CPP/) and merge the Thunderstore ZIP's `BepInEx` folder into the game directory.

The first launch can take a few minutes. Look for the yellow **GigaBonk** badge on the main menu. Press **F3 → Edit HUD** to arrange your widgets. On a Mac, try **Fn+F3**.

[Player guide and uninstall options](GUIDE.md) · [Release notes](CHANGELOG.md) · [Building from source and CrossOver](DEVELOPMENT.md)

## Screenshots

Click any screenshot to see it at full size.

| HUD editor | Event timeline |
| :---: | :---: |
| [![Four movable widgets with the timeline selected and yellow resize handles at its corners](assets/screenshots/hud-editor.png)](assets/screenshots/hud-editor.png) | [![A double miniboss encounter in 1 minute 56 seconds, followed by mummy and scorpion swarms](assets/screenshots/event-timeline.png)](assets/screenshots/event-timeline.png) |

| Character stats | Run recap |
| :---: | :---: |
| [![Megachad's character preview shows 20 extra HP and a 5% movement speed penalty](assets/screenshots/character-stats.png)](assets/screenshots/character-stats.png) | [![Bone takes the gold crown with 96% of the run's damage, leaving 4% for Scythe](assets/screenshots/run-recap.png)](assets/screenshots/run-recap.png) |

## Feedback

When reporting a bug, include your game version, GigaBonk version, installation method and steps to reproduce it. Remove personal details from logs and screenshots before sharing them.

## Credits

GigaBonk is an unofficial community mod. The installer uses [Alagard](https://www.dafont.com/alagard.font) by Hewett Tsoi (Pix3M), bundled [unchanged](assets/fonts/Alagard.txt) under [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/).
