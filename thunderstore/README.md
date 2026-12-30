# GigaBonk

See what's carrying your build, when the next swarm hits and how fast you're moving. Press **F3** to customize the HUD and choose your mode.

**Casual is the default and blocks leaderboard submissions.** For MegaBonk's normal eligibility checks, switch to **Competitive before starting a fresh run**. Competitive keeps the HUD and disables chest changes. Entering Casual at any point blocks submissions for the rest of that run. Modded scores may still be ineligible.

## Features

- **Damage meter** — Compare five-second DPS with total damage, track your peak and see each source's share. A gold crown marks the winner on the run recap. Press **Tab** for more pages.
- **Event timeline** — Count down to minibosses, swarms and the final swarm. Show the next five events or just the next one.
- **Character stats** — See bonuses from Unlocks while choosing a character. Dock the panel at the bottom or have it follow the cursor.
- **Speedometer** — Track horizontal or 3D speed with a four-second graph and peak. Calcium gets a Speed Demon indicator that shakes near full charge.
- **Input display** — Show your movement, slide, jump and interact keys, plus optional mouse buttons.
- **HUD editor** — Drag widgets, resize them from the corners and snap them into alignment. Click **Save** to keep your layout. The editor does not pause a run.
- **Faster chests** — In Casual, choose Vanilla, Fast (2× to 5×), Instant or Smart. Smart takes the item when you have no banishes left. Legendary reveals stay on by default.

## Install

For the Windows x64 IL2CPP edition of MegaBonk, install GigaBonk through your mod manager and launch the modded profile. For manual installation, set up [BepInEx IL2CPP 6.0.794](https://thunderstore.io/c/megabonk/p/BepInEx/BepInExPack_IL2CPP/) and merge the ZIP's `BepInEx` folder into the directory containing `Megabonk.exe`. Choose one method to avoid duplicate installations.

The first launch can take a few minutes. Look for the yellow **GigaBonk** badge on the main menu.

## Troubleshooting

- **Chests still use the game's timing?** Turn off **Skip Chest Animation** in MegaBonk and check that GigaBonk is in Casual mode.
- **No badge?** Check your active profile's `BepInEx/LogOutput.log` for GigaBonk. If the score guard fails to load, Casual features are disabled and score blocking cannot be guaranteed.
- **Removing the mod?** Disable it in your mod manager, or remove only `BepInEx/plugins/GigaBonk` for a manual installation. Preferences are in `BepInEx/config/dev.gigabonk.core.cfg`.

Unofficial community mod. The standalone installer uses [Alagard](https://www.dafont.com/alagard.font) by Hewett Tsoi (Pix3M), [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/).
