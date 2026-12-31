# Beat Coach for Rhythm Doctor

[简体中文](README.md) · [Download the latest release](https://github.com/X-unable/Rhythm-Doctor-BeatCoach/releases/latest)

An unofficial practice mod for the Windows x64 Unity Mono build of Rhythm Doctor. See when to press and release, rewind a missed beat, or loop a difficult passage.

> **Practicing without a rank?** Before you play, open **Settings → Beat Coach → Score saving** and choose **Practice only**. The default, **Normal**, lets the game record assisted runs, including Autoplay.

## Install

**Most players should download the archive ending in `Full-win-x64.zip`.** Choose one package under Assets on the [Releases page](https://github.com/X-unable/Rhythm-Doctor-BeatCoach/releases/latest). The automatically generated Source code archives are for developers.

1. Close the game. In your Steam library, right-click Rhythm Doctor and select **Manage → Browse local files**. Locate `Rhythm Doctor.exe`.
2. Follow the instructions below. The `BepInEx` folder should sit next to the executable, with no extra folder between them.
3. Launch the game through Steam. Look for the **Beat Coach** tab with the heartbeat icon in the main menu or pause menu settings.

| Package | Instructions |
| --- | --- |
| **Full-win-x64** · First install | Extract everything into the game folder. Includes BepInEx 5.4.23.6 and HarmonyX. If you already have `winhttp.dll` or `doorstop_config.ini`, identify your existing loader before overwriting anything. |
| **Plugin** · Compatible BepInEx 5 already installed | Merge the archive's `BepInEx` folder into the game folder. For updates, replace just the old `BeatCoach.dll`. You do not need the full package. |

Keep one copy of `BepInEx/plugins/BeatCoach/BeatCoach.dll`. If you previously installed a build that patched the game files directly, restore the original `Assembly-CSharp.dll` and move the old `Rhythm Doctor_Data/Managed/Coach.dll` out of the game folder first.

### BepInEx 5

[BepInEx](https://github.com/BepInEx/BepInEx) is the plugin framework that loads Beat Coach from `BepInEx/plugins` when the game starts. Beat Coach then uses HarmonyX to patch the game at runtime, leaving the original game DLLs intact.

**The full package already includes BepInEx.** If you prefer to install the framework yourself and use the plugin-only package, follow these steps.

1. Open the [official BepInEx 5.4.23.6 release](https://github.com/BepInEx/BepInEx/releases/tag/v5.4.23.6) and download `BepInEx_win_x64_5.4.23.6.zip` under Assets. This is the Windows x64 build bundled with Beat Coach.
2. Follow the [official BepInEx 5 installation guide](https://docs.bepinex.dev/articles/user_guide/installation/index.html). Extract the archive's contents next to `Rhythm Doctor.exe`, launch the game once, then exit.
3. Check that `BepInEx/config/BepInEx.cfg` was created, then install the **Plugin** package as described above. Launch the game again and search `BepInEx/LogOutput.log` for `Beat Coach` to check whether the plugin loaded.

## Practice a passage

<img align="right" width="100" src="assets/stranger.gif" alt="The Stranger's animated pixel portrait">

The Stranger calls once per save the first time you enter story level select after installing the mod. This includes existing saves. Watching or skipping the call stops it from playing automatically again. Press Space to continue or Esc to skip. To replay the call on the story level select screen, wait for dialogue to finish, close any menus and press **Home** on its own. Rebinding the practice panel does not change this shortcut.

To practice bars 8 through 11, press **F5** during bar 8 and **F6** during bar 11. Press **F7** to loop those four bars. Press it again to continue the song. Missed the start? Open the practice panel with **F2** to fine-tune the range.

Press when the dot meets the white **NOW** line. **TAP** means a short press, **HOLD** means keep the button down, and **UP** means release. An **≈** next to progress indicates an estimate based on the audio track.

### Default controls

| Key | Action |
| --- | --- |
| Home | Replay the tutorial at story level select (fixed key) |
| F1 | Toggle Autoplay. Start the level and advance dialogue yourself |
| F2 | Open or close the practice panel |
| F3 | Restart from the beginning after using assistance |
| F4 | Jump to A |
| F5 / F6 | Mark the current bar as the first / last bar of the loop |
| F7 | Start or stop looping |
| F9 / F10 | Toggle the overlay / move it between the top and bottom |
| PgUp / PgDn | Rewind / fast-forward by two bars by default |
| `[` / `]` and `,` / `.` | Adjust the start and end in the practice panel |

Rebind shortcuts under **Settings → Beat Coach → Coach keys**. Preferences and bindings are saved in `BeatCoach.ini` in the game folder.

### Score saving

| Mode | What happens |
| --- | --- |
| Normal (default) | The game applies its usual scoring rules, including after Autoplay, seeking or looping |
| Automatic | Showing hints or progress, opening the panel, setting markers, receiving automatic input, seeking or looping triggers **NO RANK** for that run. Turning assistance off does not clear the flag. Restart to reset it |
| Practice only | Skip ranking even when you play entirely by hand |

For a ranked run in Automatic mode, hide the overlay and disable Autoplay before playing. Skipping a rank does not necessarily prevent Steam achievements or other progress updates.

## Compatibility and removal

- Works with official and custom levels that use standard hit detection. Scripted mechanics, branching, track changes and editor playtests can affect timing, seeking and Autoplay. Rewind is limited to positions already recorded on the current audio track.
- If the tab is missing, search `BepInEx/LogOutput.log` for `Beat Coach`. Game updates can change the methods the plugin patches.
- To uninstall, close the game and move `BepInEx/plugins/BeatCoach` out of the game folder. Keep `BeatCoach.ini` to preserve preferences. Other plugins may still need BepInEx.

## Build from source

Requires Windows, PowerShell, the .NET Framework 4.x compiler and a local game installation. Run this in the repository root with your own game path.

```powershell
.\build.ps1 -Game 'D:\Steam\steamapps\common\Rhythm Doctor' -Package
```

`-Package` fetches and verifies pinned dependencies, checks patch targets offline and creates both archives in `dist/`. Omit it to build just the plugin against an existing BepInEx 5 installation. The build does not start or modify the game.

This project is independent of the game's developers and includes no game binaries. See [ThirdParty](ThirdParty/) for bundled dependencies, licenses and sources.
