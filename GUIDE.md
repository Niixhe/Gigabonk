# GigaBonk player guide

> **Before your first run, open MegaBonk’s Settings and turn off “Upload to Leaderboards”.** Keep it off whenever a mod loader is active, even if you only use the HUD. Mods are unofficial.
>
> **Still on v0.1.0?** Competitive mode can pass scores to the game. Turn uploads off now and update to v0.1.3.

Press **F3** to open or close GigaBonk. On a Mac, try **Fn+F3**. You can change the shortcut under **Settings**. Opening the menu does not pause a run.

[HUD editor](#hud-editor) · [Leaderboards](#leaderboards-and-upgrades) · [Outlines](#enemy-outlines) · [Damage](#damage-meter) · [Characters](#character-picker-stats) · [Speed](#speedometer-and-momentum-graph) · [Jumps](#air-jumps) · [Inputs](#input-display) · [Chests](#smart-fast-chests) · [Timeline](#event-timeline) · [Windows setup](#windows-setup)

## HUD editor

Open **F3 → Edit HUD** from the main menu or during a run. The run continues while editing. Drag the timeline, damage meter, keyboard or speedometer previews. The previews show sample data and reserve space for full lists. Panels marked **OFF** stay disabled when saved.

- Drag any corner square to resize a preview proportionally. The opposite corner stays fixed, and the toolbar shows the scale as you drag. Use **−** and **+** for 10% steps.
- Click a preview to select it, or click the widget name in the toolbar to cycle through overlapping panels.
- **Snap** shows alignment guides near the screen center, margins and neighboring panels. Turn it off for precise positioning. **Bar to bottom** moves the toolbar out of the way.
- **Save** applies the layout across runs and resolutions. **Cancel**, Escape and the menu key discard edits. **Reset all** returns to the current position presets at 100% scale when saved. It preserves feature toggles and opacity.
- Dragging the keyboard or speedometer separates them. Click **Custom** in the corresponding feature tab to restore automatic placement. Calcium’s Speed Demon panel travels with the speedometer.

Gameplay widgets use MegaBonk’s HUD layer beneath native windows and controls. The run recap stays on the results screen independently of your in-run layout.

## Leaderboards and upgrades

GigaBonk v0.1.3 blocks score submission, queueing and the final Steam upload for every run. You can still browse leaderboards. The main menu badge, F3 bar and results screen show the upload status.

GigaBonk leaves MegaBonk’s upload setting unchanged. If the score guard fails to load, GigaBonk disables chest changes and displays a warning. Check that **Upload to Leaderboards** is off in the game’s own settings before playing. This also protects against the plugin failing to load.

To update from v0.1.0, close the game and use the same installation method as before. Update in your mod manager, run the new installer and select **Repair GigaBonk**, or replace the manual installation’s plugin DLL. If you used Competitive, the update selects **Vanilla** for chests. Otherwise, your chest preferences stay the same. Your HUD layout carries over. Updating cannot remove scores already submitted.

## Enemy outlines

Open **F3 → Settings → Enemy outlines** to cycle through **Thin** (default), **Bold** and **Off**. Thin colors each model’s built-in toon border at its original width. Bold makes it 60% wider. Off restores the original material. Models without a toon border keep their usual appearance. Change the attack warning color in MegaBonk’s visual settings to change the outline color too. Walls hide the outline, and existing game highlights take priority.

## Damage meter

By default, the meter appears opposite the timeline after the first hit. **F3 → Damage** cycles between **Live DPS**, **Run total** and **Off**. Each row shows the source, its contribution and its percentage of the selected view. The top four sources appear by default. The rest count towards **Other**. You can show three to five sources, change scale and opacity, and toggle the run recap independently.

**Live DPS** divides damage in the last five seconds of game time by five, including during the opening seconds. **Peak DPS** keeps the highest sampled five-second average across the run. Pausing freezes the window. Switching views or hiding the meter preserves the peak. GigaBonk samples MegaBonk’s damage counters about five times per game second. Weapons, items and passives appear separately whenever the game credits them separately. Damage boosts folded into another source stay with that source.

On death or victory, the recap ranks all sources by total damage. A gold crown marks the top source. Press **Tab** to cycle through pages of eight entries. The recap hides when you open the game’s own stats or leaderboards.

## Character picker stats

Highlight a character before choosing a map to see the same stat names, values and bonuses as in Unlocks. GigaBonk creates a separate copy of the game's stats box and updates it when the selection changes. It hides the box for blacked-out characters.

**F3 → Settings → Character picker stats** cycles through Bottom center (default), Follow cursor and Off. Cursor mode flips to the other side near the screen edge. The stats box lets clicks pass through.

## Speedometer and momentum graph

**F3 → Speed** cycles between horizontal speed, full 3D speed and Off. The default horizontal reading measures movement across the map in game units per second (u/s). Jumping straight up or falling in place reads zero. Full 3D includes vertical movement. Both readings use the player's live velocity.

The graph scrolls left over four seconds of game time. Each column keeps the fastest frame in its interval so brief slide boosts remain visible. The newest column is gold. **4s PEAK** shows the highest speed in that window even with the graph hidden. Pausing freezes the history. Switching speed modes or changing stages resets it.

When playing **Calcium**, the panel beside the speedometer shows **Speed Demon** as a percentage of its current cap. It reads the passive directly, so taking damage can drop the percentage even at the same speed. The number shakes lightly from 90% and more strongly at full charge. Pausing stops the shake.

The meter starts below the keyboard display and follows its corner. Hiding the keyboard leaves the speedometer visible. In **F3 → Speed** you can also move it to the top or bottom center, turn off the graph, or adjust its size and opacity.

## Air jumps

**F3 → Jumps** shows how many extra jumps you have left in the air. Gold diamonds are available jumps, outlines are spent jumps, and the last jump pulses orange. The count follows the game’s air jump counter, so a free bounce does not spend a diamond.

**Airborne** is the default. The indicator appears above your head when you leave the ground with extra jumps, flashes on landing and fades out. Choose **Always** to see the count on the ground too, or **Off** to hide it. Switch between diamonds, a number or both, move it below your feet, and adjust scale and opacity. Ten or more slots use a compact number. The indicator follows the character, so its position is set here instead of in Edit HUD.

## Input display

**F3 → Inputs** toggles the keyboard display, cycles between four corners, changes scale and opacity, and optionally shows both mouse buttons. The display starts in the bottom left. Keycaps light up and depress with movement, slide, jump and interact. Primary keyboard bindings refresh once a second from the game's Rewired maps. Pausing or opening a window suppresses input highlights. No keystrokes are recorded.

## Smart Fast Chests

Turn off **Skip Chest Animation** in MegaBonk first. With the game's skip setting on, GigaBonk leaves the whole encounter to the game. Select **F3 → Chests** and click Mode to choose how the next chest opens.

| Mode | Reveal | Collection |
| --- | --- | --- |
| Vanilla | Original game timing | Original game controls, all GigaBonk chest options ignored |
| Fast (default) | Click Fast speed to cycle 2× through 5×, initially 3× | Manual |
| Instant | Requests a skip as soon as the game allows it | Manual, including banish |
| Smart | Same as Instant | Presses Take once if the game reports exactly zero banishes and Take is available. Missing counts leave the choice to you. |

**Keep legendary reveal** starts on and preserves the full legendary animation. **Banish protection** starts on and blocks banish inputs for 350 ms after the reveal. **Auto-open and pay** starts off. Enabling it presses the game's Open button when available, including on chests that cost in-game currency. Automatic actions wait while the F3 bar is open or the chest window lacks focus.

MegaBonk still rolls the item, charges the cost and handles the reward. Fast scales the lid, tier effects, glowing roll, icon changes and final pause together. At 3× a common roll takes about 0.5 seconds instead of 1.5, plus the lid, tier effects and final pause. The frame rate limits how fast the icons can change.

Fast shortens the selected buildup cue in memory with pitch-preserving overlap-add. The original audio stays on disk unchanged. If Unity denies sample access, the mod advances the playback position in steps at normal pitch. This fallback may sound choppy. Other music and game speed are unchanged. Closing a chest or leaving the scene restores the original settings and clip references.

## Event timeline

Start a normal stage. Up to five upcoming encounters move up the right side towards the gold marker. The top row is next. The final swarm appears at the bottom when it enters the list. Each timer counts down **until that event**, using the game's stage clock. The spacing is compressed for distant events so the labels stay apart. A skull means miniboss, a yellow creature means swarm and a ghost means final swarm. The countdown pulses in the final five seconds.

- **F3 → Timeline** cycles Full, Next only and Off. Click the other rows to switch sides, resize or adjust opacity. Settings persist across launches.
- The stage's active summoner provides the events. Miniboss counts include boss curses. Swarms with unknown or mixed enemies use a generic label.
- The final swarm deadline assumes the stage boss stays alive. Killing it early clears the rail. The timeline hides during crypt segments, on final boss maps, after game over and when the base HUD or events are disabled.
- There are no changes to spawn times or combat. This release uses English labels.

## Windows setup

Run `GigaBonkSetup.exe` with .NET Framework 4.7.2 or later. Select the folder containing `Megabonk.exe`. Setup checks Steam libraries and also accepts a directory as its first argument. Close the game before installing, repairing or removing files. Keep using your usual game launcher on Windows.

Setup embeds GigaBonk. It downloads a versioned BepInEx pack if necessary, checks the archive structure, native architecture and Doorstop target, and records hashes of written files in `BepInEx/GigaBonk.files`. The download relies on HTTPS and does not have an independently pinned digest. Setup reuses an existing recognizable BepInEx IL2CPP layout. It rejects unknown or conflicting loader layouts. Repair can replace GigaBonk and restore missing files from a loader it installed. It leaves existing loader files and custom settings in place.

Run setup again to uninstall. Both options move files to a dated `GigaBonk-backup-*` directory inside the selected game folder. Keep the backup until you are satisfied. It is outside the active loader's directories.

- **Detach** moves the plugin DLL and optionally its preferences. Other plugins and BepInEx stay active.
- **Full removal** shows the affected folders and plugin DLLs before confirmation. It moves the entire local BepInEx and dotnet directories, winhttp.dll, doorstop_config.ini and .doorstop_version when present. This includes pre-existing BepInEx mods, patches, runtime files and settings. Check the list before proceeding. External mod manager profiles, unrelated loaders and game saves are outside its scope.

For mod manager installations, remove GigaBonk in the same profile. For manual installations, remove only `BepInEx/plugins/GigaBonk`.

### CrossOver and Wine

Use the same bottle for Setup and MegaBonk. Close the game, choose **Install GigaBonk** or **Repair GigaBonk**, then **Launch MegaBonk**. Leave Setup open until you see **GigaBonk loaded**. Setup checks for a fresh plugin startup line in `BepInEx/LogOutput.log`. The first launch can take several minutes.

If Setup shows **Launch unconfirmed**, check the date on the log. A fresh log with errors can help identify a plugin problem. If the log is missing or old, confirm disk logging is enabled and check Wine’s settings for the bottle.

Setup configures `winhttp` for `Megabonk.exe` using **Native then Builtin**. Existing custom overrides are preserved. To check this manually, open Wine Configuration in the game’s bottle, select or add `Megabonk.exe` under Applications, then check `winhttp` under Libraries. See the [BepInEx Wine guide](https://docs.bepinex.dev/articles/advanced/proton_wine.html).

Detaching GigaBonk keeps BepInEx active. Full removal clears the override only when Setup created it for that game folder and it still has the original value.
