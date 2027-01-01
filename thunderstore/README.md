# GigaBonk

See what's carrying your build, when the next swarm hits and how fast you're moving. Press **F3** to customize the HUD.

> **Before your first run, open MegaBonk’s Settings and turn off “Upload to Leaderboards”.** Keep it off whenever a mod loader is active, even if you only use the HUD. Mods are unofficial.
>
> **Still on v0.1.0?** Competitive mode can pass scores to the game. Turn uploads off now and update to v0.1.2.

GigaBonk v0.1.2 blocks score uploads on every run. You can still browse the leaderboards. The mod leaves MegaBonk’s upload setting unchanged.

Choose **F3 → Chests → Vanilla** for the original chest behavior. If you used Competitive in v0.1.0, the update selects Vanilla for you.

## Features

- **Enemy outlines** — Highlight visible enemies in the game’s attack warning color. Choose Thin, Bold or Off under **F3 → Settings**.
- **Air jumps** — Track remaining jumps above your character. Choose diamonds, a number or both under **F3 → Jumps**.
- **Damage meter** — Compare five-second DPS with total damage, track your peak and see each source's share. A gold crown marks the winner on the run recap. Press **Tab** for more pages.
- **Event timeline** — Count down to minibosses, swarms and the final swarm. Show the next five events or just the next one.
- **Character stats** — See bonuses from Unlocks while choosing a character. Dock the panel at the bottom or have it follow the cursor.
- **Speedometer** — Track horizontal or 3D speed with a four-second graph and peak. Calcium gets a Speed Demon indicator that shakes near full charge.
- **Input display** — Show your movement, slide, jump and interact keys, plus optional mouse buttons.
- **HUD editor** — Drag widgets, resize them from the corners and snap them into alignment. Click **Save** to keep your layout. The editor does not pause a run.
- **Faster chests** — Choose Vanilla, Fast (2× to 5×), Instant or Smart. Smart takes the item when you have no banishes left. Legendary reveals stay on by default.

## Install

For the Windows x64 IL2CPP edition of MegaBonk, install GigaBonk through your mod manager and launch the modded profile. For manual installation, set up [BepInEx IL2CPP 6.0.794](https://thunderstore.io/c/megabonk/p/BepInEx/BepInExPack_IL2CPP/) and merge the ZIP's `BepInEx` folder into the directory containing `Megabonk.exe`. Choose one method to avoid duplicate installations.

The first launch can take a few minutes. Look for the yellow **GigaBonk** badge on the main menu.

## Troubleshooting

- **Chests still use the game's timing?** Turn off **Skip Chest Animation** in MegaBonk and select Fast, Instant or Smart under **F3 → Chests**.
- **No badge?** Check your active profile's `BepInEx/LogOutput.log` for GigaBonk. If you see a score protection warning, keep **Upload to Leaderboards** off in MegaBonk. Chest changes are disabled and GigaBonk may be unable to block uploads.
- **Removing the mod?** Disable it in your mod manager, or remove only `BepInEx/plugins/GigaBonk` for a manual installation. Preferences are in `BepInEx/config/dev.gigabonk.core.cfg`.

Unofficial community mod. The standalone installer uses [Alagard](https://www.dafont.com/alagard.font) by Hewett Tsoi (Pix3M), [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/).
