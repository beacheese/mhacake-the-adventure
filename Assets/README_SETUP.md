# MhaCake The Adventure: Setup Guide

Unity **6000.6.10f1**, Universal 2D (URP). Code namespace `CakeDog`, menus under `Tools > Cake Dog`.
Edit code in VS Code (set it in Unity under Edit > Preferences > External Tools).

## What to run

After every pull or art change, run **Tools > Cake Dog > Build All**. It is safe to re-run.

- **It skips steps whose files didn't change** since the last Build All (art, prefabs, data, scenes it writes, and all code: a code change re-runs everything). The Console line at the end says which steps ran and which were skipped, and how long it took. The memory of what was built is in `Library/CakeDog/BuildAllCache.txt`, on this computer only.
- **Tools > Cake Dog > Build All (Full Rebuild)** ignores that memory and runs every step.
- **Tools > Cake Dog > Bake Test Room Only** re-bakes `TestRoom.unity` from `testroom.txt` without the other steps (after editing the map, `campfires.json` or `signs.json`).
- If the test room (or the animation preview or Defeat Screen) was the open scene, it is opened again from disk at the end, so you never look at the old version.

| Step | What it does |
|---|---|
| Project setup | Product Name "MhaCake The Adventure", 1280x720 window, project folders, imports TextMeshPro essentials |
| Layers | Creates Player, Enemy, Ground, OneWay, Hazard, Climbable, PlayerAttack, EnemyAttack, Pickup |
| Placeholder art | Draws a placeholder PNG for every character animation that has no file yet (128 px frames, 256 for the big characters). Never overwrites real art; only redraws old 16/32 px pixel placeholders |
| Character frames | Builds `Art/Sprites/<Character>/<id>_<anim>.png` from the drawn frames in `Assets/ArtSource/<Character>/<anim>/` (Creampup, SoldierSnail) and `Art/Items/<name>.png` from `Assets/ArtSource/Items/<name>.png` (see "Drawn character frames" below). Animations without a source folder keep their placeholder |
| Sprite import | Import settings by folder for everything in `Assets/Art` (see "HD art" below) |
| Tiles | Builds the tile assets from the HD tile sheets into `Assets/Art/Tiles/Generated` (ground rule tiles, slopes, feet, wafer platforms, ladder, rope, spikes, river) |
| Tile palette | Builds the "CakeDog Tiles" palette (Window > 2D > Tile Palette) with every tile |
| Animators | One clip per strip, one controller per character (states only, no transitions) |
| Prefabs | Builds the prefabs in `Assets/Prefabs`: player start, camera bounds, campfire, sign, pickups, enemies (rat guard included), jelly pad, melting platform, hanging rope, Meadow deco, parallax backgrounds |
| Asset catalog | Finds audio clips, animator controllers, tiles, prefabs and art sprites for runtime code |
| Scenes | Builds the AnimPreview scene and **bakes the TestRoom scene from `testroom.txt`** (overwritten every run; it is a dev scene); builds the Defeat Screen; keeps Build Settings in sync. Outdoor, CastleHall and BossRoom will never be overwritten |
| Font metadata | Upgrades old font importer metadata (removes the TextMesh Pro `LiberationSans.ttf` warning) |

The individual steps are under `Tools > Cake Dog > Steps`.

## The test room is a baked scene

- `Assets/Scenes/Dev/TestRoom.unity` holds the whole room: painted tilemaps (Solid, OneWay, Ladder), linked prefab instances (campfires, sign, pickups, enemies, dummies under `Entities`; deco under `Deco`), two zones (`Zone_meadow`, `Zone_approach`) with their backgrounds `BG_Meadow` and `BG_Approach` (the Meadow one shows in the editor), a `PlayerStart` prefab (Creampup standing at the start, an editor-only picture deleted as soon as Play starts, plus an orange "Creampup start" box in the Scene view) and a `CameraBounds` prefab (blue rectangle). **Level content only:** no camera, Creampup, HUD or EventSystem are saved; Play makes them. Open the scene and the room is all there in the Scene view, no Play needed (the Game view shows "no camera" until Play).
- **Build All re-bakes it from `Resources/Data/levels/testroom.txt` every time.** Change the room by editing the text, not the scene: hand edits to TestRoom.unity are lost on the next Build All. (Outdoor, CastleHall and BossRoom work the other way round: baked once, then edited by hand, never overwritten.)
- On Play, the scene's `LevelBootstrap` reads what is in the scene, exactly as the real levels will: it finds the tilemaps by layer, builds the one-way strips and ladder climb zones from the painted tiles, takes the level size (and so the pit-fall height) from the tiles, takes the camera limits from `CameraBounds`, then creates the camera (with its follow), Creampup at the `PlayerStart`, the HUD and the EventSystem. It never makes a second copy of any of them, and one frame later it logs a check line: "LevelBootstrap check: 1 Creampup(s), 1 camera(s), 1 audio listener(s), camera follows Creampup: yes" (an error line if anything is off). No ASCII is read at runtime.
- Campfire names come from `campfires.json` and sign texts from `signs.json` at bake time (they are saved on each instance). Run Build All after changing them.

## HD art (spec §2a, details in `Docs/Art/`)

The art is soft pastel HD low-poly: **128 px = 1 tile** (PPU 128), Bilinear filter, no compression, no mip maps, Clamp. The camera is a plain orthographic camera (size 5.625, 20 tiles across); there is no Pixel Perfect Camera. Gameplay numbers stay in game pixels (16 per tile).

| Folder | Import (applied by Build All) |
|---|---|
| `Art/Sprites/<Character>/` | Character strips (placeholders until drawn), square frames, bottom-centre pivot; `Sprites/Objects` centre pivot |
| `Art/Tiles/` | Sheets of 128x128 cells with the 4 px gutter (Offset 4, Padding 8), slices `<file>_0, _1, ...` |
| `Art/Objects/` | Campfire, sign, gate, doors, cart, prompts. Strips are sliced with the gutter; pivots from `OBJECTS.md` |
| `Art/Deco/` | Single sprites, bottom-centre pivot |
| `Art/Items/`, `Art/UI/` | Single sprites, centre pivot |
| `Art/Backgrounds/*_hd.png` | PPU 64, Full Rect (only the `_hd` files are used) |

Sorting orders (one table for the whole game, `Scripts/Core/SortOrder.cs`): backgrounds −100…−60, back deco −10, doors −8, campfire glow −6, props −5, wafer platforms −1, tilemaps and ladders 0, pickup glow +1, pickups +2, Creampup and enemies +3, projectiles +4, foreground grass +5, effects +8, world prompts +20.

## Sprite rules

- Strips live in `Assets/Art/Sprites/<Character>/` and are named `<id>_<animation>.png`, for example `creampup_idle.png`.
- A strip is a horizontal row of **square** frames. Frame size = the PNG's height, read per strip (placeholders: 128 for most characters, 256 for the bears, King Cheddar and Uncle Scoop; drawn Creampup strips can be bigger per animation, see below). Creampup's drawn frames go through the frame importer below instead.
- Characters pivot at the bottom centre. Files in `Sprites/Objects` pivot at the centre.
- Creampup's animations: `idle, walk, jump, fall, dash, attack, attack_down, shoot, heal, hurt, die, climb, yay, rest`.
- To replace a placeholder: drop real art over the PNG with the **same name and the same frame count**, then run Build All. No code changes.
- Frame counts, frame rates and looping are listed in `Assets/Editor/ArtCatalog.cs`. If you change a frame count, the animation updates on the next Build All.

## Drawn character frames (`Assets/ArtSource`)

Creampup's real art is drawn as single square frames, not strips: 512x512, or a larger canvas (for example 768x768) for an animation that needs room, enlarged with a **bottom-centre anchor** and the character kept at the same scale. Every frame of one animation uses the same canvas. Put them in one folder per animation:

```
Assets/ArtSource/Creampup/idle/Idle01.png, Idle02.png, ...
Assets/ArtSource/Creampup/walk/Walk01.png, ...
```

- The folder name is the animation name from the list above (any case); `.png` and `.PNG` both work. Frames play in the order of the number at the end of the file name.
- Build All (step "Character frames", also under `Tools > Cake Dog > Steps`) moves every frame down by the baseline offset so the feet touch the bottom edge (29 px for Creampup, the same on any canvas), scales it down 4x (512 -> 128 px frames, 768 -> 192 px) (premultiplied alpha, edge colour bled into the transparent pixels) and writes `Art/Sprites/Creampup/creampup_<anim>.png`, **overwriting** that strip. The import and animator steps then pick it up. Don't edit those strips by hand: change the source frames instead.
- Animations without a source folder keep their placeholder. A strip is only rewritten when its pixels change.
- The baseline offset is set per character in `Assets/Editor/CharacterFrameImporter.cs` (`Sources`). Creampup 29, Soldier Snail 51. A character drawn facing left gets `flipX = true` there (the snail does): the game's strips face right. The Console warns when a frame loses more than one output pixel of visible art below the baseline.
- Frame size is per animation. The strip stays PPU 128 with a bottom-centre pivot, so a 192 px frame is just more room around the same-size Creampup; the sprite import step slices each strip by its own height and the animator uses those slices (one controller can mix 128 and 192 px clips).
- **Single item images:** `Assets/ArtSource/Items/<name>.png` (drawn at 512 px) becomes `Art/Items/<name>.png` at 1/4 size (128 px = 1 tile), with the same filter and edge bleed and no shift. `bullet.png` is the bark shot and `medicine.png` the medicine pickup and HUD flask.
- **Stand-ins until the art is drawn** (`ArtCatalog.StandIns`): while `ArtSource/Creampup/attack_down/` or `rest/` is missing, the Animators step builds a stand-in from frames he already has instead of the placeholder: the pogo (`attack_down_standin`) is attack frames 3-6 at 16 fps, drawn tilted 45° down toward the way he faces; the rest (`rest_standin`, then `rest_standin_loop`) is the whole heal clip once when he sits, then heal frames 4-5 at 2 fps until he gets up. Drop the real frames into `ArtSource/Creampup/attack_down/` or `rest/` and run Build All: the real strip is imported, the stand-in states and clips are removed, and the real clip plays upright. More stand-ins can be added to that list (frames, fps, loop); a `<anim>_loop` state always plays after `<anim>` has run once.
- `ArtSource` is editor input only; nothing in it is used at runtime.

## Audio names

Put audio under `Assets/Audio` (`Ambient`, `Music`, `SFX`). The **file name is the key** and must be unique. Run Build All after adding files.

- Ambient: `ambient_menu`, `ambient_meadow`, `ambient_cave`, `ambient_approach`, `ambient_castle_hall`, `ambient_boss` (each zone names its loop)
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
| Left / Right (or A / D) | Steps through Creampup's 14 animations; the name shows at the bottom |
| Up / Down (or W / S) | Switches to the other characters and objects |
| Z | Toggles 1x and 4x zoom |
| T | Toggles "player control"; the timer in the F3 overlay counts only while ON |
| B | Screen fades to black and back; the timer stops during the fade |
| F3 | Shows play time, whether it is counting, FPS and the scene name |

5. Also check: Edit > Project Settings > Tags and Layers shows the nine game layers, and `Assets/Art/Sprites/Creampup` contains 14 PNGs.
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
| F3 | Debug overlay (timer should count while Creampup is alive) |

4. What to check in the test room (a 64 x 24 tile map, `Resources/Data/levels/testroom.txt`):

| Area | Check |
|---|---|
| Start, left | Walk, jump, turn around; the sprite flips |
| Stairs of 1, 2 and 3 tiles | Jumps clear all three |
| Zig-zag of one-way platforms (3 tiles apart, the first 3 tiles above the floor) | Jump up through them from below and land on top. Tap S on one to drop to the platform or floor below. Only the 3-pixel pink strip is solid. Coming down with his feet just inside the strip lifts Creampup onto it. Standing on a platform he must not flicker or sink Jump, dash into a platform at half height, then let go of every key: Creampup lands on top or falls past, never blinks |
| Pit under the top platform, and a 3-wide pit near the tower | Jump or dash across. Falling in respawns at the start |
| Ladder under the long platform | Walk to its foot and press Up. At the top Creampup steps onto the platform. Standing on the platform and pressing Down climbs back down. Space lets go |
| 3-tile wall | Jump over it |
| Tower ladder, right | Climb to the tower top and walk across it |
| Dash | Works on the ground and once in the air; a second air dash needs a landing; spamming L does not beat the 0.6 s cooldown |
| Jump feel | Every jump is the same height; holding Space changes nothing. A second press in the air double jumps, a third does nothing until you land or grab a ladder. Walking off a ledge still allows the double jump. A jump pressed just before landing still happens. A jump just after walking off a ledge still works as a normal jump |
| Camera | Follows with a small look-ahead, never shows outside the map, no shimmering sprites |

Please report anything that feels off with the value you would change; speeds, jump height, gravity, coyote time and dash values are all in `Assets/Resources/Data/tuning.json` (pixel units, no recompile needed, stop and press Play again).

## Level map rules

- **Ladders:** every ladder (`H` column) must have a pink platform (`=`) directly above its top tile. The ladder then reaches up through that platform, and climbing to the top puts Creampup on it. Its top piece (the drawn ladder below the wafer) goes in the platform's cell. A ladder with nothing above it cannot be climbed off at the top: Creampup pops off and drops back down.
- **Slopes:** `/` and `\` are 45°, `[[` and `]]` are 22.5° (always two cells). Every slope needs `#` directly under its low end: a foot tile goes there so the frosting doesn't pinch. The loader warns if one is missing.
- **Zones:** `@zone <id> <x> <y> <width> <height> "<TITLE>" <ambient> <difficulty>`. The id picks the background: `meadow` (Dessert Forest), `town`, `cave`, `approach`, `castle_hall` or `boss`. It also picks the tile sheet: `town` uses the `approach` tiles until Town tiles are drawn. Add `hand` at the end for a zone built by hand in the scene: the Bake window then offers only **Set Up** (trigger, background, camera area), never Bake.
- **Scene door:** `D` is a door to the next scene (the castle gate), 2 tiles wide: the `D` cell and the one to its right, standing on the floor. Its target scene is set on the instance (empty = it only shows a message).
- **Pits:** `@pit <x> <y> <width> <height>` places a Pit prefab at the bottom of a hole.
- **Hazards (Milestone 4):** `~` chocolate river and `^` rock-candy spikes go on the Hazard tilemap. Touching either costs 1 heart and puts Creampup back on the last safe ground (like a pit). In a river column the top `~` gets the animated surface, the ones below the body; keep the river reaching the bottom of its pit. Spikes point away from the solid tile they stand on: up on a floor, down from a ceiling, sideways out of a wall.
- **Jelly pad and melting platform:** `J` (stands on the floor of its cell) and `I` (a wafer at the top of its cell, works like `=`). Both are prefabs.
- **Ropes:** `|` is a licorice rope, climbed like a ladder (hang it from a ceiling, or put `=` above it like a ladder). A rope hanging from the edge of a ledge is a header line instead: `@rope <column> <ledge height> <length>`, put in the empty column next to the ledge; climbing to its top hops Creampup onto the ledge. Add `closed` at the end for a one-way shortcut: coiled at the top until Creampup presses E up there, then open for good (even after dying). A rope can also hang through a pink wafer (`=` in its column at the ledge height): the floor has no hole to fall into, and climbing to the top stands Creampup on the wafer (the Town's entry rope and shortcut rope work this way).
- **Rat guard:** `r`.
- **Zone baking:** in `outdoor.txt`, signs and campfires are matched to the entries of their zone in `signs.json` / `campfires.json`, counted left to right.
- **Deco:** header lines at the top of the map, `@deco <name> <x> <y>`, where name is a deco prefab without `Deco_` (for example `meadow_flower_pink`), x is the world x of its centre and y the row it stands in (0 = bottom row).

## Managers

`GameState`, `GameTimer`, `SceneFlow`, `AudioManager` and the F3 overlay are created automatically on one persistent `[Managers]` object before any scene loads, so pressing Play in any scene works. Input is defined in code in `GameInput` (the key table is in the spec, section 2).

## Milestone 2: how to test (combat core)

1. Wait for scripts to compile with no Console errors, then run **Tools > Cake Dog > Build All**. It now also creates `Assets/Scenes/DefeatScreen.unity` and puts it and the TestRoom in Build Settings (the TestRoom stays there until Milestone 8 so Retry can reload it).
2. Open the test room (**Tools > Cake Dog > Open Test Room**) and press Play. Controls added:

| Key | Action |
|---|---|
| J or left click | Punch. 2-hit combo, then a 0.3 s recovery. Each hit that connects gives +1 sugar and nudges Creampup back about 3 px |
| J in the air above an enemy | Pogo punch, no Down needed: with an enemy up to 2 tiles below, J punches downward. A hit bounces Creampup (80% of a jump) and gives back both the double jump and the air dash (the dash cooldown still applies); press J again on the way down to chain pogos. Holding S/Down + J still forces a pogo |
| K or right click | Bark wave, costs 3 sugar, 2 damage |
| R | Medicine: 0.8 s, +1 heart, uses one flask (the only heal outside campfires). Creampup can keep walking slowly and do a low jump (about half height) while drinking, but not double jump. A hit cancels it and the flask is lost |
| E | At a lit campfire: rest. Also confirms in menus |

3. What to check in the test room (new things on the map):

| Thing | Check |
|---|---|
| Tan block (training dummy, `d`) | Punch it: it flashes, shows `-1`, drops 2 crumbs when it dies. Mashing J must not hit faster than the combo allows. Pogo it from above. Bark it (needs sugar from punching first) |
| Red block (spiky dummy, `z`) | Touching it costs 1 heart, knocks you back and gives 1 s of flicker. Dash through it: no damage. At 0 hearts Creampup dies and, after about 1.4 s, the Defeat Screen appears |
| Candles (`C`, one near the start, one on top of the tower) | Walk up to an unlit one: "CANDLE LIT", Creampup plays yay, hearts and flasks refill, and it becomes your respawn point. Press E next to a lit one: Creampup rests, the screen dims, a Stand up menu opens (W/S choose, E confirm; A/D or Space also stand up). Travel is greyed out until Milestone 6 |
| Resting | Hearts and medicine refill, sugar empties to 0, the dummies come back. Crumbs, golden cherries and collected pickups stay as they are |
| `$` crumbs, `*` golden cherry, `m` medicine | Walk into them. Medicine only refills a flask, so with full flasks it stays on the ground |
| Defeat Screen | Retry: back in the test room, resting at the last candle with full hearts, crumbs and pickups as they were at that rest. With no candle lit yet, Retry restarts the room at the start. Main Menu is greyed out until Milestone 6 |
| HUD | Hearts, sugar (cells grouped in threes), medicine, crumbs and cherries. Not enough sugar blinks the bar and shows a message |

The dummies never stop you resting (they are test objects). Real enemies will. All combat numbers are in the `combat` block of `tuning.json`.

New map characters this milestone: `C` campfire, `$` crumb, `*` golden cherry, `m` medicine, plus the test-only `d` and `z`. Campfires are named from `campfires.json` in order from the left side of the map.

## Milestone 3a: how to test (slopes and enemies, test room)

1. Wait for scripts to compile with no Console errors, then run **Tools > Cake Dog > Build All**. It now also:
   - makes the 45° slope tiles for each theme (`meadow_slope_r`, `meadow_slope_l`, and the same for `cave` and `castle`) with an exact triangle collider;
   - puts the hit-flash shader (`Assets/Shaders/SpriteFlash.shader`) into the asset catalog.
2. Open the test room and press Play. It is now 125 tiles wide: the old part is unchanged apart from a bee and a beetle, and the slope section starts right of the tower (climb the tower and drop down on its right side, or walk right from the pocket next to it).

**Slopes** (left to right after the tower):

| Place | Check |
|---|---|
| Hill (up 4, flat top, down 4) | Stand still on the slope: no sliding. Walk up and down: same speed both ways. Run down: Creampup stays on the slope, no hops, also over the top corner where the flat top turns into the downhill. The sprite sits on the slope, not floating |
| Any slope | Jump from it, and jump just after running off its top (coyote time). Dash up and down it: the dash follows the slope. The double jump comes back when you land on it |
| Valley (down 3, flat 4, up 3) | Run through both ways; no bump at the bottom corners |
| Long slope down into a wall | Running down stops at the wall; no getting stuck |
| High ledge with a slope ending at a drop | Running down the slope carries you off the drop in a normal fall |
| Pink platform next to a small slope (far right) | Walk from the slope onto the platform and back; tap S on the platform to drop through |

**Enemies**

| Enemy | Where | Check |
|---|---|---|
| Soldier Snail (3 HP) | One on the floor between the hill and the valley, one on the high ledge | It walks over the hill and through the valley and turns only at the wall at the bottom of the long slope and at the tower wall. The high one turns at both edges of its ledge. Touching it hurts. A punch flashes it white and shoves it back almost a tile (never off a ledge or through a wall); 3 hits defeat it. Since the changes before 4b it counter-attacks when hit (see "Before 4b" below) |
| Mercenary Bee (2 HP) | Hovering over the open floor in the old part | Gets close: it glows for 0.5 s, then swoops at where you were. Moving away dodges it. A hit stops the swoop |
| Bitter Beetle (5 HP) | Floor right of the short wall, near the tower ladder | Within about 8 tiles it turns to you, glows, and fires a slow coffee bean straight at you about every 2.6 s. Dashing passes through the bean unhurt; walls stop it |
| All | — | Only a punch shoves the enemy away from Creampup (bees also float up a little). Bark, bombs and pogo don't shove, and elite enemies and bosses are never shoved (`punchKnockback` off), and for 0.4 s after any hit touching the enemy does no damage, so a hit never turns into an accidental touch. Defeated enemies play their die animation (colliders off), then puff and drop crumbs that fly to Creampup (the HUD counts them up). Resting at a candle with an enemy within 8 tiles is blocked. Resting brings defeated enemies back. Hits also give sugar |

The test room uses the `meadow` difficulty (speed and attack rate ×0.8, 0.5 s telegraphs, from `difficulty.json`). Enemy numbers are serialized fields on each enemy component; difficulty values are in `difficulty.json`.

New map characters: `/` and `\` (45° slopes, part of the solid ground), `a` snail, `b` bee, `t` beetle.

**Creampup changed slightly:** his sprite and animator now live on a child object called `Visual`, so the picture can sit on a slope while the physics box rests on its corner. Nothing to do for you; the animations work as before.

## Milestone 3b part 1: how to test (HD art switch, test room)

1. Wait for scripts to compile with no Console errors, then run **Tools > Cake Dog > Build All**. The first run reimports all the art, so it takes a while. It:
   - applies the import settings by folder (table under "HD art");
   - redraws the character placeholders at 128 px frames;
   - builds the tile assets in `Assets/Art/Tiles/Generated` and the "CakeDog Tiles" palette;
   - builds the prefabs in `Assets/Prefabs` (Entities, Pickups, Enemies, Dev, Deco, Backgrounds);
   - bakes the test room into `Assets/Scenes/Dev/TestRoom.unity` (the Console says "LevelBaker: test room baked").
   Expected warnings: none. A "header line not understood" or "has no '#' under its low end" warning means the test map has a typo.
2. Open the test room (**Tools > Cake Dog > Open Test Room**) **without pressing Play**: the whole room shows in the Scene view (tiles, candles, sign, pickups, enemies, dummies, deco, background behind the start, Creampup standing at the start). The Hierarchy has only `LevelBootstrap` and `Level_testroom` (Solid / OneWay / Ladder tilemaps, Entities, Deco, PlayerStart, CameraBounds, BG_Meadow); no camera, Creampup, HUD or EventSystem.
3. Set the Game view to 1280x720 and press Play. Play uses the baked room as it is: exactly one Creampup at the start box, and the camera follows him. The Console shows "LevelBootstrap check: 1 Creampup(s), 1 camera(s), 1 audio listener(s), camera follows Creampup: yes" and no "2 audio listeners" warning. On Stop the scene is back as baked.

| Check | Expected |
|---|---|
| Picture | Smooth HD art, no pixelation, no shimmer or jitter when walking or when the camera stops. Screen shake on hits still works |
| Background | Meadow sky, far hills with the castle, closer hills, grove and near layer, each scrolling slower the farther it is. Walk the whole room: the layers repeat with no visible seam and no gap at the bottom |
| Ground | Pink-and-mint frosting lip on every top, rounded corners, random sprinkles on tops, no seams between tiles |
| Slopes, 45° (old hill section) | Same as 3a; the frosting follows the slope and joins the flat ground with no pinch at the low end |
| Slopes, 22.5° (new section at the far right, past the old right wall) | A ramp up, a hill made of 22.5° slopes, a valley, and a 22.5° slope that turns into a 45° one. Stand still (no sliding), walk up and down (same speed), run down (no hopping), dash, jump. The two snails walk over them and turn only at walls and real ledges |
| Pink wafer platforms | Creampup stands exactly on the top of the wafer art; dropping through with S still works |
| Ladders | The candy-cane ladder lines up with the grab zone; its hooks sit over the wafer at the top |
| Campfire | Unlit candle (greyish, no flame). Touch it: ignite animation, then the pink flame loop, pink glow pulsing behind it, sparkles, "CANDLE LIT". Next to a lit one an "E" bubble floats above it. Retry from the Defeat Screen puts Creampup left of the candle, facing it |
| Sign (next to the first candle) | Standing next to it shows its text in a box near the bottom of the screen |
| Pickups | Crumbs (three looks), golden cherry and medicine bob and tilt; the cherry and medicine have a pulsing glow. Collecting the cherry sparkles |
| Deco | Picnic set, flowers, lollipop trees, cotton-candy bush, pretzel fence in the start area; flowers and grass tufts sway gently; grass tufts are in front of Creampup's feet |
| HUD | Heart icons, sugar cubes in groups of three, medicine flask icons, crumb and golden cherry icons with numbers |
| Enemies | Still placeholders, now drawn at the new size; same size on screen as before |

4. Editor check: open **Window > 2D > Tile Palette** and pick "CakeDog Tiles": one row per zone (ground, slopes, feet, wafer) and a row of common tiles. Drag a prefab from `Assets/Prefabs` into any scene to see it (placing them in real levels comes in part 2).

## Milestone 3b part 2a: how to test (level runtime, player start, camera bounds)

1. Wait for scripts to compile with no Console errors, then run **Tools > Cake Dog > Build All**. This is needed first: it makes `Assets/Prefabs/Level/PlayerStart` and `CameraBounds` and re-bakes the test room with them.
2. Open the test room and press Play without changing anything. It should play as before (walk, wafers, ladders, pits, candles), with the usual "LevelBootstrap check" line and no warnings.
3. Stop, then edit the test room by hand. **These edits are only for testing: the next Build All removes them.**

| Do this | Expected on Play |
|---|---|
| Window > 2D > Tile Palette, "CakeDog Tiles". Set **Active Tilemap** to `Solid` and paint some ground near the start | It is solid |
| Active Tilemap `OneWay`: paint a short wafer platform about 4 tiles above the floor | Jump up through it, stand on it, tap S to drop |
| Active Tilemap `Ladder`: paint a ladder from the floor up to the tile **just under** your wafer | Climbing it puts Creampup on the wafer; the top piece appears by itself |
| Drag `Prefabs/Entities/Campfire` onto flat floor | It lights, rests, and Retry after a death returns to it |
| Drag in `Prefabs/Pickups/Pickup_Crumb` and `Prefabs/Enemies/SoldierSnail` (feet on the floor) | Both work |
| Move `PlayerStart` (under `Level_testroom` in the Hierarchy) | Creampup starts there |
| Select `CameraBounds` and drag its blue handles to make a box about 30 x 14 around the start; walk out of it | The camera stops at the box edge; Creampup walks on out of view and is not respawned |
| Duplicate a campfire (Ctrl+D) and move the copy | Console warning: two campfires share an id |
| Delete `PlayerStart` | Console warning; Creampup appears in the middle of the camera area (he may be inside ground there) |

Rules for hand placing: a prefab's position is its feet (pickups: their centre). A campfire dragged in has an empty **Campfire Id** and gets one from its position; type an id and **Display Name** in the Inspector for a real level.

## Milestone 3b part 2b: how to test (zones, test room)

1. Wait for scripts to compile with no Console errors, then run **Tools > Cake Dog > Build All** (it makes `Prefabs/Level/Zone` and re-bakes the test room with two zones).
2. Open the test room and press Play. **Cookie Meadow** is the start area; **Castle Approach** begins at x = 42, just past the first ladder (about halfway between that ladder and the small block).

| Check | Expected |
|---|---|
| At the start | "COOKIE MEADOW" across the upper screen for about 2 s; Meadow background, no fade |
| Walk right past the ladder | "CASTLE APPROACH"; the background crossfades in under a second, with no flash of plain colour |
| Walk back and forth over the border | The background crossfades both ways, also if you turn around mid-fade. Each title card shows only the first time |
| Die and Retry | The title cards you have seen stay quiet (they show again after you stop and press Play) |
| F3 | Shows the current zone, its difficulty and its ambient name, then each living enemy within 20 tiles with its zone key, speed multiplier and telegraph time |
| Console | A "Zone: entered ..." line at each change |
| Enemies (F3 on) | Stand at the border: the bee (left) reads `[meadow] speed x0.80 telegraph 0.50 s`, the beetle (right) `[approach] speed x1.00 telegraph 0.40 s`. Snails show the zone telegraph too: it is the wind-up of their counter-attack |

**Ambient sound:** there are no audio files yet, so you hear nothing. To try the switch now, put any two loops in `Assets/Audio/Ambient` named `ambient_meadow` and `ambient_approach`, then run Build All.

**Zones by hand:** drag in `Prefabs/Level/Zone`, resize it with the pink handles, and fill in Zone Id, Title, Ambient, Difficulty Key and Background (drag the background object from the Hierarchy). An enemy uses the zone it is placed in, unless you type a Difficulty Key on the enemy itself.

## Milestone 3b part 2c: how to test (Outdoor scene, Cookie Meadow)

### Make the scene (once)

1. Wait for scripts to compile with no Console errors.
2. Run **Tools > Cake Dog > Build All** (new Pit prefab, enemy HP and crumbs).
3. Run **Tools > Cake Dog > Bake ASCII Level to Scene** and press **Bake** next to COOKIE MEADOW. The Console says "LevelBaker: COOKIE MEADOW baked into Assets/Scenes/Outdoor.unity", with no warnings.
4. Later: **Tools > Cake Dog > Open Outdoor** reopens it. Build All never changes it.

### Play it (Game view 1280x720, F3 on)

| Check | Expected |
|---|---|
| Start | "COOKIE MEADOW", Meadow background, Creampup left of the first sign. Walking to the candle lights *Picnic Blanket*: banner and yay only. Hearts, flasks and sugar stay as they are and no enemy comes back; it is now your Retry point. Press E to rest |
| Console | "LevelBootstrap check: 1 Creampup(s), 1 camera(s), 1 audio listener(s), camera follows Creampup: yes" |
| Signs, left to right | move, jump, climb, punch, pogo, medicine, rest, shoot, dash, and the closed-cave sign at the end |
| First ladder | The only way up to the first high ledge |
| Dip with a snail | Jump over it and punch on the way down: pogo |
| *Lollipop Grove* | Lights and rests; no enemy is close enough to block it |
| Resting near a snail or bee | "You can't rest with enemies nearby" |
| Golden cherries | One up the wafers after Lollipop Grove, one up the wafers beside the tall ladder's high path |
| Two pits | Falling in costs 1 heart every time (also right after a hit, or straight back in) and puts you back on safe ground before the pit |
| Trench with a pillar | Not a pit: a safe floor, with the snail as a pogo stepping stone |
| End | Ladder, then wafers up to the top right shelf and its sign |
| Die and Retry | Back at the last candle; pickups collected after that rest are back |
| Time and crumbs | Note the F3 time (target about 5 min first time) and the crumbs (about 150 if you collect and fight nearly everything) |

### Paint tiles yourself

1. **Tools > Cake Dog > Open Outdoor**, then **Window > 2D > Tile Palette** and choose **CakeDog Tiles**. The top row is the Meadow; the bottom row has the ladder.
2. Set **Active Tilemap** (in the Tile Palette window) to match the tile:

| Active Tilemap | Tiles to use |
|---|---|
| `Solid` | ground, slopes, slope feet |
| `OneWay` | wafer platform |
| `Ladder` | ladder, rope |
| `Hazard` | spikes, river (the top row of a river is `river_surface`). The test room has one; Outdoor gets it at the next zone bake. On Play every painted cell hurts |

3. Pick the brush (**B**), click a tile in the palette, then paint in the Scene view. **D** erases, **U** fills a box, **I** picks a tile from the scene.
4. The ground picks its own edges and corners. A slope needs the matching **foot** tile directly under its low end. A ladder may stop just under a wafer; it reaches up by itself on Play.
5. Paint only inside the Meadow (x 0 to 200, y 0 to 34). The Cave and Approach are baked above it later.
6. Save with **Ctrl+S**, then Play.

### Place prefabs yourself

1. Drag a prefab from `Assets/Prefabs` into the Scene view, then set its position in the Inspector. 1 unit = 1 tile, Z = 0.
2. Where the position is:

| Prefab | Position |
|---|---|
| Enemies, Campfire, Sign, PlayerStart | Its feet: X = column + 0.5, Y = the top of the floor (a whole number) |
| MercenaryBee | The middle of its hover path, 3 to 4 tiles above the floor |
| Pickups | Its centre: both X and Y end in .5. One pickup per tile |
| Deco | Bottom centre; Y = floor minus 0.03 |
| Pit | Usually not needed: any hole erased down through the bottom row of the level is a pit by itself (1 heart, back to safe ground). Use the Pit prefab only for a hole that has a floor you want to hurt; put its centre there and drag its red handles |
| RatGuard | Its feet, like the other enemies. It starts facing left; set **Start Facing** to 1 for right |
| JellyPad | Its feet: X = column + 0.5, Y = the top of the floor |
| MeltingPlatform | Its cell centre (both X and Y end in .5); the wafer is at the top of the cell |
| HangingRope | Its top: X = column + 0.5 in the empty column beside the ledge, Y = the ledge top. Set **Length** (tiles) and tick **Starts Closed** for a shortcut. A pink line shows the rope in the Scene view (orange when closed) |

3. Fill in the Inspector: a Campfire's **Campfire Id** (unique) and **Display Name**; a Sign's **Text**.
4. Hand-placed objects: keep them at the top level of the Hierarchy or in your own object under `Level_outdoor`, **not** under `Zone_meadow`. A re-bake replaces everything under `Zone_meadow` and all Meadow tiles (it asks first). `PlayerStart` and `CameraBounds` are never moved by a re-bake.
5. Git: only one person edits `Outdoor.unity` at a time. Commit it with its `.meta`.

## Milestone 4a: how to test (new mechanics, test room)

1. Run **Tools > Cake Dog > Build All** (new prefabs JellyPad, MeltingPlatform, HangingRope, RatGuard; the test room is re-baked with a new section on the far right and a Hazard tilemap).
2. Open the test room and press Play. Walk right past the slopes (about 160 tiles); the new section starts at the **Hazard Candle** and its sign. The first part is the Chocolate Cave zone, the last part the Castle Approach.

| Where | What to check |
|---|---|
| Hazard Candle | Light it, so a death brings you back here |
| 3 floor spikes | Touching them costs 1 heart and puts you back on safe ground (never right next to the spikes). Dashing into them hurts too |
| Small pillar | A spike sticks out of its left side, pointing left |
| Jelly pad | Landing on it bounces you about 7 tiles up (squash, then stretch). The double jump and air dash come back, so you can reach the wafer with crumbs above. A jump pressed while landing doesn't make the bounce lower |
| Chocolate river with two ropes | Jump to the first rope and press W to grab it, jump to the second, then to the far bank. Falling in costs 1 heart and puts you back on the near bank. Two spikes hang from the ceiling between the ropes, pointing down |
| Ledge with a rope on its left | Climb the rope; at the top you hop onto the ledge. From the ledge edge, S grabs the rope again |
| Closed rope on the ledge's right | From the ground on the right it can't be climbed. From the ledge, stand by it: "[E] Drop the rope". It unrolls and stays open, also after dying (die on purpose and come back) |
| Second river with 3 melting platforms | Each one starts melting when you land on it and is gone after 1.2 s; it comes back 3 s later, but not while you stand where it would appear. You can jump up through it from below and drop through it with S |
| Two rat guards | Punches and barks from the front are blocked (spark, no sugar, you are pushed back a little). Hit it from behind (it needs about 0.6 s to turn round) or pogo off its head. When close it stops, glows and lunges with its spear; jump over or dash through. It has 5 HP and drops 7 crumbs |

Rest at the Hazard Candle afterwards: the rat guards come back, the opened rope stays open.

Tunable on the prefabs: `BouncePad` bounce height; `MeltingPlatform` melt and return times; `RatGuard` turn delay, lunge range, extra telegraph, recover time; `HangingRope` length.

## Cleanup before 4b: how to test

1. Run **Build All** twice. The second run should end with "Skipped, unchanged:" listing nearly every step and take a few seconds.
2. Edit `testroom.txt` (or touch nothing) and run **Bake Test Room Only** with the test room open: the scene reloads and shows the new map.
3. Press Play and Stop a few times in the test room: no more "SendMessage cannot be called during Awake, CheckConsistency, or OnValidate" warnings. Select a HangingRope and change its Length: the rope redraws.
4. Backgrounds: set the Game view to **Free Aspect** and make it very wide, then very tall. Walk the whole test room, climb the tower and the ledges. The sky always fills the view (no flat strips at the sides), and the hill layers never end at the bottom of the screen. The sky and far layers follow the camera up and down; nearer layers move up to 1.5 tiles (`Max Drift Y` on each ParallaxLayer).

## Baked scenes open clean (rope fix): how to test

The baker now draws each HangingRope (pieces, tiled middle, climb box) before the scene is saved, instead of leaving it to the delayed editor redraw that ran after the save. The rope only changes something when a value really differs, so reopening a baked scene changes nothing.

1. Commit (or note `git status`), then run **Bake Test Room Only**.
2. Open another scene, then open `TestRoom.unity` again and wait a moment: the scene tab shows no `*` (not modified). The ropes still carry the overrides the baker gave them (Length, Starts Closed, Shortcut Id, piece positions, middle size, climb box); those are saved, not new.
3. In GitHub Desktop, the only change in `TestRoom.unity` after the bake should be the bake itself; opening the scene adds nothing. A `m_AllTileFlags` 0 → 1 line is Unity re-saving tilemaps and can be ignored.
4. Change a rope's Length in the Inspector: it still redraws.

## Before 4b: art and enemy changes: how to test

What changed: the Soldier Ant is now the **Soldier Snail** (map character still `a`), with drawn frames and a counter-attack; enemy HP is up; the bark shot is a cherry; medicine is a green bottle; Creampup's punch lands on frame 4 of the drawn 6-frame swing.

1. Run **Build All**. The Console shows the frame importer writing `Sprites/SoldierSnail/soldiersnail_walk/attack/die.png` (attack in 192 px frames from the 768 px canvases) and `Art/Items/bullet.png` and `medicine.png` (128 px). No warning about clipped feet. `Prefabs/Enemies/SoldierSnail` exists and `SoldierAnt` is gone; the Outdoor and test room snails are still linked to the prefab (blue in the Hierarchy) and named SoldierSnail.
2. **Snail art:** in the test room the snail faces the way it walks (the drawn art faces left; the importer mirrors it), its foot sits on the frosting, and it is the same size in the walk and attack frames.
3. **Snail counter** (Cookie Meadow values: telegraph 0.5 s, speed x0.8):
   - Walk up and punch once, then stand still: it turns to you, glows with its head pulled back (frames 1-2) for 0.5 s, headbutts about 1.5 tiles forward (frames 3-4) and you lose a heart. Then it stands still for about 0.5 s.
   - Punch once and back off a tile or two straight away: the headbutt falls short.
   - Mash punch: the hits during the glow still flash it and count, but don't stop it or shove it, and you get headbutted (unless the third hit kills it first).
   - Hit it right after it recovers: no new counter for about 1.5 s; it just walks.
   - Bark from 3+ tiles: it turns and headbutts the air. Pogo off it: it turns and headbutts under you.
   - 3 hits defeat it; a hit that kills it never starts a counter. No hurt animation: the white flash is the hit feedback.
   - F3 on: snails now show the zone telegraph value (the wind-up).
4. **HP:** bee 2, snail 3, beetle 5, rat guard 5 (punch = 1, bark = 2). Crumbs: snail 3, bee 4, beetle 6, rat guard 7, so a full Meadow run still gives 12x3 + 6x4 + 45 pickups x2 = 150.
5. **Bark:** the shot is the red cherry, flipped when shooting left. Same speed, range and damage.
6. **Medicine:** the pickup is the green bottle with a green glow and a green burst; the HUD flasks are the same bottle, darkened when empty. Drink one and pick one up to see both states.
7. **Punch:** the paw lands on frame 4. Punch a training dummy: the hit (flash, sugar) comes as the paw reaches out, not at the start of the swing. The combo rhythm (second punch inside 0.3 s, 0.3 s recovery) is the same; each swing is 0.2 s (was 0.18 s). Pogo timing is unchanged.
8. **Snail box:** select a SoldierSnail in the test room (Scene view, Gizmos on): the green box covers the body and shell, but not the antennae, and is 0.85 x 0.65 tiles. Its shoves and turns stop at walls and ledges as before.
9. **Deaths:** defeat a snail: it plays its drawn die animation (about 1 s) where it stands, then puffs and drops crumbs. During the animation it doesn't hurt you, punches and barks pass through it, and you can't pogo off it. Bees, beetles and rat guards play their placeholder die frames (about 0.4 s) first too. Kill one and rest straight away: you still get its crumbs.

## Milestone 4b part 1: how to test (Dessert Forest re-dress)

The old Cookie Meadow is now the **Dessert Forest** (spec §6). Only the shown names and the art change; the internal ids stay (`meadow`, `Zone_meadow`, `BG_Meadow`), so the Outdoor scene is **not** re-baked.

What changed:
- **Import:** the hand-drawn backgrounds in `Art/Backgrounds/DessertForest`, `Town` and `Castle` are imported at PPU 115.2 (one picture = one screen, 20 x 11.25 tiles), Full Rect, max size 4096.
- **`BG_Meadow` prefab** is rebuilt from the Dessert Forest layers, back to front:
  - bg01, the sky, locked to the camera
  - the old castle silhouette (kept so the castle shows from the start, until a drawn one exists)
  - bg02 clouds
  - bg03 caramel cliffs
  - bg04 / bg05 trees, alternating side by side
  - bg06 pink cream, nearest

  The instance already in `Outdoor.unity` (and in the test room) picks them up after Build All.
- **ParallaxLayer** has an optional **Alternate Sprite**: every other side-by-side copy shows it (bg05 between the bg04s). The choice follows the copy's place in the world, so nothing flips while scrolling. A layer whose anchor was never set takes it on Play from the zone that shows its group. The new Forest layers in `Outdoor.unity` rely on this, because the anchors the baker stored belonged to the old layers.
- **Ladders** use the drawn `Art/Tiles/ladder.png`: the body in every ladder cell, and in the top cell (behind the wafer) only the part below the wafer, so the rails stop under the platform. The painted ladders in the Forest and the test room change by themselves (same tile asset). Grabbing is unchanged: Creampup's centre within 0.4 tile of the ladder's middle.
- **Title card:** the zone prefab's title is now DESSERT FOREST. `Zone_meadow` in `Outdoor.unity` has no title of its own, so it shows the new one too.
- **Data:** `outdoor.txt` and `testroom.txt` say "DESSERT FOREST"; `campfires.json` has *Fountain Square* and *Clock Tower* (ids `outdoor_fountain`, `outdoor_clocktower`, zone `town`) for 4b part 2; `difficulty.json` has the `town` key (x0.9, 0.45 s).

Test:
1. Run **Tools > Cake Dog > Build All** (code changed, so every step runs). The Console has no errors.
2. Open `Outdoor.unity`, select `Zone_meadow`: its **Title** reads `DESSERT FOREST`. If it still says COOKIE MEADOW, type it in (Inspector) and save.
3. Press Play with F3 on and walk the whole Forest, from Picnic Blanket to the exit ledge, at the bottom and up on the high platforms:
   - the sky always fills the view and the other layers stay on screen at every height;
   - the trees alternate (waterfall, no waterfall) with no seam or jump where two pictures meet;
   - the castle silhouette shows at the top;
   - the title card says DESSERT FOREST (on a new game: the card shows once per run).
4. **Contrast:** check that Creampup, enemies, pickups and the ground stand out against the new layers, especially in front of the yellow caramel cliffs (bg03). Tell me where anything blends in; each layer can get a tint in `ArtSpecs.cs`.
5. **Ladders:** climb the tutorial ladder and the tall ladders. The drawn ladder lines up cell to cell, its rails stop just under the pink wafer at the top, and grabbing, climbing off at the top and climbing down from the wafer work as before.
6. The test room still plays (its Meadow zone shows the Forest layers too; the cave and approach zones keep the old sets).
7. In the Scene view (not Play) the Forest background now sits near the map's bottom-left corner instead of around the start. That's only the editor preview; on Play it is placed for the camera.

## Milestone 4b part 2: the Town, built by hand (re-planned Dec 15)

The Outdoor map now goes **right**: the Dessert Forest is x 0-200, the **Town** is to its right (about x 200-400, the same height band y 0-34), and the path leads right to the castle gate. The Town has no ASCII draft: you paint it in `Outdoor.unity`. In `outdoor.txt` its zone line ends in `hand` (`@zone town 200 0 200 34 "TOWN" ambient_town town hand`), so the Bake window shows **Set Up** for it, never Bake.

### Step 1: remove the first (drafted) Town, once
1. Open `Outdoor.unity`. Run **Tools > Cake Dog > Clear Zone...** (the Bake window). Under **Zones in the open scene**, press **Clear** next to `Zone_town` (it shows y 34-70).
2. It erases every tile inside that rectangle on all tilemaps (the old streets, rooftops and the wafer hatch), deletes `Zone_town` with everything under it (trigger, `BG_Town`, ropes, enemies, your hand-placed Bakery Corner) and cuts `CameraBounds` back to the Forest (x 0-200, y 0-34). The Forest (y below 34) is not touched.
3. It doesn't save: look, then **save** the scene (or Undo / close without saving).

### Step 2: set up the new Town zone
1. Run **Build All** (code changed).
2. In the Bake window, press **Set Up** next to **TOWN (200 x 34, built by hand)**. It adds `Level_outdoor/Zone_town` with:
   - `ZoneTrigger` (title TOWN, `ambient_town`, difficulty `town`), x 200-400, y 0-34;
   - `BG_Town`, whose layers take their anchor from the trigger on Play (**Anchor From Zone** ticked);
   - empty `Entities`, `Deco` and `Pits` folders for what you drag in;
   - and it widens `CameraBounds` to x 0-400. No tiles, no entities. The scene is saved.
3. **Resizing:** select `Zone_town/ZoneTrigger` or `CameraBounds` and drag the handles in the Scene view (or type a Size in the Inspector). The title card, ambient, background (on Play) and enemy difficulty all follow the trigger's rectangle. Grow `CameraBounds` to match, or the camera stops at the old edge.

### Step 3: open the Forest's right end
At the Forest's right end (from the draft; check your scene): a solid block at x 188-199 with a floor at y 9 (ladder at x 187), wafers at y 11, 14, 17 and 20 climbing right, and the **exit ledge** (solid x 192-199, surface y 21) with the exit sign at x 196. A **wall** fills x 198-199 from y 9 up to y 33.
1. On `Level_outdoor/Solid`, **erase the wall cells x 198-199, y 21-33** (2 columns x 13 rows). The ledge frosting updates by itself.
2. Paint the Town's ground from x 200 so its walking surface continues at **y 21** (solid below it), with at least 4 tiles of open air above.
3. Exit sign: clear its **Text** in the Inspector (it then reads its id `meadow_cave` from `signs.json`: "The Town is just ahead. Keep going right!") or type that text in.

### Hand-building checklist
**Tilemaps** (all under `Level_outdoor`, shared with the Forest; pick the right one as Active Tilemap in the Tile Palette window, palette "CakeDog Tiles"):
| Tilemap | Paint |
|---|---|
| Solid | `approach_ground` (Town tiles until drawn), `approach_s45_*` / `approach_s22_*` slopes (a `#` under each slope's low end gets its foot tile: paint `approach_foot*`) |
| OneWay | `approach_oneway` wafers. A ladder needs a wafer directly above its top cell |
| Ladder | `ladder` (candy cane), `rope` (licorice, hang it from a ceiling or put a wafer above it) |
| Hazard | `river` / `river_surface` (top cell) for chocolate pools, `spikes` (rotate with [ and ] for walls and ceilings) |

**Prefabs** (drag under `Zone_town/Entities`; they work anywhere, but the folder keeps it tidy):
| Prefab | Notes |
|---|---|
| `Entities/Campfire` | Type only the **Campfire Id**; the name comes from `campfires.json` (leave Display Name as "Campfire" or empty). In order: `outdoor_bakery` *Bakery Corner* (at the entrance), `outdoor_fountain` *Fountain Square* (about halfway), `outdoor_clocktower` *Clock Tower* (the last one before the gate) |
| `Entities/Sign` | Type only the **Sign Id**, leave Text empty: `town_jelly`, `town_river`, `town_ratguard`, `town_awnings`, `town_beetle`, `town_shortcut` (texts in `signs.json`). One sign per new mechanic, right before it |
| `Entities/SceneDoor` | The castle gate at the far right, standing on the floor (2 x 3 tiles). Leave Target Scene empty until 4c |
| `Level/JellyPad`, `Level/MeltingPlatform`, `Level/HangingRope` | Rope: set Length; tick **Starts Closed** for a shortcut |
| `Level/Pit` | Under every hole whose bottom isn't the level's bottom (falling below y 0 already counts as a pit) |
| `Enemies/SoldierSnail`, `MercenaryBee`, `BitterBeetle`, `RatGuard` | Difficulty comes from the zone they stand in on Play (town: x0.9 speed, 0.45 s telegraph). Leave their Difficulty Key empty |
| `Pickups/Pickup_Crumb`, `Pickup_GoldenCherry`, `Pickup_Medicine` | Ids come from their position, so nothing to set |
| `Level/Crate` | A one-way platform: stand on its lid, jump up through it, drop down with S. Stands on the floor (bottom pivot) |
| `Deco/Deco_town_*` (lamp, banner, barrel, bench, fence) | Back deco, behind Creampup. The lamp glows and pulses. The **fence** stretches sideways: change its Sprite Renderer **Size** x (or use the Rect tool, T); a width in steps of 2 tiles repeats the picture whole |
| `Deco/Deco_town_bush`, `Deco_town_gumdrops` | In front of Creampup (covers his feet), swaying like the Forest grass |

**Content budget** (Town, about 5 min for a first-time player):
- **About 200 crumbs:** enemies give about half (snail 3, bee 4, beetle 6, rat guard 7; for example 5 snails, 4 bees, 5 beetles, 5 rat guards = 96), crumb pickups the rest (2 each, so about 50).
- **2 golden cherries**, each in a side branch off the main path. **2 medicine** pickups. **3 candles** (above). **A few ladders** (and ropes).
- **Shortcut (optional):** if your layout has a high path, add a closed rope (`HangingRope`, Starts Closed) from it back down to Fountain Square, with the `town_shortcut` sign at its top.

**"One threat at a time" (the Town is Easy):**
- one new mechanic per section, first over safe ground, with its sign right before it;
- never an enemy where its hit or knockback can push Creampup into a hazard;
- at most one active attacker on screen at a time; beetles never cover a ladder or rope;
- after a hard bit, a flat breather (crumbs, no enemies);
- nothing within 8 tiles of a candle (or resting is blocked), and keep patrolling enemies off the candle's stretch of floor.

### Test
1. Clear (step 1), Set Up (step 2), then paint a first stretch past the exit ledge and press Play: walking right off the ledge into the Town shows the TOWN title card, switches to the Town background, and the camera follows to the right.
2. Drag the trigger's right handle further out and press Play: the background and title card follow; an enemy placed in the new part uses the town values (F3 shows them).
3. A candle with only its id shows its real name in the rest prompt; a sign with only its id shows its text.
4. Run **Build All** again: nothing you built in the Town changes. The Bake window never offers to bake the Town.

### Also in this round
- **Invincibility after a hit:** 1.4 s (was 1.0, `invincibleTime` in `tuning.json`). Every enemy hit (touch, headbutt, spear, coffee bean) goes through the same check, so none lands during it.
- **From the first Town playtest** (still in): no second heart for a hazard while flickering from a hit; knockback 70; slower bee (100 px/s, 3.5 s between swoops, 0.5 s pause after each swoop); slower snail (20 px/s, 0.35 s headbutt).
## Town deco, the crate platform and the fall animation (Dec 15)

- **Import:** files in any subfolder of `Art/Deco` (now `Art/Deco/Town`) get the deco rule: PPU 128, single sprite, bottom-centre pivot. The fence also gets a Full Rect mesh, which tiling needs. (Unity had imported them with its defaults: PPU 100, centre pivot, auto-sliced; Build All fixes that.)
- **Deco prefabs** (`Prefabs/Deco`, like the Meadow ones):
  - back deco at -10: `Deco_town_lamp` (with a pink glow behind the bulb that pulses like the campfire glow), `Deco_town_banner`, `Deco_town_barrel`, `Deco_town_bench`, `Deco_town_fence` (Tiled draw mode: stretch it sideways with the Sprite Renderer's **Size**);
  - in front of Creampup at +5, swaying like the grass: `Deco_town_bush`, `Deco_town_gumdrops`.
- **`Prefabs/Level/Crate`:** a one-way platform, sorted like the wafers (-1). Creampup walks in front of it, lands on the frosted lid, jumps up through it from below and drops down with S. Root at the bottom centre: put it on the floor.
- **Fall animation:** `ArtSource/Creampup/fall/Fall01-02` (512 canvas, same baseline as idle) is turned into `creampup_fall.png` by Build All's frame importer, like the other drawn animations. Nothing changes in code: Creampup already plays `fall` (2 frames, 8 fps, looping) whenever he is in the air and not rising (vertical speed 0.05 or less), `jump` while rising, and idle or walk on landing.

Test:
1. Run **Build All**. The Console has no errors; `Prefabs/Deco` has the seven `Deco_town_*` prefabs and `Prefabs/Level` has `Crate`.
2. Drag each into the Town: the bottoms stand on the ground; the lamp glow breathes; the bush and gumdrops sway and cover Creampup's feet; stretch a fence to 6 tiles and the posts repeat cleanly.
3. Crate: jump onto the lid, jump up into it from below and land on top, press S on it to drop through.
4. Jump and walk off ledges: rising shows the jump frames, falling loops the new fall frames, landing goes back to idle or walk. Same after a double jump, a pogo bounce and a jelly pad.
## Ground seam fix: Forest → Town (Dec 15)

Creampup got stuck where the Forest ground meets the Town ground. Your hand-made tiles (plain Tile assets in `ArtSource/Tiles/DessertForest` and `ArtSource/Tiles/Town`) were all on Collider Type **Sprite**, which follows each picture's outline: the Forest tiles' jagged mint top sits a few pixels below the cell top, the Town tiles are flat to the top, so the merged collider had a small step (about 0.05 tile) at the seam.

- **Hand-made tile colliders** (new Build All step, also **Tools > Cake Dog > Steps > Hand-Made Tile Colliders**): every plain tile under `Assets/ArtSource/Tiles` gets its Collider Type **by name**: a name containing `slope` (slopes and slope feet) keeps **Sprite**; every other tile (tops and fills) gets **Grid**, the full cell. So every flat top is level, and the Solid tilemap's composite collider (already there) merges them into one smooth line. **Name new tiles the same way** (`..._slope_...` for slopes and their feet).
- On Play the ground collider is rebuilt after refreshing all tiles, so tiles painted before the change get their new shape without repainting.
- **Rounded body:** Creampup's box has rounded corners (`bodyCornerRadiusPx` 2 in `tuning.json`; 0 = the old sharp box). The outer size stays 11 x 11 px and his feet stay at the same place, so jumps, ladders and hitboxes are unchanged. Small steps and seams elsewhere can't catch the corner any more. The sprite on slopes is still lowered by a measured gap, so it stays on the surface.

Test:
1. Run **Build All**. The Console says how many hand-made tiles changed (all `df_tile*` and `town_tile*` to Grid; the slopes and feet stay Sprite).
2. Walk and dash across the Forest → Town seam both ways, also jumping onto it and landing right on the seam: no stop, no hop.
3. Walk and dash up and down the slopes next to it; stand still on them (no sliding); run down them (no bouncing off); walk off a ledge's edge (he steps off cleanly).
4. Also quickly in the Forest: ladders, pink platforms, the crate lid, jelly pad.

## Ladders that hurt (Dec 15)

Some ladders in `Outdoor.unity` (`ladder_old` / `ladder_top_old` tiles) were painted on the **Hazard** tilemap, not the Ladder tilemap. Every painted Hazard cell becomes a "1 heart, back to safe ground" area on Play, so those ladders hurt like spikes. (Easy to do: the Tile Palette paints on whatever **Active Tilemap** it was last set to.)

- On Play, ladder and rope tiles (names with `ladder` or `rope`) on the Hazard tilemap no longer hurt; the Console warns where they are.
- **Tools > Cake Dog > Move Misplaced Ladder Tiles** moves every ladder/rope tile found on Hazard, Solid or OneWay to the Ladder tilemap (or just erases it if the Ladder tilemap already has one there). It lists what it found and asks first; undoable; doesn't save.

Test: open `Outdoor.unity`, run the tool (it should report the Hazard cells), save; on Play those ladders climb normally and touching them costs nothing. Before painting, check the Tile Palette's Active Tilemap: Ladder for ladders and ropes, Hazard only for spikes and the river.

## Creampup stand-ins: pogo and rest (Dec 16)

1. Run **Build All**. In the Animator of `Art/Animations/Creampup/creampup.controller` there are states `attack_down_standin`, `rest_standin` and `rest_standin_loop`, and no `attack_down` or `rest`.
2. **Pogo:** jump over an enemy and punch on the way down (or hold Down + Punch in the air). Creampup shows the punch's reach and follow-through quickly, tilted 45° down toward the side he faces (right: clockwise, left: anticlockwise). He turns around his middle, so he doesn't swing out from under his feet. Chain a few pogos: each one replays it. After the pogo he stands upright again; walking on a slope still lowers him onto it.
3. **Rest:** rest at a candle. He drinks the whole heal animation once as he sits, then slowly alternates heal frames 4 and 5 until you get up (sideways or jump).
4. **The swap** (optional): copy the `attack` folder in `ArtSource/Creampup` to `attack_down`, run Build All: the pogo now plays those frames upright. Delete the copy and run Build All again to get the stand-in back.

## UI pass step 1: main menu, Options, pause (Dec 16)

**What's new**
- **Main menu scene:** `Scenes/MainMenu.unity`, first in Build Settings.
- **Prefabs:** `Prefabs/UI/OptionsScreen`, `PauseMenu` and `ConfirmDialog`. PauseMenu and the main menu both hold OptionsScreen and ConfirmDialog as nested prefabs.
- **Generated once, then yours:** Build All creates these only when they are missing and never overwrites them, so edit their layout, colours and fonts in the editor. **Tools > Cake Dog > Regenerate Menu UI...** rebuilds all four after asking, and your edits are lost.
- **Texts:** they come from `Resources/Data/menu.json`. The Control tab's labels come from `controls.json`; its keys are read from the game's input bindings.
- **Settings file:** `settings.json` in the save folder (`%USERPROFILE%\AppData\LocalLow\<company>\MhaCake The Adventure`). It holds the four volumes, the display mode and the resolution, and New Game never resets it. On first launch the game is **full screen (borderless) at the monitor's native resolution**.

**Test**
1. Run **Build All**, then **Tools > Cake Dog > Open Main Menu** and press Play.
2. **Main menu:** you see the title, Creampup idling on his plate, and New Game / Continue / Options / Quit Game. Continue is greyed (there's no save until step 2).
   - W/S and the mouse both move the red highlight. Continue is skipped.
   - Quit Game stops Play mode (it closes the game in a build).
3. **Options:**
   - In the tab column, W/S switches Control / Audio / Video at once, and S past Video reaches Back. D or Enter moves into the panel.
   - In the panel, W/S moves between rows and A/D changes the value; holding A/D repeats. On Control, W/S scrolls.
   - Esc goes from the panel to the tabs, then from the tabs closes Options.
   - Mouse: hover a tab, click the ← → arrows, drag a slider, use the wheel or scrollbar on Control, click Back.
4. **Audio:** each slider is heard at once once there are audio files; until then the game is silent.
5. **Saved settings:** change a volume, stop Play, press Play again, and open Options: the value is kept.
6. **New Game:** loads Outdoor (straight in, no Intro cutscene yet).
7. **Pause:** in the level, Esc opens Resume / Options / Quit To Menu.
   - The game freezes and the F3 timer stops.
   - Creampup doesn't react to keys, and the key that closes the menu doesn't punch, jump or interact.
   - Esc on the menu resumes. Options there is the same screen.
   - Quit To Menu asks first; Yes goes back to the main menu.
   - Esc does nothing during a fade, after dying, or while resting at a candle.
8. **Display Mode and Resolution** only change the window in a **Windows build** (File > Build Profiles > Build). In the editor they are only saved.
   - Switching to Windowed while at the monitor's full size picks the next smaller size, so the title bar stays on screen.

## Score system (Dec 16)

Point values are in `Resources/Data/score.json`; edit them there, no Build All needed.

**Test**
1. Open Outdoor (or the main menu, then New Game) and press Play. The top-right shows **SCORE 000000**, with crumbs and golden cherries below it.
2. **Pickups:** a crumb gives +10, a medicine bottle +50 (only when it's actually taken, not when the flasks are full), a golden cherry +500. A small pink "+N" floats up from each.
3. **Enemies:** a snail or bee gives +100 and a rat guard +200 when it's defeated. The crumbs it drops give crumbs but no extra points.
4. **Only goes up:** rest at a candle and beat the respawned enemies again; they give their points again.
   - Die, then on the Defeat screen check **SCORE nnnnnn** under the title. It's the score you had, not the one from your last rest.
   - Retry: the score is still there.
5. Quit To Menu, then New Game: the score is back to 000000.

## Submission scope (Dec 17): Castle, Boss Room, Win screen

Main Menu → Outdoor → Castle → Boss Room → Win. The save step and the Castle floors are skipped.

**Castle** (`levels/castle.txt`, zone `castle_hall`, Normal difficulty)
- Bake ASCII Level to Scene → Castle → Bake CASTLE. That makes a 100 × 22 room with the start, the *Castle Gate* candle and a door at x 94 to the Boss Room, plus the castle background `BG_Castle` (castle01 + castle02).
- Then paint the room by hand.
- The Outdoor gate and the Castle door have an empty Target Scene, so they follow Outdoor → Castle → BossRoom by themselves.

**Boss Room** (`levels/boss_room.txt`, 48 × 18, `K` = King Cheddar)
- Bake ASCII Level to Scene → BossRoom → Bake THRONE ROOM.
- About 6 tiles into the room, the door behind Creampup shuts. Then the HP bar appears at the bottom and the boss music hook starts.
- **King Cheddar** (`Prefabs/Enemies/KingCheddar`, rebuilt by Build All from `Art/Sprites/KingCheddar/KingCheddar(_p2)/<anim>/`): HP 100, 1-heart contact damage, a 2 × 2.3 tile body box.
  - **Fork Lunge:** 0.4 s tell with a glint, then 1.0 s stuck.
  - **Leap Slam:** a shadow tracks you, then he slams down with shockwaves both ways and is dizzy for 1.2 s.
  - **Cheese Wheel:** jump it; it rebounds off the wall once.
  - **Phase 2** starts at 50 HP: a 1.5 s roar (hits bounce off), then the `_p2` pictures and everything 1.25× faster.
- **Dying here:** Retry goes back to the last campfire Creampup rested at or lit (normally *Throne Stairs*, `castle_throne_stairs`, before the boss door in the Castle). The Boss Room loads fresh next time, so King Cheddar is at full HP again.

**Win screen** (`Scenes/WinScreen.unity`, rebuilt by Build All like the Defeat Screen): "Thanks for playing!", the score, the play time, and a Main Menu button.

**King Cheddar's frames:** imported as single pictures (PPU 128, bottom-centre pivot, never sliced or scaled down). The placeholder generator, frame importer and animator generator never touch those two folders. The old generated `cheddar_*.png` strips are kept but not used.

## New art: Rat Guard (elite), Soldier Bee, Mr. Maneki, Cudding (Dec 17)

Run **Build All**. It turns the `ArtSource/RatGuard`, `SoldierBee`, `Maneki` and `Cudding` frames into strips (folder → animation map in `CharacterFrameImporter`), builds their animators and rebuilds the RatGuard, MercenaryBee and MrManeki prefabs. It doesn't open or save `Outdoor.unity` or `Castle.unity`.

**Test**
- **Town rat guard:** drawn rat, 6 HP; a punch into the shield plays the block animation; 400 points.
- **Castle rat guard:** 1.3× bigger, 10 HP.
- **Bees:** the new Soldier Bee art (fly, telegraph, swoop, die).
- **Castle, just before the Boss Room door:** Mr. Maneki idles. Walk up and press E: he plays his interact animation and greets you.
  - To put him somewhere else, drag `Prefabs/Entities/MrManeki` into the Castle. Then the door doesn't add one.
- **Win screen:** Cudding stands beside Creampup.

## Milestone status

- 1a Tooling: done and tested.
- 1b Movement: done and tested.
- 2 Combat core: done and playtested.
- 3a Slopes and enemies (test room): done and tested.
- 3b part 1, HD art switch, baked test room and sugar reset: done and tested.
- 3b part 2a, level runtime, player start and camera bounds: done and tested.
- 3b part 2b, zones (with F3 enemy difficulty values): done and committed.
- 3b part 2c, zone baker, Outdoor scene and Cookie Meadow (candle lighting without rest, every pit costs 1 heart): done and tested.
- 4a, new mechanics in the test room (river, spikes, jelly pad, melting platform, ropes, rat guard): done and tested.
- Cleanup before 4b (faster Build All, Bake Test Room Only, rope warning fix, backgrounds that always fill the view): done.
- Baked scenes open clean (ropes drawn before saving): done.
- Before 4b, art and enemy changes (Soldier Snail, HP, cherry bullet, green medicine, punch on frame 4): coded and committed.
- Milestone 4 re-planned for the new world (Dessert Forest + Town outdoors, a 3-floor Castle).
- 4b part 1, Dessert Forest re-dress (backgrounds, drawn ladder, names): done and tested.
- 4b part 2, first Town (drafted above the Forest): baked and playtested, then dropped for the new plan.
- 4b part 2, the Town built by hand to the right: done and playtested (Dec 16: 4:08 for the whole Outdoor).
- Creampup stand-ins for the pogo and rest animations (Dec 16): coded, waiting for your Build All and test.
- UI pass step 1 (main menu, Options, pause, settings.json): done and tested.
- Score system (spec §12a): coded, waiting for your test. Then UI pass step 2 (save to disk, spec §15, so Continue works).
- 4c, Castle floors 1-2: plan proposed, waiting for your OK.
- 4d floor 3 and the Gummy Bear: not started.

## Two-way doors Outdoor ↔ Castle (Dec 17)
The Castle needs a door near its start: drag `Prefabs/Entities/SceneDoor` into `Castle.unity` at about x 3.5, on the floor next to the PlayerStart, and save. Leave its fields empty; they fill in on Play.
- **Outdoor:** the castle gate → Castle. Creampup appears in front of the Castle entrance door, facing right.
- **Castle entrance door:** "[E] Back to town" → Outdoor. He appears in front of the castle gate, facing left.
- **Castle end door:** → Boss Room, as before.
- **Dying** still sends him to the last campfire.
