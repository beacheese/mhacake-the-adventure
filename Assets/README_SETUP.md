# MhaCake The Adventure: Setup Guide

Unity **6000.6.10f1**, Universal 2D (URP). Code namespace `CakeDog`, menus under `Tools > Cake Dog`.
Edit code in VS Code (set it in Unity under Edit > Preferences > External Tools).

## What to run

After every pull or art change, run **Tools > Cake Dog > Build All**. It is safe to re-run.

| Step | What it does |
|---|---|
| Project setup | Product Name "MhaCake The Adventure", 1280x720 window, project folders, imports TextMeshPro essentials |
| Layers | Creates Player, Enemy, Ground, OneWay, Hazard, Climbable, PlayerAttack, EnemyAttack, Pickup |
| Placeholder art | Draws a placeholder PNG for every animation that has no file yet. Never overwrites existing PNGs |
| Sprite import | PPU 16, Point filter, no compression, slices each strip into square frames |
| Animators | One clip per strip, one controller per character (states only, no transitions) |
| Asset catalog | Finds audio clips and animator controllers for runtime code |
| Scenes | Builds the animation preview scene; keeps Build Settings in sync once game scenes exist |

The individual steps are under `Tools > Cake Dog > Steps`.

## Sprite rules

- Strips live in `Assets/Art/Sprites/<Character>/` and are named `<id>_<animation>.png`, for example `brownie_idle.png`.
- A strip is a horizontal row of **square** frames. Frame size = the PNG's height (16 for most characters, 32 for the bears, King Cheddar and Uncle Scoop).
- Characters pivot at the bottom centre. Files in `Sprites/Objects` pivot at the centre.
- Brownie's animations: `idle, walk, jump, fall, dash, attack, attack_down, shoot, heal, hurt, die, climb, yay, rest`.
- To replace a placeholder: drop real art over the PNG with the **same name and the same frame count**, then run Build All. No code changes.
- Frame counts, frame rates and looping are listed in `Assets/Editor/ArtCatalog.cs`. If you change a frame count, the animation updates on the next Build All.

## Audio names

Put audio under `Assets/Audio` (`Ambient`, `Music`, `SFX`). The **file name is the key** and must be unique. Run Build All after adding files.

- Ambient: `ambient_menu`, `ambient_level1`, `ambient_level2`, `ambient_level3`, `ambient_saferoom`
- Music: `music_menu`, `music_level1`, `music_level2`, `music_level3`, `music_fight`, `music_boss`, `music_win`, `music_defeat`
- Sound effects: names such as `punch`, `jump`, `hurt` (the full hook list is in the spec, section 11)

Missing clips are skipped silently. Add every third-party file to `Resources/Data/credits.json`.

## Milestone 1a: how to test

1. Open the project and wait for scripts to compile. The Console must show no errors.
2. Run **Tools > Cake Dog > Build All**. The Console should end with "Build All finished." The first run also imports TextMeshPro essentials.
3. Run **Tools > Cake Dog > Open Animation Preview**, set the Game view to 1280x720, and press Play.
4. Check the preview scene:

| Key | Expected |
|---|---|
| Left / Right (or A / D) | Steps through Brownie's 14 animations; the name shows at the bottom |
| Up / Down (or W / S) | Switches to the other characters and objects |
| Z | Toggles 1x and 4x zoom |
| T | Toggles "player control"; the timer in the F3 overlay counts only while ON |
| B | Screen fades to black and back; the timer stops during the fade |
| F3 | Shows play time, whether it is counting, FPS and the scene name |

5. Also check: Edit > Project Settings > Tags and Layers shows the nine game layers, and `Assets/Art/Sprites/Brownie` contains 14 PNGs.
6. Run Build All a second time. It should finish with no changes and no errors.

## Managers

`GameState`, `GameTimer`, `SceneFlow`, `AudioManager` and the F3 overlay are created automatically on one persistent `[Managers]` object before any scene loads, so pressing Play in any scene works. Input is defined in code in `GameInput` (the key table is in the spec, section 2).

## Milestone status

- **1a Tooling: done, waiting for your test.**
- 1b Movement: not started.
