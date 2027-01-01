# GigaBonk development

Before in-game testing, turn off **Upload to Leaderboards** in MegaBonk’s settings. Leave it off whenever a mod loader is active.

## Run with CrossOver on macOS

Quit MegaBonk and double-click **Run GigaBonk.command** in this folder, or run `./dev.sh`. The local `.dev.env` holds the game directory and CrossOver bottle. On another Mac, copy `.dev.env.example` to `.dev.env` and edit the two values. Development requires the .NET 10 SDK. CrossOver launches the Windows executable with a per-process winhttp override. The script makes no persistent changes to your bottle settings.

The first deployment downloads the [Windows IL2CPP pack](https://thunderstore.io/c/megabonk/p/BepInEx/BepInExPack_IL2CPP/) over HTTPS if needed. Allow extra time for [BepInEx to generate interop files](https://docs.bepinex.dev/master/articles/user_guide/installation/unity_il2cpp.html). It may need internet access on first launch. For a local loader archive, set `BEPINEX_PACK` to the path of the official 6.0.794 Thunderstore ZIP. Keep the archive intact. Later runs build and deploy the plugin without reinstalling the loader.

| Command | Result |
| --- | --- |
| `./dev.sh check` | Validate the selected game without changing its files |
| `./dev.sh probe` | Verify that CrossOver passes the winhttp override into the selected bottle without starting the game |
| `./dev.sh build` | Compile the plugin into `dist/GigaBonk.dll` |
| `./dev.sh deploy` | Build and install without launching |
| `./dev.sh launch` | Start the existing installation in CrossOver |
| `./dev.sh logs` | Follow the BepInEx log |
| `./dev.sh setup` | Build the Windows setup executable with the current plugin embedded |
| `./dev.sh test` | Rebuild both binaries and run the integration and simulation checks |
| `./dev.sh release` | Run the tests and package the public beta under `dist/release/<version>/` using Python 3 |
| `python3 tests/workflow.py` | Exercise the launcher with a temporary game folder, simulated loader and stand-in Wine command |

## Development and verification

- `src/Core` contains the BepInEx host, a session-wide score guard and ten update modules plus a jump indicator that follows the character in `LateUpdate`. The overlays use a runtime uGUI canvas with TextMesh Pro to match MegaBonk. No scene assets are edited. The badge is restricted to the MainMenu scene. Preferences live in `BepInEx/config/dev.gigabonk.core.cfg`.
- `src/Installer` implements file validation, staging, rollback and removal for both `src/Setup` and `src/Dev`. Release metadata lives in `src/Shared` and `Directory.Build.props`.
- Before first launch, `build/refs` supplies minimal compile-only metadata for Unity, the game and any missing BepInEx assemblies. The DLL contains no replacement runtime assemblies. Tests link those definitions as test doubles. After the game generates `BepInEx/interop`, the build selects the actual installed assemblies. Run `./dev.sh setup` again after that first launch to produce a build against your installation.
- The installer can also be built on Windows from the repository root with `dotnet build src/Core -c Release` followed by `dotnet build src/Setup -c Release`. Pass `-p:GamePath="C:\path\to\Megabonk"` to the Core build for local interop. The executable is under `src/Setup/bin/Release/net472`.

### In-game verification

Open **Edit HUD**, move a panel, save and restart. Check that native chest, level-up, map and pause windows draw over the gameplay widgets. Check camera capture after saving and cancelling.

Pick up a damaging item and compare **Run total** and the recap with MegaBonk’s damage screen. Verify the names and icons, the pause behavior and that Tab cycles pages on a run with more than eight sources.

Highlight a character in the picker and compare the values to Unlocks. Check the bottom-center placement at your resolution, then switch to Follow cursor and check the corners of the screen. Confirm that selecting the map removes the box.

Try a stationary jump in Horizontal and Full 3D, then slide-jump and check the four-second peak. Confirm that the keyboard and speedometer fit around the native HUD on your resolution.

Check **F3 → Settings → Enemy outlines** with a dense swarm and a boss. Change the game’s attack warning color, turn the camera, and check occlusion behind terrain. Compare Thin, Bold and Off for readability and frame rate. Check overlapping enemies from several angles. Watch for a second border crossing the nearer model and confirm that hit flashes and native marks stay intact.

With extra jumps available, check that **F3 → Jumps** tracks each jump and resets on landing. Try the number display and below-feet position.

Check the BepInEx log for "Leaderboard score guard ready". Confirm that the badge, F3 menu and results screen report blocked uploads on consecutive runs. Check that Vanilla disables the other chest controls and changing chest settings leaves uploads blocked. The automated tests simulate all three submission callbacks without sending scores to Steam.

The migration consumes the legacy `General.Competitive` preference once. A value of `true` selects Vanilla. The score block is independent of chest settings and the HUD lifecycle. An incomplete guard must warn the player and disable chest changes.

Look for "Chest controls ready" in the BepInEx log. Compare the glow, icon cycling and music on common chests in Vanilla and Fast at 3×. Listen for a pitch change or audio continuing past the reveal. Then try Instant with a banish left. Check that the choice stays open. With Smart, check that the last banish works and the next chest collects once. Confirm that a legendary still plays its full animation and that closing F3 returns input to the chest.

Start a stage and look for "Timeline ready" in the log. Compare the nearest countdown with the spawn, pause briefly and check that the countdown stays still. The offline tests simulate the UI and loader. They cannot verify actual BepInEx loading, font choice, Game view composition or CrossOver behavior. Look for "GigaBonk 0.1.3 loaded" and "Main menu badge created" in the BepInEx log. Check that the top-right yellow title shimmers, disappears during a run and returns on the menu. Confirm that F3 opens the bar, settings survive a restart and closing restores cursor control. On a Mac, try Fn+F3 if Mission Control intercepts F3.

UI references include the Unity [RectTransform API](https://docs.unity3d.com/2023.2/Documentation/ScriptReference/RectTransform.html), the installed uGUI Canvas, Canvas Scaler, Basic Layout, Multi-Resolution, Event System, Input Modules, Graphic Raycaster and TextMesh Pro guides, and the BepInEx [IL2CPP plugin contract](https://github.com/BepInEx/BepInEx/blob/master/Runtimes/Unity/BepInEx.Unity.IL2CPP/BasePlugin.cs).
