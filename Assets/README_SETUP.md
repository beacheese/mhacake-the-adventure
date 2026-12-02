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
| Tiles | Draws 16x16 placeholder tile images (missing files only) and one Tile asset per image in `Assets/Art/Tiles` |
| Animators | One clip per strip, one controller per character (states only, no transitions) |
| Asset catalog | Finds audio clips, animator controllers and tiles for runtime code |
| Scenes | Builds the AnimPreview and TestRoom development scenes; keeps Build Settings in sync once game scenes exist |
| Font metadata | Upgrades old font importer metadata (removes the TextMesh Pro `LiberationSans.ttf` warning) |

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

## Milestone 1b: how to test

1. Wait for scripts to compile (no Console errors), then run **Tools > Cake Dog > Build All** again. It creates the tiles and the TestRoom scene, and the `LiberationSans.ttf` warning should be gone.
2. Run **Tools > Cake Dog > Open Test Room**, set the Game view to 1280x720, and press Play.
3. Controls (from the spec, section 2):

| Key | Action |
|---|---|
| A / D or Left / Right | Walk (90 px/s) |
| Space | Jump (about 3.25 tiles). Press Space again in the air for a double jump (about 2.6 tiles more) |
| L or Shift | Dash: about 2.5 tiles in 0.15 s, invincible, 0.6 s cooldown, one air dash per jump |
| W / S or Up / Down | Grab a ladder and climb (60 px/s). Space lets go with a small jump |
| S or Down (tap) | On a pink platform: drop straight through it. On solid ground nothing happens; at a ladder top it climbs down instead |
| F3 | Debug overlay (timer should count while Brownie is alive) |

4. What to check in the test room (a 64 x 24 tile map, `Resources/Data/levels/testroom.txt`):

| Area | Check |
|---|---|
| Start, left | Walk, jump, turn around; the sprite flips |
| Stairs of 1, 2 and 3 tiles | Jumps clear all three |
| Zig-zag of one-way platforms (3 tiles apart, the first 3 tiles above the floor) | Jump up through them from below and land on top. Tap S on one to drop to the platform or floor below. Only the 3-pixel pink strip is solid. Coming down with his feet just inside the strip lifts Brownie onto it. Standing on a platform he must not flicker or sink Jump, dash into a platform at half height, then let go of every key: Brownie lands on top or falls past, never blinks |
| Pit under the top platform, and a 3-wide pit near the tower | Jump or dash across. Falling in respawns at the start |
| Ladder under the long platform | Walk to its foot and press Up. At the top Brownie steps onto the platform. Standing on the platform and pressing Down climbs back down. Space lets go |
| 3-tile wall | Jump over it |
| Tower ladder, right | Climb to the tower top and walk across it |
| Dash | Works on the ground and once in the air; a second air dash needs a landing; spamming L does not beat the 0.6 s cooldown |
| Jump feel | Every jump is the same height; holding Space changes nothing. A second press in the air double jumps, a third does nothing until you land or grab a ladder. Walking off a ledge still allows the double jump. A jump pressed just before landing still happens. A jump just after walking off a ledge still works as a normal jump |
| Camera | Follows with a small look-ahead, never shows outside the map, no shimmering sprites |

Please report anything that feels off with the value you would change; speeds, jump height, gravity, coyote time and dash values are all in `Assets/Resources/Data/tuning.json` (pixel units, no recompile needed, stop and press Play again).

## Level map rule: ladders

Every ladder (`H` column) must have a pink platform (`=`) directly above its top tile. The ladder then reaches up through that platform, and climbing to the top puts Brownie on it. A ladder with nothing above it cannot be climbed off at the top: Brownie pops off and drops back down.

## Managers

`GameState`, `GameTimer`, `SceneFlow`, `AudioManager` and the F3 overlay are created automatically on one persistent `[Managers]` object before any scene loads, so pressing Play in any scene works. Input is defined in code in `GameInput` (the key table is in the spec, section 2).

## Milestone 2: how to test (combat core)

1. Wait for scripts to compile with no Console errors, then run **Tools > Cake Dog > Build All**. It now also creates `Assets/Scenes/DefeatScreen.unity` and puts it and the TestRoom in Build Settings (the TestRoom stays there until Milestone 8 so Retry can reload it).
2. Open the test room (**Tools > Cake Dog > Open Test Room**) and press Play. Controls added:

| Key | Action |
|---|---|
| J or left click | Punch. 2-hit combo, then a 0.3 s recovery. Each hit that connects gives +1 sugar and nudges Brownie back about 3 px |
| J in the air above an enemy | Pogo punch, no Down needed: with an enemy up to 2 tiles below, J punches downward. A hit bounces Brownie (80% of a jump) and gives back both the double jump and the air dash (the dash cooldown still applies); press J again on the way down to chain pogos. Holding S/Down + J still forces a pogo |
| K or right click | Bark wave, costs 3 sugar, 2 damage |
| R | Medicine: 0.8 s, +1 heart, uses one flask (the only heal outside campfires). Brownie can keep walking slowly and do a low jump (about half height) while drinking, but not double jump. A hit cancels it and the flask is lost |
| E | At a lit campfire: rest. Also confirms in menus |

3. What to check in the test room (new things on the map):

| Thing | Check |
|---|---|
| Tan block (training dummy, `d`) | Punch it: it flashes, shows `-1`, drops 2 crumbs when it dies. Mashing J must not hit faster than the combo allows. Pogo it from above. Bark it (needs sugar from punching first) |
| Red block (spiky dummy, `z`) | Touching it costs 1 heart, knocks you back and gives 1 s of flicker. Dash through it: no damage. At 0 hearts Brownie dies and, after about 1.4 s, the Defeat Screen appears |
| Candles (`C`, one near the start, one on top of the tower) | Walk up to an unlit one: "CANDLE LIT", Brownie plays yay, hearts and flasks refill, and it becomes your respawn point. Press E next to a lit one: Brownie rests, the screen dims, a Stand up menu opens (W/S choose, E confirm; A/D or Space also stand up). Travel is greyed out until Milestone 6 |
| Resting | Hearts and medicine refill, the dummies come back. Sugar and collected pickups stay as they are |
| `$` crumbs, `*` golden cherry, `m` medicine | Walk into them. Medicine only refills a flask, so with full flasks it stays on the ground |
| Defeat Screen | Retry: back in the test room, resting at the last candle with full hearts, crumbs and pickups as they were at that rest. With no candle lit yet, Retry restarts the room at the start. Main Menu is greyed out until Milestone 6 |
| HUD | Hearts, sugar (cells grouped in threes), medicine, crumbs and cherries. Not enough sugar blinks the bar and shows a message |

The dummies never stop you resting (they are test objects). Real enemies will. All combat numbers are in the `combat` block of `tuning.json`.

New map characters this milestone: `C` campfire, `$` crumb, `*` golden cherry, `m` medicine, plus the test-only `d` and `z`. Campfires are named from `campfires.json` in order from the left side of the map.

## Milestone status

- 1a Tooling: done and tested.
- 1b Movement: done and tested.
- 2 Combat core: done and playtested.
- **3 Enemies + Level 1: next.**
