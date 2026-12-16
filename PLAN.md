# MhaCake The Adventure: Implementation Plan

Based on the latest `GAME_SPEC.md` (CSC265 final). Section numbers (§) refer to the spec. The game title is **MhaCake The Adventure**; the code namespace and tool menus stay `CakeDog`.

## Project check

| Item | Found |
|---|---|
| Unity version | 6000.6.10f1, matches the spec |
| Packages | Input System 1.20.1, URP 17.6.0, uGUI 2.6.0 (includes TextMeshPro) and 2D Tilemap are installed. None need adding. |
| Cinemachine | Not installed, so we write a small follow camera |
| Settings | New Input System active, text serialization, visible meta files. Product Name is already "MhaCake The Adventure". |
| Layers | None of the game layers exist yet |
| TMP Essential Resources | Not imported; the setup tool will handle it |
| Git | You are setting up the repository yourself. `.gitignore` is not touched by this project's tools or by me. |

## Milestones (§13)

| # | Build | Test |
|---|---|---|
| **1a** | `Tools > Cake Dog > Build All` (project setup, layers, placeholder art, sprite import, animators, asset catalog, animation-preview test scene), managers, input. **Stop here for your test.** | Run Build All; open the preview scene and step through all 14 Creampup animations; check the timer, F3 overlay and fade |
| **1b** | Creampup movement and climb, Pixel Perfect Camera follow with level bounds, all animation states, ASCII test room. **Stop here for your test.** | Move, jump, dash and climb in the test room |
| 2 | Punch, pogo, shoot, sugar, medicine flasks, hurt and death, campfires (light, rest, refill, save, enemy respawn), Defeat Screen and retry, HUD, training dummy | Rest, die, retry; confirm state is restored and the dummy respawns |
| 3 | **3a** (stop for your test): 45° slopes, snail, bee, beetle in the test room. **3b part 1** (stop for your check): **HD art switch** in the test room (camera, import settings, real tiles, 22.5° slopes, prefabs with real art, Tile Palette, HUD icons, Meadow deco and backgrounds; see "Art pipeline switch" below). **3b part 2** (steps 2a, 2b, 2c; stop after each): **Bake ASCII Level to Scene**; zone triggers (title card, ambient, difficulty, background); the **Outdoor** scene with the **Cookie Meadow** zone playable, tutorial signs | Part 1: the art checklist below. Part 2: play Cookie Meadow, time it with F3, check crumbs per run; resting is blocked near enemies; paint a tile and drag a prefab in, and it works on Play |
| 4 | In steps 4a, 4b part 1, 4b part 2, 4c, 4d, stop after each (see "Milestone 4" below; re-planned Dec 15 for the new world). Hazards, bounce pads, melting platforms, ropes, rat guard (4a); Cookie Meadow re-dressed as the **Dessert Forest**; the **Town** zone above it with its shortcut and the castle gate; the **Castle** scene: three floors with their own camera bounds, floor doors, the floor 2 → 1 shortcut, the Gummy Bear on floor 3 | Climb the whole Outdoor map; walk the Castle floors; one-button test on the elite |
| 5 | Uncle Scoop and the shop in the Castle Hall, the **Boss Room** scene, King Cheddar; then Uncle Scoop's pity stock | Both phases, stagger, heal windows; each pity tier using a debug key for boss deaths |
| 6 | Main menu (Continue, New Game, How to Play, Quit), pause, **save to disk (§15)**, 3 cutscenes, Win Screen, transitions, Build Settings, campfire fast travel (Outdoor and Castle Hall), Assist Mode with the "+3 boss deaths" button. **Menus, HUD and screens become real Canvas objects saved in their scenes** (see "Editable UI" below) | Full run from menu to credits; quit and Continue; travel between campfires; F9 level select; open each menu scene and the HUD prefab in the editor without pressing Play |
| 7 | Ambient, SFX, music with fight-layer crossfade and boss music | Each area and fight transition |
| 8 | Polish, acceptance tests (§4, §7), Assist Mode check, playtime report, Windows build | Spec checklist (§0) on the build |

After each milestone: no Console errors, `Assets/README_SETUP.md` updated, and a summary of what was added, which menu items to run, and how to test.

SFX calls go in as each feature is built and stay silent until Milestone 7. Testing happens in Play mode, with Console errors pasted back for fixing.

## Where each spec feature goes

| Feature | Spec | Milestone |
|---|---|---|
| Title: Product Name and window title | Intro | 1a |
| Title on the main menu | Intro, §9 | 6 |
| `rest` animation (14 Creampup animations) | §2, §5 | 1a (art and animator), 1b (state) |
| F (Jelly Bomb) and G (Meteor Sprinkle) input actions | §2 | 1a (actions), 5 (behavior) |
| Persistent data shape: campfire snapshot, progress that survives retries | §3 | 1a (classes), 2 (use), 5 (pity use) |
| Campfires: lighting, "CANDLE LIT" banner, resting, enemy respawn, Stand up, retry rules | §5 | 2 |
| Blocking rest near or aggroed enemies | §5 | 2 (distance), 3 (aggro) |
| Medicine flasks and refill pickups | §5 | 2 |
| `campfires.json` | §2, §5 | 2 |
| Bigger Pouch replaces buying medicine | §8 | 5 |
| King Cheddar: 70 HP, 2-heart phase 2 attacks, Boss Room 48 × 18 with following camera | §7 | 5 |
| Zone difficulty: Meadow ×0.8 / 0.5 s, Cave ×0.9 / 0.45 s, Approach ×1.0 / 0.4 s, Castle Hall ×1.0 / 0.4 s | §6 | 3 (system + Meadow), 4 (Cave, Approach, Hall) |
| Crumb balance: about 150 per Cookie Meadow run, about 350 for the whole Outdoor map | §8 | 3 (drops), 4 (rest of Outdoor), 5 (prices) |
| Visual level editing: Tile Palette, entity prefabs, Bake ASCII Level to Scene, Build All never overwrites a gameplay scene | §3 | 3 |
| Zone triggers: title card, ambient, difficulty | §6 | 3 |
| HD art pipeline: no Pixel Perfect Camera (ortho 5.625), PPU 128 / Bilinear imports, backgrounds `_hd` at PPU 64 | §2, §2a | 3b |
| Real tiles (RuleTile 4-neighbour mask, 4 px gutter slicing), objects, items, HUD icons, Meadow deco, parallax backgrounds | §2a, `Docs/Art/` | 3b (Meadow), 4–5 (rest) |
| 22.5° slopes (`[[` / `]]`) and slope feet | §2a, §3 | 3b (test room first) |
| One sorting-order table; pickup sprite and `fx_sparkle` duplicates resolved | §2a | 3b |
| Integrate art-side scripts: `ParallaxLayer`, `ParallaxGroup`, `DecoSway`, `PickupBob` | §2a | 3b |
| 2 one-way shortcuts, castle door | §6 | 4 |
| Uncle Scoop in the Castle Hall beside the throne-room doors | §8 | 5 |
| Pity stock: Glove, Jelly Bomb, Cream Shield, Meteor Sprinkle, half price, "!" marker, HUD icons | §8, §12 | 5, after the fight works |
| Main menu: Continue, New Game with overwrite confirm | §9 | 6 |
| Save to disk | §15 | 6 |
| Campfire fast travel | §5 | 6 |
| Assist Mode and "+3 boss deaths" button | §14 | 6, checked in 8 |
| Campfire crackle and new sound hooks | §11 | Hooks in 2 and 5, audio in 7 |

## Folder and file structure

```
PLAN.md
GAME_SPEC.md
Assets/
  README_SETUP.md
  Scripts/
    Core/       GameBootstrap, GameState, CampfireSnapshot, PersistentProgress, SceneFlow,
                AudioManager, GameTimer, GameInput, DataLoader, AssetCatalog, Layers,
                AnimPreview                                                     (1a)
                SaveData, SaveSystem, AssistMode                                (6)
    Player/     PlayerController, PlayerStateMachine, PlayerStates, PlayerMotor,
                PlayerCombat, PlayerHealth, Hitbox, BarkWave, JellyBomb,
                MeteorSprinkle, CreamShield
    Enemies/    EnemyBase, SoldierSnail, MercenaryBee, BitterBeetle, RatGuard,
                CoffeeBean, DropTable
    Bosses/     BossBase, GummyBear, KingCheddar, BossAttacks, CheeseWheel,
                CheeseChunk, Shockwave, FloorMarker, ArenaController
    Level/      GameCamera (1a), CameraFollow, LevelLoader, LevelBootstrap, LevelRuntime,
                DifficultyConfig, ZoneTrigger, PlayerStart, CameraBounds, GroundProbe,
                Campfire, Pickup, Hazard, BouncePad, MeltingPlatform, LockedGate,
                Shortcut, TutorialSign, SceneDoor, Merchant
    UI/         DebugOverlay (1a), UIFactory, HUD, BossHealthBar, Popup, CandleLitBanner,
                RestMenu, TravelMenu, MainMenu, ConfirmDialog, HowToPlay, PauseMenu,
                LevelSelect, ShopUI, DefeatScreen, WinScreen
    Cutscenes/  CutscenePlayer, CutsceneData
  Editor/       BuildAll, ArtCatalog, EditorUtil, ProjectSetup, LayerSetup, PlaceholderArt,
                SpriteImportSetup, AnimatorGenerator, CatalogGenerator,
                SceneGenerator                                                  (1a)
                TileGenerator (1b), PrefabGenerator, PaletteGenerator, LevelBaker (3)
  Scenes/       Dev/AnimPreview, Dev/TestRoom; MainMenu, Outdoor, CastleHall, BossRoom,
                Cutscene, DefeatScreen, WinScreen (generated once; gameplay scenes are
                then edited by hand and never overwritten by Build All)
  Shaders/      SpriteFlash.shader (3)
  Prefabs/      (generated: entities to drag into scenes)
  Art/          Sprites/<Character>/ (placeholders until drawn), Animations/<Character>/,
                Tiles/, Backgrounds/, Deco/, Objects/, Items/, UI/Icons/, UI/HUD/, Panels/
Docs/Art/       TILESET.md, BACKGROUNDS.md, DECO.md, OBJECTS.md, ITEMS.md (the team's art docs)
  Audio/        Ambient/, Music/, SFX/
  Resources/
    AssetCatalog.asset                                                 (generated)
    Data/       levels/testroom.txt, levels/outdoor.txt, levels/castle_hall.txt,
                levels/boss_room.txt (drafts),
                cutscenes/intro.json, cutscenes/boss_intro.json, cutscenes/ending.json,
                tuning.json, difficulty.json, shop.json, signs.json, campfires.json,
                strings.json, credits.json
```

All code is in the `CakeDog` namespace. `GAME_SPEC.md` now sits in the project root.

## Spec problems and decisions

| # | Issue | Status |
|---|---|---|
| 1 | Playtime too close to the limit | **Fixed in the spec:** Outdoor ~13 min (meadow 5, cave 5, approach 3), Castle Hall 2–3, boss 3–4; aim for 18–20 minutes before retries |
| 2 | Phase 2 heal window: a 30% cut to Retreat & Toss gives 1.05 s, under the required 1.3 s | Retreat & Toss keeps its 1.5 s window in phase 2 |
| 3 | Dash covers about 40 px, a wide boss can't be passed | Boss damage boxes may be narrower than the sprite. **If they look much smaller in playtests, increase dash distance instead of shrinking them further.** |
| 4 | Boss "open up" windows | Bosses can be hit at any time except during the roar; attack pressure makes hitting outside punish windows risky |
| 5 | One-button test | **Fixed in the spec:** left/right plus exactly one other key (jump and dash count). Mashing punch with only left/right must fail at the Gummy Bear. Assist Mode off. |
| 6 | Assist Mode can't show the pity stock quickly | **Added:** a "+3 boss deaths" button in the Assist Mode pause menu |
| 7 | No save to disk | **Added as §15** (JSON in `Application.persistentDataPath`), built in Milestone 6 |
| 8 | UI built only at runtime can't be seen or edited in the editor | **Your change (Dec 7):** in Milestone 6 the menus, HUD and screens become real Canvas objects saved in scenes and prefabs ("Editable UI" below). Spec §2 (workflow rule 1) and §13 are updated to match |
| 9 | Sugar carried over after rest | **Your change (Dec 7):** rest and retry reset sugar to 0 and refill medicine; only crumbs and golden cherries carry over. **Done and tested (Dec 7).** Spec §3 and §5 are updated to match |
| 10 | Lighting a candle reset sugar (it counted as a rest) | **Your change (Dec 7):** lighting only makes the candle the checkpoint (snapshot saved, Retry returns there); no heal, refill, sugar reset or enemy respawn. Spec §5 and §15 updated |
| 11 | A hand-dug hole cost no heart (falling out of the level just respawned) | **Your change (Dec 7):** falling below the level counts as a pit, 1 heart every time, back to safe ground. The flicker exemption is gone |

## Editable UI (Milestone 6, added Dec 7)

Today the HUD, rest menu, Defeat Screen and the like are built from code when the scene starts, so nothing shows in the editor until Play. In Milestone 6 they become real objects:
- **Scenes with their own Canvas:** `MainMenu` (title, Continue / New Game / How to Play / Quit, confirm dialog, how-to-play panel), `DefeatScreen`, `WinScreen` (play time, credits scroll). A setup tool builds each Canvas once with the current layout and saves it in the scene; after that the scene is the source of truth, like the gameplay scenes: Build All **never overwrites** a menu scene that exists. (Today Build All regenerates `DefeatScreen.unity` every run; that stops.)
- **Prefabs for UI that appears in many scenes:** `HUD` (hearts, sugar, flasks, currency, boss bar, sign box, banner, popups, dim), `PauseMenu`, `RestMenu` / `TravelMenu`, `ShopUI`. Each gameplay scene (Outdoor, Castle Hall, Boss Room, test room) holds one instance of the HUD and pause prefabs; the bootstrap uses the one in the scene and only instantiates the prefab if none is there.
- **Scripts bind instead of build:** `HUD`, `MainMenu`, `DefeatScreen` and the rest get `[SerializeField]` references to their Text/Image/Button objects and only fill and show them at runtime. Layout, fonts, colours and icon sizes are then changed in the Inspector, not in code.
- **Texts still come from data files** (spec §2): labels that are game text are filled from the JSON at runtime; the saved scene shows placeholder text.
- The UI prefabs are generated once and then edited by hand like the scenes. Re-generating one is a separate menu item that asks first.

## Smaller choices

- **Tuning:** values live in `tuning.json`, so re-running setup never overwrites balance changes.
- **Art safety:** the placeholder generator only creates missing PNGs and never overwrites real art.
- **Sprite strips:** frames are square, so frame width equals the PNG height. **HD now (PPU 128): 128×128** for 1-tile characters, **256×256** for the bears, King Cheddar and Uncle Scoop (was 16 / 32 px). Characters use a bottom-centre pivot. Object and item pivots follow `Docs/Art/OBJECTS.md` and `ITEMS.md`.
- **Audio:** a generated catalog references the clips in `Assets/Audio` by file name; re-run `Build All` after adding files.
- **Level maps:** a few extra map characters mark arena bounds; zones are rectangles declared in the draft's header (see Milestone 3).
- **Scene starts:** Picnic Blanket sits at the Outdoor start and Castle Gate just inside the Castle Hall entrance, so arriving lights them and saves.
- **Castle Hall:** Castle Gate is on the path before the Gummy Bear and Uncle Scoop, so it is lit before any purchase. Their interact ranges don't overlap.
- **Shop:** the flask from Bigger Pouch arrives filled. Half price rounds up (Peppermint costs 2 cherries).
- **Pity items:** pogo counts as a punch for the Glove. Thrown Jelly Bombs are saved at once. A hit blocked by the Shield does no damage or knockback and doesn't cancel healing.
- **Meteor:** the once-per-attempt use is spent only when the meteor falls. It can't be started during the roar, and it staggers once and resets the stagger counter.
- **Boss intro:** the Boss Room loads after the cutscene. The "seen" flag survives retries, so it doesn't replay.
- **Save timing (my addition, say no to drop it):** besides rest, shop close and level start, the game also saves when `bossDeaths` changes, so quitting from the Defeat Screen doesn't lose a death.
- **Iris wipe:** the optional circular transition is left for Milestone 8; the fade comes first.

## Status

| Milestone | State |
|---|---|
| 1a Tooling | **Done**, tested in Unity |
| 1b Movement | **Done**, playtested in the test room; your feedback below is applied |
| 2 Combat core | **Done**, playtested in the test room; all feedback below is applied and tested (including walking while drinking and the pogo refilling both double jump and air dash) |
| 3 Enemies + Outdoor part 1 | **3a done and tested**, including the last feedback round (punch-only knockback, slower beetle). **3b part 1 done and tested (Dec 7):** HD art switch in the test room, the test room as a baked scene (re-baked by Build All, read on Play like the real scenes, one Creampup and one following camera), and the sugar reset on rest and retry (see "Done in 3b part 1" below). **Now: 3b part 2** in steps 2a, 2b, 2c (see below); **2a, 2b and 2c done and tested (Dec 7)**; 3b is complete (see "Done in 3b part 2c") |
| 4 Outdoor part 2 + Castle | **4a done and tested (Dec 13)**, also after the Creampup rename. Cleanup pass and rope clean-bake fix done (committed Dec 13 as "Fix before 4b"). Art and enemy changes before 4b (Soldier Snail, HP rebalance, cherry shot, green medicine, die animations) coded and committed (Dec 15). **Re-planned for the new world (Dec 15): Dessert Forest + Town outdoors, a 3-floor Castle** (see "Milestone 4"). Plan approved Dec 15 (river, ropes and jelly pads go to the Town). **4b part 1 (Dessert Forest re-dress) done and tested (Dec 15)** (see "Done in 4b part 1"). You moved `BG_Meadow` in the scene by hand (still plays correctly). 4b part 2: the first Town (drafted above the Forest) was baked and playtested Dec 15, then **re-planned the same day: the Town is built by hand to the right of the Forest**. Tools coded (see "4b part 2, re-planned"); **you built the Town by hand; 4b part 2 done and playtested (Dec 16)**: 4:08 for the whole Outdoor, 205 crumbs, 4/4 golden cherries, 0 deaths (see "Done in 4b part 2: the hand-built Town"). **Next: 4c (Castle floors 1-2), plan proposed, waiting for your OK.** 4c, 4d not started. The old Chocolate Cave / Castle Approach plan is dropped |
| UI pass (Dec 16, taken early from 6) | **Step 1 done and tested** (main menu, Options, pause, `settings.json`). **Score system** (your request after step 1, spec §12a) coded, compiled outside Unity, waiting for your test. **Step 2: save to disk (§15)** after that test (see "UI pass" below). 4c waits behind it |
| 5 to 8 | Not started |

### Art pipeline switch (Dec 2026, from the team's art chats) — part of 3b

The team replaced pixel art with **soft pastel HD low-poly art** and produced real tiles, Meadow deco, gameplay objects, items, HUD icons and parallax backgrounds. Their docs are in `Docs/Art/`; spec §2 and §2a are updated and decide any conflict.

**Findings from the file check (before coding)**
- All art files are in `Assets/Art/` and their pixel sizes match the docs, gutters included. Only the `_hd` backgrounds exist (no pixel v1).
- **Gameplay numbers don't change.** The HD camera size (5.625) equals the old pixel camera's, and 1 unit is still 1 tile. Speeds, hitboxes and enemy values stay in game px (`Tuning.PixelsPerUnit = 16`); only the art import PPU becomes 128 (`ArtCatalog.PixelsPerUnit`).
- **22.5° slopes should work without controller changes:** their normal (y ≈ 0.92) is below `FlatNormalY` (0.995), so it counts as a slope, and above `MinWalkableNormalY` (0.6), so it is walkable. Slope handling reads normals, not tile names. Confirmed in the test room.
- **Old pixel placeholders would block the new ones** (the generator never overwrites). Fix: a placeholder strip still at the old 16/32 px frame size is regenerated. No real character art exists yet, so nothing real can be hit.
- `DECO.md`'s "known issue" (Meadow ground too close to Creampup's colour) is already fixed by `TILESET.md` v2; ignored.

**Review of the 4 art-side scripts**
| Script | Problem | Fix |
|---|---|---|
| `DecoSway` | Loops frame strips, but `DECO.md` v2 says it rotates around the bottom pivot and there are no strips | Rewrite as a rotation sway: angle, period, random phase/speed (flowers 4°/2.4 s, grass 2.5°/2.0 s) |
| `ParallaxLayer` | Snaps to 1/16 unit, so layers jitter by 4 screen px under the smooth camera | No snapping by default; the 16 px scale stays only for `screenOffset` |
| `ParallaxLayer` | Bottom extension is 480 texels, so at PPU 64 it is 4× shorter (7.5 tiles) and hills can end when climbing | Extension length set in tiles |
| `ParallaxLayer` | Finds `Camera.main` only once in `Start`; our camera is built at runtime | Look it up again until found |
| `ParallaxLayer` | Bilinear filtering can leave a hairline seam between wrapped copies and the bottom strip | Overlap them by a hair |
| `ParallaxGroup` | During a crossfade both skies are half transparent, so the camera's clear colour shows through | Fade only the layers above the sky |
| `PickupBob` | Saves its rest position in `Awake`, before a spawned pickup gets its position | Save it in `Start` |

**3b part 1: art switch in the test room. Stop here for your check.**
1. **Camera:** no Pixel Perfect Camera; plain orthographic camera, size 5.625; follow and shake without pixel snapping.
2. **Import settings by folder:**
   - `Tiles/` and `Objects/` strips sliced with the gutter (Offset 4×4, Padding 8×8); slope slices get the physics shapes from the `TILESET.md` table.
   - Deco: bottom pivot. Items and HUD: centre pivot. Objects: pivots from `OBJECTS.md`.
   - Backgrounds: PPU 64, Full Rect.
   - Everything else: PPU 128, Bilinear, no mips, Clamp.
   - Character placeholders regenerated at 128 px frames (bears, King Cheddar, Uncle Scoop at 256 px).
3. **Tiles (`TileGenerator`):**
   - A `GroundRuleTile` per zone (4-neighbour mask, random fill/top variants). Slopes, feet (and later hazards) of any zone count as solid, so zone borders join cleanly.
   - Slope and foot tiles (slopes Collider Type Sprite, feet Grid).
   - One-way left/middle/right/single, chosen by neighbours.
   - Ladder and ladder top, rope pieces, spikes, animated river, jelly pad and melting platform (generated now, used in Milestone 4).
   - A generated Tile Palette.
4. **Test room loader:**
   - `[[` / `]]` for 22.5° slopes.
   - Feet under every 45° slope tile and under each 22.5° low cell (the slope's frosting dips into the cell below); only replaces a `#`, warns otherwise.
   - One-way trigger strip lined up with the top of the wafer art.
   - Ladder grab width measured from the new ladder rails.
   - Ladder top piece in the `=` cell behind the wafer (where the ladder is drawn today).
5. **Prefabs (`PrefabGenerator`):**
   - Campfire: unlit, ignite (once, 12 fps), lit loop (10 fps), pulsing glow child at (0, 2.03); collider from `OBJECTS.md`.
   - Sign with its text.
   - Crumb, golden cherry and medicine pickups with the `ITEMS.md` sprites, `PickupBob` and glow tints (no glow on crumbs).
   - Snail, bee, beetle.
   - All 14 Meadow deco pieces (`DecoSway` on flowers and grass).
   - A `BG_Meadow` parallax group.
   - The test room spawns these same prefabs.
6. **Sorting:** one table (spec §2a). Tilemaps 0 (ladder tilemap −1, behind the wafer), pickups +2 (glow +1), Creampup and enemies +3 (were +10 and +5).
7. **HUD:** heart, flask and sugar-cube icons, crumb and cherry icons. The canvas reference is 640×360, so the doc's 48/48/32 px become 24/24/16.
8. **FX:** one-shot sparkles use `fx_sparkle_strip`; particle bursts use the white `fx_sparkle` (tinted).
9. **Test room content:** a 22.5° section (hill, valley, 22.5° joining 45°, a snail patrolling it), a sign, Meadow deco from `@deco` lines in the map header, the Meadow backgrounds.

**Part 1 check:**
- Smooth picture with no jitter; parallax scrolls and wraps.
- No seams at tile edges, corners and slope feet.
- On 22.5° slopes: walk, stand still, dash, run down; the snail turns only at real walls and ledges.
- One-way wafer and ladder line up with their art.
- The campfire lights up (ignite, then lit loop, glow).
- Pickups bob and glow; flowers and grass sway.
- HUD icons show.

**3b part 2: three steps, with a stop for your test after each** (split Dec 7):

| Step | Build | Your test |
|---|---|---|
| **2a** | `LevelRuntime`, `PlayerStart`, `CameraBounds` ready for hand-edited scenes: the camera area is separate from the level size (the pit-fall height comes from the painted tiles); several tilemaps per layer are read; a hand-painted ladder under a wafer reaches up by itself; setup mistakes are reported in the Console; a campfire dragged in by hand gets its own id; `PlayerStart` and `CameraBounds` become prefabs, with drag handles on the camera area | In the baked test room: it plays as before; paint tiles, drag prefabs, move the start, resize the camera area |
| **2b** | Zone triggers (`ZoneTrigger` prefab): title card on first entry, ambient switch, difficulty for the enemies inside, `ParallaxGroup.ShowOnly`. Two zones in the test room | Walk back and forth between the two zones |
| **2c** | `LevelBaker` bakes one zone at a time (slope feet, the zone's background group); the Outdoor scene with Cookie Meadow baked and playable (tutorial signs, new campfire names), tuned and timed; a guide to painting tiles and placing prefabs | Play and time Cookie Meadow; paint a tile and drag a prefab in |

**Done in 3b part 2c (tested Dec 7, including the candle and pit changes)**
- `Tools > Cake Dog > Bake ASCII Level to Scene`: one button per zone (`BakeLevelWindow`, `LevelBakerZones`). A zone's content sits under `Zone_<id>`; tilemaps, `PlayerStart` and `CameraBounds` are shared. Re-baking asks first.
- `levels/outdoor.txt`: Cookie Meadow, 200 x 34. It holds only the Meadow rows for now; the Cave and Approach rows and `@zone` lines are added above them in Milestone 4 (y counts from the bottom, so the Meadow doesn't move). This replaces the earlier "solid rock" placeholder idea.
- Pits: `Pit` prefab (`@pit` in drafts), 1 heart and back to the last safe ground; no extra heart if a hit just knocked him in.
- `campfires.json` and `signs.json`: `outdoor` and `castle_hall` names, with a `zone` per entry.
- Fixed: all enemy prefabs had 2 HP and 3 crumbs. Now snail 2 HP / 3, bee 2 / 4, beetle 3 / 5.
- Meadow content: 12 snails, 6 bees, 45 crumb pickups (about 150 crumbs in all), 2 golden cherries, 1 medicine, 2 candles, 10 signs.

Done early (during part 1):

5. **Test room as a baked scene** (Dec 7, **done early**, replaces the "Preview Test Room" menu): Build All bakes `testroom.txt` into `TestRoom.unity` every run (`Editor/LevelBaker.cs`, called by `SceneGenerator`), so the room is visible as soon as the scene is opened. On Play, `LevelBootstrap` + `LevelRuntime` read the scene (tilemaps by layer, one-way strips and ladder zones from painted tiles, bounds from `CameraBounds`, `PlayerStart`) like the real scenes will; the baked scene holds level content only, and the bootstrap creates the camera, Creampup, HUD and EventSystem once each (never a second copy); no ASCII at runtime. The runtime `EntitySpawner` is gone; dummies are prefabs (`Prefabs/Dev`). Part 2 extends `LevelBaker` with zones for the Outdoor scene, which is baked once and never overwritten.
6. **Sugar and medicine on rest and retry** (added Dec 7, your rule; **done early and tested**): only **crumbs and golden cherries** carry over.
   - **Resting** (and later arriving by fast travel): hearts full, medicine flasks full, **sugar reset to 0**. Lighting a candle no longer counts as a rest (your change, Dec 7): it only saves the checkpoint.
   - **Retry after death:** hearts full, flasks full, **sugar 0**; crumbs, cherries, upgrades and collected pickups as they were at the last rest (as now).
   - Code (done): `Campfire.ApplyRest` and `CampfireSnapshot.ApplyTo` set sugar to 0, and the snapshot no longer stores sugar.
   - Spec §3 and §5 are updated to match.
- Deco isn't in the ASCII drafts; the team drags deco prefabs in after baking.

**Done in 3b part 1 (tested, Dec 7)**
- **Camera:** `GameCamera` is a plain orthographic camera (size 5.625); `CameraFollow` and the shake no longer snap to pixels; Creampup's slope offset isn't rounded either.
- **Import:** `SpriteImportSetup` now sets every folder under `Assets/Art` (table in `README_SETUP.md`); per-file numbers from the art docs live in `Editor/ArtSpecs.cs`.
- **Placeholders:** drawn at 16/32 px and scaled up 8× to 128/256 px frames; old pixel placeholders are redrawn, real art never touched.
- **Tiles:** `GroundRuleTile` and `GroundPieceTile` (runtime classes), `TileGenerator` builds them into `Art/Tiles/Generated`, `PaletteGenerator` builds the "CakeDog Tiles" palette.
- **Loader:** `[[` / `]]`, slope feet (warns when a slope has no `#` under its low end), ladder grab width 0.75 tile (measured from the rails), `@deco` header lines.
- **Prefabs:** `PrefabGenerator` builds Campfire, Sign, the three pickups, the three enemies, the 14 Meadow deco pieces and all five background groups (BG_Meadow, BG_Cave, BG_Approach, BG_Hall, BG_Boss), plus the two test dummies. The test room is baked from them as linked prefab instances.
- **New runtime pieces:** `SortOrder` (the one table), `SpriteStripPlayer`, `Fx` (sparkle strip + tinted particle burst), `TutorialSign` + `signs.json` (test room sign and the nine Meadow tutorial texts for part 2), `AssetCatalog` prefab and sprite lookups.
- **HUD:** heart, sugar-cube and flask icons, crumb and cherry icons with numbers, and a sign text box.
- **Art scripts:** fixed as listed in the review table above.
- **Test room:** 161 tiles wide; a 22.5° section past the old right wall (ramp, hill, valley, 22.5° joining 45°, two snails), a sign by the first candle, 15 `@deco` lines.
- Both assemblies were compiled outside the editor with Unity's own Roslyn compiler: no errors, no warnings. Not yet run inside Unity.

**Choices made while coding (say if you want any changed)**
- **Ladder hooks in front of the wafer.** The ladder-top art has its hooks at the top of the cell, so the ladder tilemap draws over the wafer (wafer tilemap −1, ladder 0) instead of behind it as planned. One number to flip back.
- **Object strips without an Animator.** The campfire's ignite/lit strips and the sparkle use `SpriteStripPlayer`; the Animator rule stays for character sprite sheets.
- **Rest spot.** The real candle is 1.5 tiles wide, so Creampup arriving at a campfire (retry, later fast travel) sits 1.1 tiles to its left, facing it.
- **Interaction stays distance-based.** Campfire and sign use the existing distance checks rather than trigger colliders; pickups get their trigger circle from `ITEMS.md` but still collect by distance, as before.

**Notes for part 2 and later**
- Re-saving a prefab keeps its GUID, but check in part 2 that per-instance Inspector values on placed prefabs survive a Build All (the generator rebuilds prefab contents).
- `TILESET.md`'s "hazard cells count as solid for the ground rule" needs a cross-tilemap check (hazards are on their own tilemap); Milestone 4, when spikes and rivers are placed.
- The `campfires.json` level names (`level1`…) are still the old ones; part 2 renames them for `outdoor` and `castle_hall`.

**Deleted before coding (approved; restorable from git)**
- The 15 old pixel tile PNGs and their Tile assets in `Art/Tiles/`.
- The placeholder object sets that now have real art: `crumb`, `cherry`, `medicine`, `campfire` (strips in `Art/Sprites/Objects/` plus their clips and controllers in `Art/Animations/Objects/`).
- The placeholder `fx_sparkle` strip and clip. Its state in `fx.controller` is empty until the animator generator runs again in part 1.
- Part 1 is coded, so Build All no longer recreates these placeholders.

**Conflicts resolved (spec §2a)**
- Pickup sprites: the ITEMS.md set is used; OBJECTS.md's duplicate crumb/cherry/medicine sprites are not.
- Two files named `fx_sparkle.png`: the white ITEMS particle is used; the OBJECTS strip becomes `fx_sparkle_strip.png` if kept.
- Sorting: ITEMS.md and OBJECTS.md disagreed on pickups vs. Creampup; Creampup is now above pickups (+3 vs. +2) and below foreground grass (+5).
- One-way platforms keep the code trigger strip, lined up with the top of the wafer art (TILESET.md's `PlatformEffector2D` note is ignored).

**To check during 3b**
- The four art-side scripts were never compiled; review and fix them.
- Background vs. ground contrast with the new tile colours (Chocolate Cave especially).
- Creampup readable in front of every ground colour.

### Done in Milestone 1a
- `Tools > Cake Dog > Build All`: project setup (title, 1280x720 window, folders, TextMeshPro essentials), layers, placeholder art, sprite import, animators, tiles, asset catalog, dev scenes, and a font metadata fix for the TextMesh Pro `LiberationSans.ttf` warning.
- Managers: `GameState` (with campfire snapshot and retry-surviving progress), `GameTimer` with the F3 overlay, `SceneFlow` fade, `AudioManager`, and all input actions including F and G.
- AnimPreview scene for checking every animation.

### Done in Milestone 1b
- Creampup: walk, jump with coyote time and jump buffer, dash (0.6 s cooldown, one air dash, invincible), ladder climbing, and all 14 animation states (combat ones are placeholders on debug keys 1–8).
- Pixel Perfect camera follow with look-ahead and level bounds.
- ASCII level loader for `#`, `=`, `H` and `P`, plus the TestRoom scene and map.

### Changed from your playtest feedback
- **Jump:** fixed height (52 px) plus a **double jump** (42 px, 80% of a jump) instead of hold-for-higher. The spec (§2, §5) is updated.
- **Pink platforms:** 3 px strip. Standing, landing and dropping through them are handled in code, not by physics, which fixed the slow sinking, the blinking after a dash, and getting stuck against a tile beside a platform. A landing assist lifts Creampup on when his feet are up to about 5 px inside the strip.
- **Drop down:** tap S on a pink platform to fall straight through it, with no hop. It does nothing on solid ground and climbs down at a ladder top.
- **Ladders:** the art reaches up behind the pink strip, and the grab zone is narrowed to the rails, with Creampup needing to be roughly in front of the ladder.
- **Test room:** the zig-zag pink platforms are 3 tiles (48 px) apart.
- **Ladder rule kept as is:** every ladder needs a `=` directly above its top tile (documented in `README_SETUP.md`).

### Notes for later milestones
- Creampup is built in code (`PlayerFactory`), not a prefab, so `PrefabGenerator` isn't needed yet.
- Ladders are one trigger box per vertical run, and pink platforms are trigger boxes, not trigger tilemaps.
- Physics ignores pink platforms, so **enemies in Milestone 3 need the same platform check** as Creampup.
- The test room was built for the old jump. Levels 1–3 will be sized around the double jump.
- Player scripts: `PlayerState`, `PlayerController`, `PlayerFactory`. Tuning: `Tuning` and `Resources/Data/tuning.json`.

### Done in Milestone 2
- **Punch:** 2-hit combo with a 0.3 s recovery that mashing can't skip, +1 sugar per hit, light recoil, hit-stop and screen shake. Creampup moves at 40% speed while punching or shooting on the ground.
- **Pogo:**
  - **Trigger:** in the air, J or left click with an enemy up to 2 tiles below (20 px wide check) becomes a downward punch on its own. An enemy at Creampup's height gets a normal forward punch. Holding S/Down + J still forces a pogo.
  - **Hit:** the downward hitbox is 12 px wide and reaches about 14 px below his feet, live for 0.35 s, so it connects a little before his feet touch the enemy.
  - **Bounce:** a hit bounces Creampup up 80% of a jump, gives back both the double jump and the air dash (made easier after playtests; the 0.6 s dash cooldown still applies) and clears the punch recovery, so pressing J again on the way down chains pogos. Each hit gives +1 sugar like a punch.
  - **Miss:** a pogo that hits nothing has a 0.2 s recovery before the next punch.
  - **Tried and reverted:** a "stomp" version that only hit when his feet reached the enemy's head and then set him on it. It felt too strict.
  - Tuning (`combat` block): `pogoAutoWidthPx`, `pogoAutoDepthPx`, `pogoReachPx`, `pogoWidthPx`, `pogoTime`, `pogoHeightFraction`, `pogoMissRecovery`.
- **Bark wave:** 3 sugar, 2 damage, straight shot that stops at walls.
- **Medicine:** R, 0.8 s drink, +1 heart, 2 flasks refilled at campfires. Creampup walks at half speed and can do a low jump while drinking; a hit cancels it and the flask is lost.
- **Hurt and death:** −1 heart, knockback, 1 s flicker; at 0 hearts the die animation, then the Defeat Screen.
- **Campfires:** touching an unlit one lights it ("CANDLE LIT", yay) and counts as a rest; E at a lit one rests (dim, refill hearts and flasks, snapshot, enemies respawn, new respawn point), with a Travel / Stand up menu (Travel is greyed out until Milestone 6). Resting is blocked near enemies that block rest.
- **Defeat Screen** scene (generated by Build All): Retry restores the snapshot and puts Creampup resting at the last campfire, or restarts the level if no campfire was lit. Main Menu is greyed out until Milestone 6.
- **HUD:** hearts, sugar in groups of three, medicine, crumbs, golden cherries, message line, interact hint, "CANDLE LIT" banner, floating popups, rest dim.
- **Pickups:** `$` crumb (+2), `*` golden cherry, `m` medicine (refills a flask, stays if flasks are full); collected ids follow the campfire snapshot.
- **Test room:** two candles (start, tower top), a training dummy `d`, a spiky dummy `z` that hurts on touch, crumbs, a cherry and a medicine bottle. The old debug keys 1–8 are gone.
- **Mouse:** left click punches, right click barks.
- New code: `PlayerCombat`, `PlayerHealth`, `BarkWave`, `Damage` (hit interfaces, `EnemyRegistry`), `HitStop`, `SpriteFactory`, `CampfireData`, `Campfire`, `Pickup`, `TrainingDummy`, `EntitySpawner`, `UIFactory`, `HUD`, `MenuList`, `MenuItemView`, `RestMenu`, `DefeatScreen`. Data: `campfires.json`, `combat` block in `tuning.json`.

### Milestone 2 feedback applied
- **Sugar Heal removed** (Q key gone). Sugar now only pays for the bark wave; medicine flasks are the only heal outside campfires. The spec (§2, §4, §5, §6, §7, §8, §11, §12, §13) is updated.
- **Lighter punch recoil:** a connecting punch pushes Creampup back about 3 px over 0.06 s (was 6 px over 0.08 s). Set `recoilPx` to 0 in `tuning.json` to turn it off.
- **Easier pogo:** no need to hold Down any more; see the Pogo entry above for how it works now. The downward hitbox stays live 0.35 s (was 0.28 s).
- **Pogo refills:** a pogo hit first gave back only the air dash, then (one playtest) only the double jump; it now gives back both, to make the game easier.
- **Medicine on the move:** while drinking, Creampup walks at half speed (and can turn) instead of standing still; you set `medicineMoveMultiplier` to 0.5. He can do a low jump (55% height) from the ground, which uses up the double jump for that airtime. The drink lasts 0.8 s (was 0.5 s). No attack or dash during the drink.
- **Bug fixed:** a misplaced `else` made Creampup stop dead while drinking, punching or shooting on the ground. Walking at the tuned speeds now works in all three.
- **Mouse:** left click punches, right click barks (J and K still work).
- **Test room:** the second candle moved from the pocket beside the tower to the tower top.

### Notes for Milestone 3
- Real enemies implement `IDamageable` and `IRespawnable` and register with `EnemyRegistry`, like `TrainingDummy`. They set `BlocksRest` and `IsAggroed`, so rest blocking and the fight-music layer work.
- Enemies need the same pink-platform check as Creampup (physics ignores those platforms).
- Each enemy's white hit-flash needs a shader, because their sprites are animated (the dummy just tints a white box).
- Healing comes only from flasks (2 per rest; 3 medicine pickups in the whole Outdoor map, none inside the castle), so enemy damage and pickup placement are tuned with that in mind.
- Pogo refills the double jump and air dash, so enemies over gaps work as stepping stones.
- `d` and `z` are test-only map characters; keep them out of the real scenes.

### Milestone 3, enemies + Outdoor part 1 — 3a done and tested, 3b next (art switch first, see above)

**Done in 3a**
- 45° slope tiles for each theme, with exact triangle colliders made by `TileGenerator`; `/` and `\` in the ASCII loader.
- Creampup on slopes: same speed up and down along the surface, no sliding, snaps down when running down, dash follows the slope. The sprite and animator moved to a `Visual` child that is lowered onto the slope (the physics box rests on its uphill corner).
- `GroundProbe` (shared ground, wall and pink-platform checks).
- `EnemyBase`: hit flash (`Shaders/SpriteFlash.shader`, referenced from the asset catalog), telegraph glow, contact damage, crumbs that fly to Creampup, respawn on rest, aggro for rest blocking and fight music.
- Soldier Snail, Mercenary Bee, Bitter Beetle and `CoffeeBean`; `EnemyFactory` builds them (and will build the 3b prefabs).
- `DifficultyConfig` + `difficulty.json` (meadow, cave, approach, castle_hall); `FightMusic` watcher.
- Test room widened to 125 tiles: slope section (hill, valley, slope into a wall, slope ending at a drop, pink platform beside a slope), two snails, a bee and a beetle.

**3a feedback applied**
- Slopes approved as they are.
- **Knockback on punch, normal enemies only** (second round; tested OK): first every hit (punch, bark, bomb) shoved every enemy, but the bark killed enemies before you could see it, so now a punch shoves a normal enemy about 0.8 tiles away from Creampup over 0.15 s (snails and beetles slide along the ground and stop at ledges and walls; bees drift up and away, then fly back). Bark, bombs and pogo don't shove. Elite enemies and bosses will have `punchKnockback` off. After any hit the enemy can't hurt by touch for 0.4 s. Tunable per enemy: `punchKnockback`, `knockbackDistance`, `knockbackTime`, `touchGraceAfterHit`.
- **Slower beetle:** a shot about every 2.6 s (was 2 s) and a slower bean (65 px/s, was 90). Fields `shotInterval` and `beanSpeedPx`.

**What changes from the old plan.** Levels are no longer built from ASCII every time you press Play. A draft is **baked once** into a real scene (painted Tilemaps + prefab instances), and from then on the team edits that scene in Unity with the Tile Palette and the prefabs. That means:
- Every entity (campfire, sign, pickup, enemy, player start, zone, door) becomes a **prefab** with its settings in Inspector fields, made by a new `PrefabGenerator`. Re-running Build All updates the prefab assets in place (same GUID), so instances in scenes keep working.
- At runtime, `LevelRuntime` reads whatever is in the scene instead of a text file. Pink-platform strips and ladder climb zones are built on Play **from the painted tiles**, with the same rules as now, so painting `oneway` or `ladder` tiles just works.
- The current runtime classes (`Campfire.Spawn`, `Pickup.Spawn`, `TrainingDummy.Spawn`) become plain components that set themselves up in `Awake`, so they work both as placed prefabs and when spawned.
- The **test room stays a runtime ASCII sandbox** (quick for me to change), but it spawns the same prefabs, so there is only one version of each entity.

**Baking zone by zone (my proposal, the main thing to OK).** After a scene is baked it is the source of truth and I can't edit scene files, so a single bake of the whole Outdoor map in Milestone 3 would leave me no way to add the Cave and Approach in Milestone 4 without wiping your edits. So:
- `levels/outdoor.txt` is the full 200 × 100 draft. A header at the top declares each zone as a rectangle, for example `@zone meadow 0 0 200 34 "COOKIE MEADOW" ambient_meadow meadow` (id, x, y, width, height, title, ambient, difficulty key).
- `Tools > Cake Dog > Bake ASCII Level to Scene` offers **one zone at a time**. Baking a zone only touches that zone's rectangle in the tilemaps and its own `Zone_<id>` object (entities are parented under it). Other zones are left alone.
- Re-baking a zone that is already baked asks first ("this replaces hand edits in Cookie Meadow").
- Milestone 3 bakes **Cookie Meadow** only. In Milestone 4 I fill in the Cave and Approach parts of `outdoor.txt` and you bake those two zones into the same scene, keeping your Meadow edits. Rule for the team: don't paint inside a zone that hasn't been baked yet.
- The Castle Hall and Boss Room drafts are one zone each and get baked in Milestones 4 and 5.

**Build order, in two parts with a stop between them** (each step compiles on its own):

*3a — in the test room. **Stop here for your test** before slopes are used in the Outdoor map.*
1. **Slopes:** 45° slope tiles, Creampup on slopes, and a slope section in the test room (details below).
2. Shared enemy pieces: `EnemyBase`, `GroundProbe` (ground check aware of pink platforms and slopes, shared with Creampup), hit-flash shader, crumb drops, `DifficultyConfig`.
3. Soldier Snail (including walking over the test-room slopes), Mercenary Bee, Bitter Beetle (+ `CoffeeBean`), tried in the test room (`a`, `b`, `t`).

*3b — prefabs, baking and Cookie Meadow, after your OK on 3a.*

4. Prefabs for every entity, the generated Tile Palette (slope tiles included), and the runtime switch from "build from text" to "read the scene" (`LevelRuntime`, `PlayerStart`, `CameraBounds`).
5. Zone triggers: title card on first entry, ambient switch, difficulty for the enemies inside the zone.
6. `LevelBaker` and the `Outdoor` scene; Cookie Meadow drafted, baked, playtested and tuned.

**Slopes (45° only)**
- **Tiles:** two shapes, `/` (rising to the right) and `\` (rising to the left), drawn per theme (meadow, cave, castle). Each tile's sprite has a triangle physics shape and the tile uses it as its collider, so slopes merge into the same solid collider as `#` tiles. `TileGenerator` makes them, the Tile Palette includes them, and the ASCII drafts and test room use `/` and `\`.
- **Creampup:**
  - Standing still on a slope: no sliding (gravity and speed are held while grounded on a slope with no input).
  - Walking: the same speed up and down, moving along the slope surface rather than horizontally.
  - Running down: kept glued to the surface by snapping down to the slope each step (no bouncing off), also over the corner where flat ground turns into a downward slope. Jumping or dashing off a ramp turns the snap off.
  - Grounded on a slope counts for jumping, the double-jump refill and coyote time, like flat ground.
  - Dash follows the slope surface up or down.
  - Edge cases checked: slope meeting a flat floor at the top and bottom, a slope ending at a ledge, a slope ending at a wall, and a pink platform next to a slope.
- **Snails:** walk along slopes; they turn only at real walls (a surface steeper than 45°) and real ledges (no ground within one tile down ahead, measured along the slope).
- **Test room:** a new slope section — a hill (up, flat top, down), a valley (down then up), a long slope down into a wall, a slope ending at a ledge, and a slope with a snail patrolling over it. I'll widen the room to fit rather than squeeze it into the existing part.

**New and changed files**
- `Scripts/Enemies/`: `EnemyBase`, `SoldierSnail`, `MercenaryBee`, `BitterBeetle`, `CoffeeBean`, `DropTable`.
- `Scripts/Level/`: `LevelRuntime`, `PlayerStart`, `CameraBounds`, `ZoneTrigger`, `DifficultyConfig`, `GroundProbe`, `TutorialSign`, `Hazard` (pits); `LevelBootstrap` handles both baked scenes and the ASCII test room.
- `Shaders/SpriteFlash.shader`: unlit sprite shader with a "flash to white" amount (a plain text file, not a Unity YAML asset).
- Editor: `PrefabGenerator` (entity prefabs into `Assets/Prefabs/`), `PaletteGenerator` (Tile Palette with every tile), `LevelBaker` (menu `Bake ASCII Level to Scene`). `SceneGenerator` creates `Outdoor`, `CastleHall` and `BossRoom` **only if they don't exist** and never overwrites them; it also switches Build Settings to the new scene names.
- Data: `levels/outdoor.txt` (Meadow filled in, Cave and Approach left as solid rock to be carved in Milestone 4), `difficulty.json`, `signs.json`, `campfires.json` with the new names (Picnic Blanket, Lollipop Grove, Jelly Falls, Cliffside Perch; Castle Gate).
- `ArtCatalog`: placeholder `sign` object.

**Per-instance data in the Inspector (spec §3).** Campfire id and name, sign text and zone settings live on each instance. The baker fills them from `campfires.json` and `signs.json`, so the drafts and the data files stay the starting point. Pickup ids come from the scene name plus the tile the pickup sits on, so pickups dragged in by hand get stable ids too. Duplicate campfire ids are reported in the Console on Play.

**Enemies (spec §7; Meadow values from §6)**

| | HP | Behaviour | Telegraph (Meadow) | Crumbs |
|---|---|---|---|---|
| Soldier Snail | 3 | Patrols, turns at walls and ledges (and pink-platform edges), contact damage 1. Counter-attacks when hit and still alive: faces Creampup, wind-up, 1.5-tile headbutt, 0.5 s recovery, 1.5 s cooldown (changed before 4b) | zone telegraph (wind-up, only after a hit) | 3 |
| Mercenary Bee | 2 | Sine-wave hover around its spawn; when Creampup is near, flashes and swoops at where he was, then flies back | 0.5 s flash | 4 |
| Bitter Beetle | 5 | Stationary turret; when Creampup is in range, glows, then fires a slow coffee bean straight at him about every 2.6 s | 0.45 s glow (Cave) | 6 |

- All enemies: white hit-flash, small knockback on a punch (normal enemies only; not elites or bosses), a puff on death, crumbs pop out and fly to Creampup. Contact damage 1.
- Aggro: aggroed while Creampup is within ~6 tiles and it is attacking or chasing. Aggroed or within 8 tiles blocks resting (already built). Two or more aggroed enemies switch on the fight-music layer, silent until Milestone 7.
- Beetles are built and tested now but first placed in the Chocolate Cave (Milestone 4); the Meadow has only snails and bees.

**Zones and `difficulty.json`.** Keys `meadow` (speed and attack rate ×0.8, telegraph 0.5 s), `cave` (×0.9, 0.45 s), `approach` (×1.0, 0.4 s), `castle_hall` (×1.0, 0.4 s). An enemy uses the values of the zone it was placed in. Entering a zone for the first time shows its title card for ~2 s ("COOKIE MEADOW") and switches the ambient loop; the zones already seen are remembered for the rest of the run.

**Outdoor map and Cookie Meadow (target ~5 min first-time)**
- Whole map ~200 × 100 tiles as a switchback, with the **castle door at the top-left** like the sketch:
  - Meadow along the bottom, left to right (y 0–34).
  - At the right end, a climb into the cliff; the Cave runs right to left through the middle (y 34–66) and comes out on the left side.
  - The Approach (y 66–100) goes right along the lower cliffs and up, doubles back left along the top cliffs, and ends with the long vertical climb under bee fire at the top-left, up to the castle door.
  - The main path always leads up. These rectangles go into the `@zone` header now; the Cave and Approach are carved in Milestone 4. If the Approach turns out too long for its ~3 min target, the door moves to the top-right and the double-back is dropped.
- Meadow, in order:
  1. *Picnic Blanket* at the start. Signs: move, jump and double jump. A short tutorial ladder.
  2. Punch section: single snails on flat ground, then a snail in a dip for the auto-pogo sign.
  3. *Lollipop Grove*. Signs: shoot, medicine. First bees, one at a time; the Meadow's medicine pickup.
  4. Dash and climb: small pits to dash across, a taller ladder, a snail over a gap as a pogo stepping stone. Sign: dash, climb.
  5. Sign: campfire resting (next to Lollipop Grove, so it can be tried at once).
  6. The climb up into the cliff, where the Cave entrance will be (blocked until Milestone 4).
- Golden cherries: 2 of the Outdoor's 4, each in a side branch. Medicine pickups: 1 of the Outdoor's 3.
- Crumbs: about 20 enemies × ~3.5 + ~40 crumb pickups × 2 ≈ 150 per Meadow run (spec §8 anchor).

**Decisions I'll use unless you say otherwise**
- **Pits:** falling into a pit costs 1 heart and puts Creampup back on the last safe ground he stood on (same rule as spikes and the chocolate river). A `Pit` hazard prefab marks pit bottoms, since in a tall map "falling off the bottom" only happens at the very bottom.
- **Zones from the draft:** zone triggers come from the `@zone` rectangles in the draft header, so the `Z` character isn't needed in drafts; the zone prefab can still be dragged in and resized by hand.
- **Camera:** follows inside the bounds of the painted tiles; a `CameraBounds` object can override them for a room.
- **Creampup** stays built in code at the `PlayerStart` marker (no player prefab needed).
- **Forgiving defaults:** generous telegraphs, bees swoop at where Creampup *was*, and enemies over pits are placed so a missed pogo lands on ground.

**How Milestone 3 will be tested**
- **3a, test room slopes:** stand still on a slope (no slide); walk up and down (same speed); run down without bouncing, including off the top corner; jump and coyote-jump from a slope; dash up and down a slope; slope into a wall and off a ledge; the snail walks over the hill and turns only at the wall and ledge.
- **3a, test room enemies:** each enemy alone (hit, flash, knockback, death, crumbs, telegraph); resting is blocked near them; dummies still work.
- **3b, editor:** Build All makes the prefabs and the Tile Palette and never touches an existing Outdoor scene; Bake → Cookie Meadow fills the scene; paint a few tiles (solid, slope, pink platform, ladder) and drag in a snail and a campfire, then press Play: they all work.
- **3b, Cookie Meadow:** play it start to the cliff with F3 on; report the time (target ~5 min) and crumbs (target ~150); the title card shows once; rest is blocked near enemies; dying sends you to the last candle with pickups as they were at that rest.

## Milestone 4: Outdoor part 2 + Castle (re-planned Dec 15 for the new world, waiting for your OK)

**What changed in the spec (Dec 15):** the Chocolate Cave and Castle Approach are gone. The Outdoor scene is now the **Dessert Forest** (the baked Cookie Meadow, renamed and given the hand-drawn backgrounds) plus the **Town** above it, climbing to the castle gate. The Castle Hall becomes the **Castle** scene with three floors (rooms with their own camera bounds, linked by floor doors). New campfire names; Uncle Scoop is now **Mr. Maneki**, Mochi is now **Princess Cudding**.

Steps **with a stop for your test after each**. All numbers are starting values, set generously, and tunable.

| Step | Build | Your test |
|---|---|---|
| **4a** (done) | River, spikes, jelly pad, melting platform, ropes, rat guard, all in the test room | Tested Dec 13 |
| **4b part 1** (done) | **Dessert Forest re-dress**, no bake: hand-drawn background import, `BG_Meadow` rebuilt from the Dessert Forest layers, the drawn ladder, new names in the data files | Tested Dec 15 |
| **4b part 2** | **Town built by hand to the right** of the Forest (re-planned Dec 15): Clear Zone and Set Up tools, the hand-built zone flag, campfire and sign helpers; then you paint it | **Done (Dec 16):** 4:08 for the whole Outdoor, 205 crumbs, 4/4 cherries |
| **4c** | **Castle** scene, floors 1 and 2: rooms with their own camera bounds, floor doors, the floor 2 → 1 shortcut door; the castle gate now loads the Castle | Gate → floor 1 → floor 2; doors, camera per room, shortcut |
| **4d** | Castle floor 3: the Gummy Bear arena, then Mr. Maneki's spot, *Throne Stairs* and the throne-room doors (message only) | The fight and the one-button test |

### Internal ids (kept, so nothing baked is re-baked)
| Shown name | Internal id (unchanged) |
|---|---|
| Dessert Forest | zone `meadow`, `Zone_meadow`, `BG_Meadow`, `tiles_hd_meadow`, `ambient_meadow`, difficulty `meadow`, sign ids `meadow_*`, campfire ids `outdoor_picnic`, `outdoor_lollipop` |
| Town (new) | zone `town`, `Zone_town`, `BG_Town` (new), tiles `approach` (until Town tiles are drawn), `ambient_town`, difficulty `town` (new key, ×0.9 / 0.45 s) |
| Castle (new) | scene `Castle.unity`, level `castle`, rooms `castle_f1`, `castle_f2`, `castle_f3`, tiles `castle`, `BG_Castle` (new), difficulty `castle_hall` (kept, ×1.0 / 0.4 s) |

- The campfire ids not baked anywhere yet are renamed: `outdoor_jellyfalls` → `outdoor_fountain` (*Fountain Square*), `outdoor_cliffside` → `outdoor_clocktower` (*Clock Tower*); the Castle gets `castle_gate`, `castle_pantry`, `castle_throne_stairs`.
- The difficulty keys `cave` and `approach`, `BG_Cave`, `BG_Approach`, `BG_Hall` and the `_hd` files stay for the test room until the new sets are in (spec §6 says keep the files).

### Keeping the Dessert Forest untouched (4b and later)
- **I never ask you to re-bake the Forest.** Baking the Town only replaces tiles inside its rectangle (y 34–70) and its own `Zone_town` object. The shared `CameraBounds` grows upward.
- **The re-dress needs no scene edit by tools.** The new backgrounds go into the `BG_Meadow` *prefab* (same file, same GUID), so the instance already in `Outdoor.unity` shows them after Build All. The drawn ladder replaces the sprite inside the existing ladder tile asset, so painted ladders update in place.
- **One hand edit is yours** (Inspector, `Outdoor.unity`, 4b part 2): the exit sign's text → "Climb the rope up to the Town." I update `signs.json` to match. (The Forest title needs no hand edit: `Zone_meadow` has no title of its own and takes the Zone prefab's, now DESSERT FOREST.)
- **The way up needs no Forest tiles.** The Forest ends on a ledge at about x 196, y 21; a **hanging rope prefab** stored under `Zone_town` hangs from the Town floor down to it. The Town shortcut is inside the Town.
- **Before baking:** commit, and make sure nobody else has `Outdoor.unity` open. If your team added anything high up at the Forest's right end where the rope hangs, move the rope sideways.

### 4a: new mechanics in the test room

| Mechanic | Map char | Behaviour |
|---|---|---|
| Chocolate river | `~` | 1 heart, back to the last safe ground. Animated surface, body tiles below |
| Rock-candy spikes | `^` | Same rule. The hit area is a bit smaller than the art |
| Jelly pad | `J` | Landing on it bounces Creampup about 7 tiles and gives back the double jump and air dash |
| Melting platform | `I` | Starts melting when stood on, gone after 1.2 s (4 art stages), returns after 3 s, never while Creampup is in the way |
| Rope | `\|` (new) | Climbs like a ladder, with rope art. `H` stays the candy-cane ladder |
| Hanging rope / shortcut | `@rope x y length [closed]` header line | A prefab, resizable in the Inspector. `closed` = coiled at the top; press E up there to drop it |
| Rat guard | `r` | HP 5, walks toward Creampup, shield blocks frontal punches and bark. Lunges after a telegraph. Takes about 0.6 s to turn around, so there is time to hit its back. Pogo always works. Drops 7 crumbs |

- Rivers and spikes are painted on a `Hazard` tilemap; their trigger areas are built on Play, so hand-painted ones work.
- "Safe ground" excludes melting platforms, jelly pads and spots next to spikes, so Creampup is never put back into trouble.
- Prefabs: `JellyPad`, `MeltingPlatform`, `HangingRope`, `RatGuard`. All appear in Assets/Prefabs after Build All; the palette already has river, spikes and rope.
- Code: `Hazard`, `BouncePad`, `MeltingPlatform`, `HangingRope`, `RatGuard`; changes to `LevelLoader`, `LevelRuntime`, `LevelBaker`, `PlayerController`, `EnemyFactory`, `PrefabGenerator`.
- The test room gets one new section on the far right.

**Test:** river and spikes cost 1 heart and return you safely; jelly pad height; melting timing and return; climb a rope and jump off it over the river; drop a closed rope; the rat guard blocks from the front, can be hit from behind and by pogo, and its lunge is readable.

### 4b part 1: Dessert Forest re-dress (no bake)
- **Import by folder** (spec §2a): `Backgrounds/DessertForest/`, `Town/` and `Castle/` at **PPU 115.2** (one picture = one screen, 20 × 11.25 tiles), Max Size 4096, Full Rect. The `_hd` sets keep PPU 64.
- **`BG_Meadow` prefab rebuilt from the Forest layers**, back to front:

  | Layer | File | Parallax | Notes |
  |---|---|---|---|
  | Sky | bg01 | 0 (locked to the camera) | covers the view |
  | Clouds | bg02 | slow | |
  | Castle | old `bg_meadow_1_castle_far_hd` | very slow | **kept** so the castle is visible from the start (spec §6) until a drawn one exists; one line to drop |
  | Caramel cliffs | bg03 | medium | |
  | Trees | bg04 / bg05 **alternating** | faster | bg04 has the waterfall |
  | Pink cream | bg06 | fastest (nearest) | |

- **`ParallaxLayer`:** an optional second sprite used on every other side-by-side copy (for bg04/bg05 and town04/town05). The choice follows the copy's world position, so it doesn't flip while scrolling. Edges tile, so no seam.
- **Drawn ladder:** the ladder and ladder-top tiles use `Art/Tiles/ladder.png` (tiles vertically). The grab width is re-measured from its rails.
- **Data:** `outdoor.txt` `@zone meadow … "DESSERT FOREST"`; `campfires.json` new names and ids; `difficulty.json` gets `town`; `signs.json` exit text (used in part 2).
- **Title:** the Zone prefab's default title becomes DESSERT FOREST; `Zone_meadow` stores no title of its own, so it follows (check it after Build All).
- **I check:** ground (`tiles_hd_meadow`), deco and Creampup against the new layers. bg03's yellow cliffs are near Creampup's sponge colour; if he blends in, I tint or darken that layer slightly and tell you.

**Test:** Build All; walk the whole Forest at different heights (the layers stay on screen, bg04/bg05 alternate with no seam, the castle shows); climb the ladders; the title card says DESSERT FOREST on a new game. The test room still uses the old sets.

### 4b part 2: Town drafted above the Forest (dropped Dec 15, replaced by "4b part 2, re-planned")
- `outdoor.txt` grows upward to **200 × 70**; the Forest rows don't change. `@zone town 0 34 200 36 "TOWN" ambient_town town`. Tiles: `approach` style; background: new `BG_Town` (town01 sky tinted ~25% cooler so Creampup reads, town02 clouds, town03 castle wall, town04 / town05 alternating).
- Route, three legs that always lead up:

```
y 70 ┌──────────────────────────────── TOWN 200 × 36 ────────────────────────────────┐
     │                    CASTLE GATE (D) ≈ (128, 66)                                 │
     │                       ↑ 4. long climb under bee and beetle fire   cherry branch → │
     │ 3. rooftops →→→→→→→→→→ CLOCK TOWER ≈ x 120                                       │
     │ ↑            shortcut rope ≈ x 100 ↓                                            │
     │ 2. climb  1. streets ←←←←← FOUNTAIN SQUARE ≈ x 100 ←←←←←←←←←←←←← entry rope ↑ │
y 34 └─────────────────────────────────────────────────────────────────── ≈ x 194 ───┘
Forest: Picnic Blanket (11, 3)   Lollipop Grove (95, 3)                exit ledge (196, 21)
```

  1. **Streets** (y 34–47, right to left): the rope up from the Forest ledge; first the Town's teaching hazards over safe ground (your choice B, Dec 15): **jelly pads** up to a ledge, then the first **chocolate river** (fountain pools) crossed on **ropes**, with signs; the first rat guard alone on flat ground with a sign (jump over or dash behind); snails; more pools crossed on **melting ice-cream awnings**; ***Fountain Square*** at about x 100, right above Lollipop Grove.
  2. **Climb** at the left end: ladders up the house walls to the rooftops. A medicine before it.
  3. **Rooftops** (y 48–60, left to right): bitter beetles on roofs and balconies (sign: dash through the beans), rock-candy spikes on the roof ridges, gaps between roofs, bees. ***Clock Tower*** at about x 120.
  4. **Final climb** from the Clock Tower to the **castle gate** at the top, ladders under fire from bees and beetles. A side branch to the right holds a golden cherry.
- **Town shortcut:** a **closed rope** on the rooftops above Fountain Square. E from the top drops it; from then on it's the quick way from *Fountain Square* up to the rooftops (kept after death, like the 4a ropes).
- **Castle gate** (`D`, new `SceneDoor` prefab): E shows "The castle is next (4c)" until the Castle exists, then loads it.
- **Content** (Town difficulty ×0.9, 0.45 s): about 6 snails, 4 bees, 5 beetles, 5 rat guards (≈100 crumbs) + about 50 crumb pickups (≈100) → **≈200**, so the whole Outdoor is ≈350 (spec §8). 2 golden cherries in side branches, 2 medicine (Outdoor total 3), 3–4 signs (rat guard, beetle, awnings, shortcut rope).
- **Code:** the baker maps zone `town` to the `approach` tiles and `BG_Town`; `SceneDoor`; `BG_Town` in the prefab generator. No new mechanics: everything else was built in 4a.
- **If it times long:** the rooftop leg ends earlier (the Clock Tower moves left). The upper right of the Town stays sky and the cherry branch.

**Your steps:** commit; Build All; Bake → Town only (the Forest is untouched); change the exit sign text; play from the Forest ledge to the gate with F3 on and report time and crumbs; open the shortcut, die, and check it stays open.

### 4c: Castle floors 1 and 2 (target about 4.5 min)
- **`levels/castle.txt`**, one draft with one `@zone` per floor. The floors sit apart in the scene (gaps of solid rock), so no floor can see another: floor 1 *Entrance Hall* ~60 × 12, floor 2 *Royal Kitchen* ~50 × 24, floor 3 *Throne Antechamber* ~40 × 14 (drafted now, filled in 4d). Baked one floor at a time into a new **`Castle.unity`** with the same Bake window; Build All never overwrites it.
- **Rooms:** a floor's zone carries its own **camera bounds**. The camera is clamped to the room Creampup is in; pits are measured per room. Entering a floor the first time shows its title card; ambient, difficulty and background switch per floor.
- **Floor door** (`F`, new `FloorDoor` prefab, linked to one door on another floor in the Inspector): E → fade out, Creampup moved to the linked door, camera snaps to that room, fade in. No scene load. A door can be locked: **opens from this side only** (the floor 2 → 1 shortcut, remembered like the ropes) or **locked while an arena fight is on** (4d).
- **Floor 1, Entrance Hall** (~1.5 min): ***Castle Gate*** just inside the entrance (arriving lights it), rat guards, snails, bees; a door up to floor 2.
- **Floor 2, Royal Kitchen** (~3 min): a vertical climb up the kitchen shelves (ladders, ropes), spikes and melting platforms, beetles; ***Royal Pantry***; the Castle's 1 medicine; the Castle's hidden golden cherry; the shortcut door back to floor 1 near the top; a door up to floor 3.
- **Castle gate** in Outdoor now loads `Castle.unity` at the entrance. `BG_Castle`: castle01 wooden wall (back) + castle02 curtains (front).
- Content at ×1.0 / 0.4 s; about 70 crumbs over floors 1–2 (Castle ≈100 with floor 3).
- Renames that come with the scene: `CastleHall` → `Castle` (scene list, `SceneGenerator`, `campfires.json` level `castle`).
- Code: `FloorDoor`, room-aware `CameraFollow` / `LevelRuntime` (several `CameraBounds`), `SceneDoor` loading, baker support for floors.

**Test:** gate → floor 1 → floor 2; the camera never shows another floor; open the shortcut door from floor 2, then use it from floor 1; die on floor 2 and wake at Royal Pantry in the right room.

### 4d: Floor 3 and the Gummy Bear (target about 2 min)
- **Floor 3, Throne Antechamber:** the floor door from floor 2 → the arena (about 16 tiles) → after it, ***Throne Stairs***, Mr. Maneki's spot (placeholder pedestal; the shop comes in Milestone 5) and the throne-room doors.
- **Arena:** gates close when Creampup walks in (the floor door back down is locked too), HP bar at the bottom, fight music hook; opens on victory with the frightened meow cue.
- **Gummy Bear (HP 20, telegraph 0.4 s, never knocked back):** Jump Slam (low shockwaves both ways, jump them); Bounce Charge (dash through or jump over); each attack ends in about 1 s of recovery to punish; at half HP it splits into 2 small bears (HP 6, faster) that take turns attacking.
- Dying to the bear sends Creampup to *Royal Pantry*; the fight resets. The defeat is kept at the next rest (spec §5).
- **Throne-room doors:** say "The Boss Room comes in Milestone 5" until then.
- **Character renames:** sprite sets `UncleScoop` → `MrManeki` and `Mochi` → `PrincessCudding` (folders, strips, ids, placeholders; moved with their `.meta`).
- Code: `GummyBear`, `Shockwave`, `ArenaController`, boss HP bar in `HUD`.

**Test:** floor 2 → 3; full fight; die and retry from Royal Pantry; mash punch with only left/right, which must fail; win, rest at Throne Stairs, and check the bear stays gone.

### Choices I made (say if you want any changed)
1. **Opened shortcuts stay open even after dying** without a rest (ropes and the castle shortcut door).
2. **`|` for rope**, the `@rope` line and **`F` floor doors placed by the draft** are additions to the spec's map characters (`F` is in the spec now).
3. **The Town shortcut is a drop rope**, the existing mechanic, not a gate. The Castle shortcut is a floor door that opens from floor 2.
4. **The Gummy Bear blocks resting only while the fight is on**, since *Throne Stairs* is close to the arena.
5. **Rat guard's slow turn** is the forgiving part; set it to 0 for a stricter guard.
6. **Ground under a river keeps its frosting lip** (the rule tile can't see the Hazard tilemap). I only change this if it looks wrong.
7. **The old castle silhouette stays in the Forest sky** until a drawn castle exists.

### Decided (Dec 15): the Forest stays as baked
The Forest keeps only its pits. The first river with ropes and the jelly pads open the Town streets (your choice B). Spec §6 (hazards and climbing rows) is updated to match. Plan approved the same day; 4b part 1 coded first.

### Done in 4a (coded Dec 9, tested Dec 13: all mechanics work)
- **Hazards:** `~` river and `^` spikes on a new `Hazard` tilemap. On Play, `LevelRuntime` builds trigger boxes from the painted cells (smaller than the art: spike tips and the top of the river surface don't count). `PlayerHealth` checks them with the middle 75% of Creampup's body: 1 heart and back to safe ground, like a pit. Spikes are turned automatically to point away from their wall or ceiling; the baker keeps the rotation.
- **Safe ground:** never on a jelly pad (`UnsafeGround` marker) and never within 1.2 tiles of a hazard. Pink and melting platforms were already excluded.
- **Jelly pad** (`J`, `BouncePad`): solid 0.85 × 0.62 block. Landing on it launches Creampup 7 tiles up and gives back the double jump and air dash; a jump pressed while landing is used up so it can't shrink the bounce.
- **Melting platform** (`I`, `MeltingPlatform`): a one-way strip at the top of its cell. Melts through 4 stages in 1.2 s once Creampup stands on it, returns after 3 s, waits while he is in its cell.
- **Ropes:** `|` rope tiles on the Ladder tilemap (same climb code). `HangingRope` prefab and `@rope x y length [closed]` lines. Climbing to the top of a rope with nothing to stand on hops Creampup onto the ledge beside it. Closed ropes open with E from the top and are stored in `PersistentProgress.openedShortcuts` (kept after death).
- **Rat guard** (`r`, `RatGuard`): HP 4, 7 crumbs (HP 5 since the changes before 4b). Patrol, chase, 0.6 s turn, telegraph (zone value + 0.15 s), 1.8-tile lunge with a spear box, 0.8 s recovery. Front punches and barks are blocked (`EnemyBase.Blocks`, `HitResult.Blocked`) and push Creampup back; pogo is never blocked. A placeholder shield child shows the shield side until the real art exists.
- **Test room:** 241 tiles wide; new section x 160–240 (Hazard Candle, sign, cave and approach zones, two `@rope` lines). `campfires.json` and `signs.json` updated (the new sign comes first in reading order).
- Files: new `UnsafeGround`, `BouncePad`, `MeltingPlatform`, `HangingRope`, `RatGuard`; changed `PlayerController`, `PlayerHealth`, `EnemyBase`, `EnemyFactory`, `LevelLoader`, `LevelRuntime`, `SortOrder`, `PersistentProgress`, `LevelBaker`, `LevelBakerZones`, `PrefabGenerator`, `TileGenerator`.
- **Plan changes:** no `Hazard` component (the runtime strips plus the check in `PlayerHealth` cover it). Melting platforms became one-way strips rather than solid blocks, because the art is a thin wafer at the top of the cell.

### Between 4a and 4b: hero renamed, frame importer (Dec 13, compiled outside Unity; not yet run in Unity)
- **Rename Brownie → Creampup** everywhere: sprite folder and strips (`Art/Sprites/Creampup/creampup_<anim>.png`, `.meta` files moved with them so GUIDs stay), sprite set id `creampup`, code, comments and docs. `Art/Animations/Brownie` was deleted; Build All regenerates `Art/Animations/Creampup`. `SpriteImportSetup` now renames a strip's slices when its file is renamed (keeping the sprite ids by index).
- **Frame importer** (`CharacterFrameImporter`, Build All step "Character frames" after the placeholders): `Assets/ArtSource/Creampup/<anim>/<Anim>NN.png` (512 px) → baseline shift (29 px at 512), Mitchell downscale to 128 px in premultiplied alpha, edge bleed → `creampup_<anim>.png`. `idle` and `walk` have drawn frames so far; the rest stay placeholders. Details in `README_SETUP.md`.
- **Larger canvases** (same day): an animation may use a bigger square canvas (for example 768, bottom-centre anchor, same character scale); its frames come out at canvas / 4 (192 px), still PPU 128 with a bottom-centre pivot, so Creampup stays the same size. The baseline offset is in source px and no longer scales with the canvas. The slicer reads each strip's own height; the animator generator warns if a strip's slices don't match it.

### Cleanup before 4b (your list, Dec 13; coded, compiled outside Unity with no errors or warnings, waiting for your test)
1. **Faster Build All.** Each step lists the folders it reads and writes; `BuildCache` keeps a fingerprint of their files (path, size, last-write time) in `Library/CakeDog/BuildAllCache.txt` and the step is skipped when nothing changed. All code is an input of every step, so a code change re-runs everything. Project setup, layers and font metadata are cheap and always run. The asset database is refreshed only after steps that ran. New menu items: **Build All (Full Rebuild)** and **Bake Test Room Only**. Cancelling the scene save prompt now stops Build All, so a cancelled scenes step is never remembered as done.
2. **Stale test room.** After the scenes step (and after Bake Test Room Only), the test room, animation preview or Defeat Screen is reopened from disk if it was the open scene, after the final refresh.
3. **SendMessage warnings.** The only script setting `SpriteRenderer.size` outside runtime code was `HangingRope.OnValidate` (the tiled middle of the rope). The editor preview layout now runs in `EditorApplication.delayCall`; at runtime `Start` does it. `PrefabGenerator` sets the size in normal editor code, which doesn't warn.
4. **Spec:** §1 Creampup is a vanilla-orange sponge cake puppy; §2a adds the darker shade `#CF7A45` to Creampup's readability colours. (The art docs in `Docs/Art/` still list the old four colours; §2a decides.)
5. **Backgrounds always cover the view.** Cause of the screenshot: the 21-tile-wide sky stuck to the camera, and a Free Aspect Game view is wider than 16:9 (about 26 tiles), so the clear colour showed at both sides. Also, layers that don't wrap vertically sank or rose with the camera without limit and could leave the screen. `ParallaxLayer` now, every frame:
   - draws as many side-by-side copies as the view needs (any width, any aspect; capped at 64);
   - scales `coverView` layers (sky and room backs, set by the prefab generator for speed 0; speed-0 single pictures do it anyway) up evenly to fill the view, with a 0.5-tile margin for screen shake;
   - limits vertical parallax of layers that don't wrap vertically to `maxDriftY` (1.5 tiles) from where they were drawn; the sky follows the camera exactly. Cave layers still tile vertically with full parallax;
   - stretches the bottom pixel row down to the bottom of the view (no fixed 30-tile limit any more).
   Works for any sprite size and pixels-per-unit, so the Dessert Forest layers (2304 x 1296, opaque gradient sky, transparent-top layers) fit the same scheme when they are wired in. New copies tell their `ParallaxGroup` so crossfades include them.

### Baked scenes open clean (your fix, Dec 13; compiled outside Unity, waiting for your test)
- **Problem:** after a bake, opening `TestRoom.unity` marked it modified. The baker set each `HangingRope`'s length, and its `OnValidate` scheduled the redraw with `delayCall`, which ran **after** the scene was saved. So on the next open the redraw gave new overrides (child `localPosition.y`, middle `SpriteRenderer` size and enabled, climb box size and offset).
- **Fix:** `LevelBaker.PlaceRopes` calls `HangingRope.RedrawInEditor()` right after setting the fields and records the prefab overrides of the rope and its children before the save. The Outdoor zone bake uses the same `PlaceRopes`, so the 4b ropes are covered.
- **Also:** the rope's layout setters (transforms, middle sprite, climb box) only assign when a value really changes, so the delayed redraw on open is a no-op and leaves the scene clean.
- `m_AllTileFlags` 0 → 1 is Unity's own tilemap re-serialization; left alone.

### Before 4b: art and enemy changes (your list, Dec 15; compiled outside Unity with no errors or warnings, waiting for your test)
1. **Rename Soldier Ant → Soldier Snail** everywhere, like the Creampup rename: `SoldierSnail.cs` and `Prefabs/Enemies/SoldierSnail.prefab` (moved with their `.meta`, so scenes stay linked; the instance names in `Outdoor.unity` and `TestRoom.unity` were renamed in place, nothing re-baked), sprite set id `soldiersnail`, `Art/Sprites/SoldierSnail` and `Art/Animations/SoldierSnail` (strips, clips and controller moved with their `.meta`), `EnemyKind.SoldierSnail`, docs and the ASCII legend. The map character stays `a`. The placeholder `hurt` strip and clip are gone; Build All drops the controller's `hurt` state.
2. **Snail frames:** `CharacterFrameImporter` has a per-character `flipX`; the snail source (`ArtSource/SoldierSnail/<walk|attack|die>/`) uses baseline offset 51 (feet at y = 460 on 512) and is mirrored so the strips face right. Attack is 768 px → 192 px frames.
3. **Snail counter-attack** (`SoldierSnail`): patrol and contact damage as before. A punch, pogo or bark that leaves it alive starts a counter (when grounded and off cooldown): face Creampup → wind-up on attack frames 1-2 with the telegraph glow for the zone telegraph → 1.5-tile headbutt on frames 3-4 (0.25 s at speed 1, 0.35 s since the Town playtest, slower zones stretch it; stops at walls and ledges) with its own head box that hurts even during the touch grace → 0.5 s recovery → 1.5 s cooldown. Hits during the counter still damage it but don't shove or stop it. Frames are held with the new `EnemyBase.ShowFrame` (animator speed 0). Tunable on the prefab: `lungeDistance`, `lungeTime`, `recoverTime`, `counterCooldown`, `headbuttDamage`.
4. **HP:** bee 2, snail 3, beetle 5, rat guard 5; Gummy Bear unchanged (20, splits into two 6-HP bears). **Crumbs:** snail 3 (unchanged, so the Meadow stays at 12x3 + 6x4 + 45x2 = 150), bee 4, beetle 5 → 6, rat guard 7. Cave (~120) and Approach (~80) reach ~350 by how many enemies and pickups 4b and 4c place.
5. **Items:** the importer also turns `ArtSource/Items/<name>.png` (512 px) into `Art/Items/<name>.png` (128 px). `bullet.png` is the bark shot (static sprite, flipped to the left; the old `bark` placeholder set, strip and controller are deleted). `medicine.png` (green) is the pickup and the HUD flask (empty = the same bottle tinted plum); glow `#7ED67E`, green pickup burst. `item_medicine.png` and `hud_flask_full/empty.png` are deleted.
6. **Punch on frame 4:** the attack clip is 6 frames at 30 fps (0.2 s); `punchHitTime` 0.18 → 0.2, the hitbox is live 0.100-0.134 s (frame 4) and is always tested at least once, so a slow frame can't skip it. Combo window and recoveries unchanged (0.3 s). The pogo keeps its old 0.04 s start through a new `pogoActiveFrom`.

Follow-up (your list, same day):
7. **Snail box** 0.75 x 0.56 → **0.85 x 0.65 tiles** (measured from the source frames: the drawn body is 0.88 wide and 0.61-0.65 tall without the antennae, centred on the pivot within 0.02 tiles). `EnemyFactory` size and the prefab box; the snail's wall and ledge checks use the new half-width (0.425). The headbutt box already reaches the drawn head (0.65 tiles forward in frame 4).
8. **Die animations for every enemy** (`EnemyBase.Die`): on the killing hit the enemy stops ticking (AI and contact damage), all its colliders turn off (no hits, no auto-pogo, barks fly through), and its `die` clip plays in place if the controller has a `die` state; the puff and crumbs come when the clip ends (snail 11 frames at 12 fps = 0.92 s, the placeholder bee/beetle/rat clips 3 frames at 8 fps = 0.375 s). No `die` state: puff at once, as before. A rest during the animation finishes it first (puff and crumbs), then respawns with colliders on.

### Done in 4b part 1: Dessert Forest re-dress (coded and tested Dec 15)
- **Spec §6** hazards and climbing rows: Forest = pits only; Town = river with ropes and jelly pads at the start of the streets, then awnings and spikes (your choice B).
- **Import** (`SpriteImportSetup`): any subfolder of `Art/Backgrounds` (DessertForest, Town, Castle) is a hand-drawn set at PPU 115.2, Full Rect. `Art/Tiles/ladder.png` gets two listed slices (`ArtSpecs.LadderSlices`): the whole cell, and the bottom 72 px (below the 56 px wafer) with its pivot keeping it at the cell bottom. Listed slices can have their own pivots (`Rule.slices`, `PivotAt`).
- **`BG_Meadow`** (`ArtSpecs.BackgroundGroups`):

  | Layer | Speed | Order |
  |---|---|---|
  | bg01 sky | 0, covers the view | −100 |
  | old castle silhouette | 0.05 | −92 |
  | bg02 clouds | 0.05, no bottom extension | −90 |
  | bg03 caramel cliffs | 0.15 | −80 |
  | bg04 trees, alternating with bg05 | 0.30 | −70 |
  | bg06 pink cream | 0.50 | −60 |

  `LayerSpec` gained `alternate` and `tint` (white for now); file names are relative to `Art/Backgrounds` and child objects are named like `DessertForest_bg04`.
- **`ParallaxLayer`:**
  - `alternateSprite` goes on odd world columns, with its own bottom-row extension. It's ignored with a warning if the layer doesn't wrap or the size differs.
  - A layer whose `anchor` is still (0, 0) takes it from the `ZoneTrigger` whose `Background` is its group (zone centre x, zone bottom + 5.625). Rebuilding the prefab dropped the anchors the baker had stored on the old layer objects in `Outdoor.unity` (12 orphaned overrides, harmless), and this brings them back without a re-bake.
  - `ZoneTrigger.Background` getter added.
- **Ladder tile** (`TileGenerator`): the drawn slices when present, else the old candy-cane pieces. Grab width unchanged: the rails span the whole cell, and the 0.4-tile centre rule already covers them. `LadderWidth` (also used by ropes) stays 0.75.
- **Names:** `ZoneTrigger` default title DESSERT FOREST (the Outdoor scene has no title override, so the Forest follows the prefab); `outdoor.txt` / `testroom.txt` titles; `campfires.json` *Fountain Square* / *Clock Tower* (`outdoor_fountain`, `outdoor_clocktower`, zone `town`); `difficulty.json` `town` (×0.9, 0.45 s). `signs.json` waits for part 2 (the exit sign must not point at a rope that isn't there yet).
- **Not changed:** Meadow deco, tiles, the Outdoor scene file, `BG_Cave` / `BG_Approach` (test room).
- **Known editor-only effect:** in the Scene view the Forest background now sits around the map's bottom-left (the baker's preview placement belonged to the old layers); on Play it is placed for the camera. A Town bake in part 2 doesn't touch it.
### Done in the first 4b part 2 (Town above the Forest; dropped Dec 15)
Your calls (Dec 15): one sign per new mechanic; the full route as planned, no early cut; we cut after you time it.

- **Draft** (`outdoor.txt`, now 200 x 70; the 34 Forest rows are unchanged, the diff is additions only): `@zone town 0 34 200 36 "TOWN" ambient_town town`, `@rope 197 37 16` (entry), `@rope 104 48 11 closed` (shortcut). Built from shapes by a scratch script, not typed by hand.
- **Layout bands:** street slab y 34–36 (street surface 37); a 3-tile "rooftop floor" y 45–47 over x 2–157 (the streets' ceiling, the rooftops' floor at 48); a town wall at x 158–160 from y 45 to the top, so the jelly side branch at the right can't reach the rooftops.
- **Route as planned:**
  1. Streets, right to left: jelly pad up to Terrace A (7 up, more than a double jump), then the river on 3 ropes (4 tiles apart), the first rat guard alone, a snail, awnings over a pool, *Fountain Square* (x 99), then a pool on 3 awnings, two rat guards and a snail, a pool with one rope, a rat guard and the medicine at x 14.
  2. Climb: two ladders at the left end.
  3. Rooftops, left to right: six houses (three with gable roofs from 45° slopes, spike ridges on two), two spiked alleys, 3 beetles, 2 bees, a medicine, a rat guard on a flat roof, a wafer bridge over Fountain Square, the coiled shortcut rope, *Clock Tower* (x 121).
  4. Final climb (x 115–145, y 48 → 65): two ladders and wafers, 2 beetles, a bee; the castle gate at (138, 65).
- **Golden cherries:** one at the top of a jelly side branch (second pad on Terrace A → wafers at y 51 and 55), one on two wafers right of the gate (a fall lands on the rooftop floor, not back in the streets).
- **Content:** 5 snails, 4 bees, 5 beetles, 5 rat guards (≈96 crumbs) + 50 crumb pickups (100) ≈ **196**; 2 medicine, 3 candles (Bakery Corner added after the first playtest), 6 signs.
- **Code:**
  - `LevelBakerZones.ThemeFor`: `town` → `approach` tiles. `LevelBaker.BackgroundFor`: `town` → `BG_Town`.
  - `ArtSpecs`: `BG_Town` (town01 sky ×`TownSkyTint` (0.82, 0.88, 1), town02 clouds 0.05, town03 castle wall 0.15, town04/town05 alternating 0.30). `L()` takes a `tint`.
  - New `SceneDoor` (map `D`, prefab `Entities/SceneDoor` with the closed/open castle door art and an E prompt): E loads its target scene; with no target (until 4c) it says the gate is shut.
  - `LevelLoader` and `LevelBaker` place `D` (2 tiles wide, feet between the D cell and the one to its right).
  - `signs.json`: the Forest exit sign says "Climb the rope up to the Town."; six `town_*` signs listed left to right.
- **Camera bounds:** no change needed; the zone bake already only grows the shared `CameraBounds` (union with the old rectangle), so hand edits to it are kept.

**Choices made while coding (say if you want any changed)**
1. **Ropes through wafers instead of holes.** The entry rope hangs through a 2-cell wafer hatch in the Town floor, and the shortcut rope through the bridge over Fountain Square. Climbing to the top stands Creampup on the wafer, and nobody can fall into a hole by walking over it. Down on the hatch drops back to the Forest.
2. **Rest-safe candles.** No patrolling enemy shares a stretch of floor with Fountain Square or the Clock Tower, so resting there isn't blocked by a snail wandering by. The nearest enemies are 11+ tiles away.
3. **Town sky tint by multiply** (the existing layer tint), not a true 25% blend: peach becomes a dusty rose, the yellow a softer green. One colour in `ArtSpecs.TownSkyTint`.
4. **One rat guard on a rooftop** (flat 10-tile roof), the other four in the streets.

### Town playtest fixes (your list, Dec 15; compiled outside Unity, waiting for your retest)
Your playtest: 7–8 min to the gate without collecting, many deaths. Hearts stay at 3 for now.
1. **Hazard after a hit:** `PlayerController.HitInvincible` (the flicker set by `Hurt`, not the dash or the flicker after a hazard). `PlayerHealth.FallIntoHazard` checks it first: knocked in during that flicker → back to safe ground, no heart. Covers pits, spikes, the river and falling out of the level. `knockbackPx` 110 → 70.
2. **Bee:** `swoopSpeedPx` 150 → 100, `attackCooldown` 2.5 → 3.5 s, new `Pause` mode: hangs still `swoopEndPause` 0.5 s where the swoop ended (contact damage still on), then returns. The swoop's safety cap went from 2 to 3 s for the slower speed.
3. **Snail:** `walkSpeedPx` 30 → 20, `lungeTime` 0.25 → 0.35.
4. **Bakery Corner** (`outdoor_bakery`): `C` at (194, 37), right of the jelly sign (moved 191 → 190); third Town entry in `campfires.json` (Town candles are named left to right). Placed by a Town re-bake, or dragged in by hand (README).
5. `town05.png` replaced by you (floor line raised 20 px); same size, `.meta` unchanged.

New values are script defaults; Build All rebuilds the enemy prefabs, and no scene instance overrides them.

### 4b part 2, re-planned: the Town built by hand to the right (your plan, Dec 15; tools coded, compiled outside Unity)
After the first Town playtest you changed the plan: the Outdoor map goes **right** (Forest x 0–200, Town about x 200–400, y 0–34), and you build the Town by hand in `Outdoor.unity`. Your calls: exit at the Forest's y 21 ledge; both helpers; the Town shortcut is optional (only if the layout has a high path); the Town may grow wider or taller while you paint.

- **Hand-built zones:** a `@zone` line may end in `hand` (`LevelLoader.Zone.handBuilt`). `outdoor.txt` is back to the Forest only (identical to the 4b part 1 commit) plus `@zone town 200 0 200 34 "TOWN" ambient_town town hand`. `BakeZone` refuses hand-built zones.
- **Bake window** (also opened by the new **Tools > Cake Dog > Clear Zone...**):
  - a hand-built zone shows **Set Up** instead of Bake (`LevelBaker.SetUpHandZone`, new `Editor/LevelZoneTools.cs`): `Zone_<id>` with its `ZoneTrigger`, its background group (every layer gets **Anchor From Zone**), empty Entities / Deco / Pits folders, and `CameraBounds` grown to take it in. No tiles, no entities. Refuses if `Zone_<id>` already exists;
  - a new list **Zones in the open scene** with **Clear** per `Zone_*` (`LevelBaker.ClearZone`): erases every tile in the zone trigger's own rectangle on all tilemaps of the level, deletes the zone object, rebuilds the ground collider and cuts `CameraBounds` to its intersection with the remaining zones (hand changes inside them kept). Asks first, undoable as one step, doesn't save.
- **Resizing by hand:** `ZoneTrigger` and `CameraBounds` already had Scene-view handles (`RectAreaEditor`). What follows the trigger: title card, ambient and background switch (bounds checks on Play), enemy difficulty (assigned on Play by position inside the trigger), and now the background anchor: new `ParallaxLayer.anchorFromZone` takes the anchor from the zone on every Play instead of the stored one.
- **Helpers:** a `Campfire` whose name is empty or the prefab's "Campfire" takes its name from `campfires.json` by id (`CampfireDirectory.FindById`); a `TutorialSign` with empty text takes it from `signs.json` by id (`SignDirectory.FindById`).
- **Invincibility:** `invincibleTime` 1.0 → 1.4 s. Checked: every enemy damage path (contact, snail headbutt, rat spear, coffee bean, dummy) calls `PlayerHealth.TakeDamage`, which returns at once while `Invincible`; nothing else lowers hearts except hazards (no heart while flickering from a hit).
- **Data:** the Forest exit sign `meadow_cave` reads "The Town is just ahead. Keep going right!" (your hand edit, or clear the instance's text). `campfires.json` keeps `outdoor_bakery`, `outdoor_fountain`, `outdoor_clocktower`; `signs.json` keeps the six `town_*` texts for hand-placed signs.
- **Spec:** §1 (through the Town), §3 (hand-built zones), §5 and §6 (Bakery Corner; 400 × 34 map with the Town to the right; route, climbing, optional shortcut; "the main path always leads right, toward the castle"; new diagram).
- **README:** "Milestone 4b part 2: the Town, built by hand": clear the old Town, set up, open the Forest's right end (erase the wall x 198–199, y 21–33; Town ground surface at y 21), and the hand-building checklist (tilemaps and palette tiles, prefabs, ids, content budget, "one threat at a time").
- **Kept from the drafted Town:** `BG_Town`, `SceneDoor`, the `town` theme and background mapping, and the playtest fixes (hazards after a hit, knockback 70, bee, snail).

### Town deco, crate platform, fall animation (your list, Dec 15; compiled outside Unity, waiting for your Build All)
- **Import:** `SpriteImportSetup` gives every subfolder of `Art/Deco` the deco rule (PPU 128, single, bottom-centre); files in `ArtSpecs.TiledDecoFiles` (the fence) also get a Full Rect mesh.
- **`ArtSpecs.TownDeco`** → `Prefabs/Deco/Deco_town_*`: lamp, banner, barrel, bench, fence at -10; bush, gumdrops at +5 with `DecoSway` (2.5°, 2.0 s, like the grass). `DecoSpec` gained `tiled` (fence: Tiled draw mode, Continuous, stretch with Size) and a glow (`glowSize`, `glowOffset`, `glowColor`): the lamp gets the campfire glow sprite, pink, 1.6 tiles, centred on the bulb (2.58 tiles up), one order behind it, with the new `GlowPulse` (scale ±5 %, alpha −15 %, random phase).
- **`Prefabs/Level/Crate`** (`BuildCrate`): the crate art at the wafer order (-1) and a 0.9-tile one-way trigger strip on the OneWay layer at the lid, like the melting platform's. Root at the bottom centre.
- **Fall:** no code change. `CharacterFrameImporter` picks up `ArtSource/Creampup/fall/` (the `fall` anim is already 2 frames, 8 fps, looping), and the controller already plays `fall` in the Fall state (airborne, vertical speed ≤ 0.05) and `jump` while rising. Spec §2a "Drawn so far" updated (fall and the Town deco drawn).

### Ground seam fix (your report, Dec 15; compiled outside Unity, waiting for your test)
- **Cause:** your hand-made tiles (`ArtSource/Tiles`, plain `Tile` assets) used Collider Type Sprite; the Forest tops sit a few px below the cell top, the Town tops at the cell top: a ~0.05-tile step at the seam in the merged collider.
- **`HandTileSetup`** (new Build All step after Tiles, and a Steps menu item): plain tiles under `Assets/ArtSource/Tiles` get Collider Type by name: contains "slope" → Sprite (slopes and slope feet, as you asked), otherwise Grid. The Solid tilemap already has the merged `CompositeCollider2D`.
- **`LevelRuntime.RebuildGroundCollider`** refreshes all tiles before processing, so painted cells pick up a changed collider type on Play.
- **Rounded body:** `PlayerController` sets the box's `edgeRadius` from the new `bodyCornerRadiusPx` (2 px) and shrinks the box by 2 × radius, so the outer size (11 × 11 px) and the feet position are unchanged. Kept a BoxCollider2D (not a capsule) because the ground checks use `box.Cast` and `box.bounds`; the slope sprite offset is measured by a raycast, so it adapts. The safe-ground width check now uses `box.bounds`.
- **To watch in the test:** at a ledge's edge the rounded corner gives a tilted contact normal for about 2 px of walking; that reads as a tiny slope (he may ease down off the edge instead of stepping off). If it looks wrong, lower the radius to 1.

### Ladders that hurt (your report, Dec 15; compiled outside Unity)
- **Cause:** `ladder_old` / `ladder_top_old` tiles painted on the scene's Hazard tilemap (found by reading which tiles each tilemap of `Outdoor.unity` references). `LevelRuntime.BuildHazardStrips` turns every painted Hazard cell into a hazard box.
- **Runtime guard:** `BuildHazardStrips` skips climbable tiles (`LevelRuntime.IsClimbableTile`: name contains "ladder" or "rope") and warns with the first cell.
- **Editor fix:** new `MisplacedTileTool` (Tools > Cake Dog > Move Misplaced Ladder Tiles) moves ladder/rope tiles from Hazard, Solid or OneWay to the level's Ladder tilemap (keeping rotation), asks first, one Undo step, no save.

### Done in 4b part 2: the hand-built Town (Dec 16)
Your playtest: **4:08 for the whole Outdoor**, 205 crumbs, 4/4 golden cherries, 0 deaths.

**What's in the Town** (read from the saved `Outdoor.unity`, Dec 16 02:39): x 200–399, y 0–33, your drawn `town_*` tiles and `cave_oneway` wafers. The Forest's right end now steps down into the Town at street level (the old y 21 exit ledge and its wall are gone). 3 candles (x 210, 300, 388), 4 signs, 5 rat guards, 4 bees, no snails or beetles, 2 jelly pads, 3 chocolate pools (x 256–260, 310–314, 368–375), a tall tower ladder at x 279 with a rope (open, not a shortcut) back down from its top, a ladder at x 357, 25 crumb pickups, 2 golden cherries (277.5, 12.75 and 346, 17), 2 medicine (280.75, 20.5 and 358.75, 3.5), the castle gate `SceneDoor` at x 392, 43 deco pieces.

**Check results** (scene read-only, nothing changed by me):
| Check | Result |
|---|---|
| Campfire ids | **Problem:** the 3 Town candles have no Campfire Id, so they show as "Campfire" (rest prompt, later the travel list) and save under automatic position ids. Set them to `outdoor_bakery` (x 210), `outdoor_fountain` (x 300), `outdoor_clocktower` (x 388); the names fill in from `campfires.json` |
| Sign ids | Work (texts typed on the instances), but they're not in `signs.json` (spec §2: display text lives in data files), and the six `town_*` entries are unused. Typo: "Chessecake Castle Entrance" → "Cheesecake" |
| Pickup ids | OK: no two pickups share a cell, so all ids (scene + cell) are unique |
| Pools / holes | OK: every column with no ground at the bottom has river tiles at y 0–1, surface on top; no bottomless column, so no Pit needed |
| Zone and camera | Zone covers all painted Town cells. **Minor:** `CameraBounds` is x 0–400 but **y 0–70** (the old Town height); the map is 34 tall. It rarely shows (the highest Town spot is y 20) but set Size y 34, position y 17 |
| Castle door | OK: on solid ground (y 2), 2 × 3 cells clear; E shows the "gate is shut (4c)" message until the Castle exists |
| Grounding | OK: no enemy, candle, sign, pad or door floating or inside a tile; no pickup inside a tile (whole map) |

**Notes for balance:** the Town gives about 100 crumbs (25 pickups × 2, rat guards 35, bees 16), so the Outdoor tops out near 250, below the spec §8 anchor of about 350 (your run: 205). Beetles, spikes, melting platforms and ropes over pools aren't used outdoors, so the Castle has to teach them.

### Creampup stand-ins: pogo and rest (your list, Dec 16; compiled outside Unity, waiting for your Build All)
- `ArtCatalog.StandIns` lists animations made from frames Creampup already has. `AnimatorGenerator` builds a stand-in state only while `ArtSource/Creampup/<replaces>/` is missing, leaves the placeholder it replaces out of the controller and deletes that clip; when the folder appears it builds the real state and deletes the stand-in clips. The Animators step now also watches `Assets/ArtSource`.
- **Pogo** (`attack_down_standin`): attack frames 3-6 at 16 fps, once. `PlayerController.ApplyVisualPose` tilts the `Visual` child 45° down toward the facing side (-45° right, +45° left) around a point 0.5 tiles above the feet, together with the slope lowering, and sets it upright for every other animation.
- **Rest** (`rest_standin`, `rest_standin_loop`): the heal clip once at 8 fps, then heal frames 4-5 at 2 fps, looped until he stands up. General rule in `PlayerController`: `<anim>_standin` replaces `<anim>` when it exists, and `<anim>_loop` starts once `<anim>` has played through.

## UI pass (Dec 16, taken early from Milestone 6; plan approved the same day)
From your wireframes (main menu, Options Control / Audio / Video, pause), with your changes: no "???" tab, no Audio Output, no Screen Shake / Graphic / Brightness; the Control tab is the How to Play; colours from Creampup; rounded corners, no art yet. The HUD is a later step and isn't touched. **Your change at approval:** first launch is full screen (borderless) at the monitor's native resolution.

| Step | Build | Your test |
|---|---|---|
| **1** (coded) | Main menu, shared Options screen, pause menu, `settings.json` | README "UI pass step 1" |
| **2** | Save to disk (§15): autosave on rest, candle lighting and level start; Continue loads it and puts Creampup resting at his last campfire; New Game asks before overwriting | Rest, quit, Continue |

### Done in step 1 (compiled outside Unity with no errors or warnings)
- **Settings** (`Core/GameSettings`): `settings.json` in `persistentDataPath` (temp file, then replace), separate from the game save. It is loaded and applied in `GameBootstrap` before the first scene.
  - Volumes go 0–1 in tenths and feed `AudioManager` (Background = ambient).
  - Display is Full Screen (`FullScreenWindow`) or Windowed. Resolutions are the monitor's 16:9 sizes up to the native one, with fallbacks 1280×720 / 1600×900 / 1920×1080 / 2560×1440.
  - Display settings only apply in a build. `ProjectSetup` now sets Player Settings to borderless full screen at native resolution.
- **Menus:**
  - `MainMenu` (scene component).
  - `OptionsScreen`, with the rows `SliderRow` + `SliderTrack`, `ChoiceRow` + `ClickRelay`, and `ControlsList` + `ScrollThumb`.
  - `PauseMenu`, `ConfirmDialog`, `MenuButton` / `MenuButtonList`, `MenuKeys`, `MenuStyle` + `MenuText` (`menu.json`), and `UIAnimatorImage` (Creampup's Animator shown in a UI Image).
  - No uGUI Selectables are used, so the EventSystem's own arrow-key navigation never moves a slider twice.
- **Generator** (`Editor/MenuUIGenerator`):
  - The Build All step "Menu UI" makes the rounded 9-sliced sprite and the three prefabs if missing; the scenes step makes `MainMenu.unity` if missing.
  - "Regenerate Menu UI..." rebuilds all four after asking.
  - New menu items: Open Main Menu, and Steps > Menu UI.
- **Pause:**
  - `GameInput.SetGameplayEnabled(false)` turns off every gameplay action while paused, and the menus read the keyboard directly. Nothing in the level reacts, and a key held on resume doesn't fire.
  - `HitStop` leaves the time scale at 0 while paused.
  - `LevelBootstrap` adds the PauseMenu prefab from the catalog when a scene has none, so no level scene was edited.
  - `LevelBootstrap`, `MainMenu` and `DefeatScreen` switch input back on and clear the pause flags.

### Choices made while coding (say if you want any changed)
1. **Esc steps back one level** in Options (panel → tabs → close). On the Control tab, A also goes back to the tabs, since there is nothing to change there.
2. **Hovering a tab shows it**, the same as W/S does.
3. **Volumes save when Options closes** (and on quitting the game); display changes save at once.
4. **Switching to Windowed at the monitor's full size** picks the next smaller resolution, so the window's title bar stays on screen.
5. **Jelly Bomb and Meteor Sprinkle** are listed on the Control tab, marked "(shop item)".
6. **The pause menu's title** is "Game Paused!" (the wireframe said "Game Is Pause!"). **Retry** is gone from the pause menu (spec §9 updated); Assist Mode adds its buttons in Milestone 6.
7. **Quit To Menu** keeps the game frozen through the fade.

### Score system (your request after step 1 tested OK; coded Dec 16, compiled outside Unity)
Course requirement: points from items and from defeating enemies (spec §12a).
- **Values:** `Resources/Data/score.json`, read by `Core/ScoreTable`. Crumb 10, medicine 50, golden cherry 500, snail 100, bee 100, beetle 150, rat guard 200, Gummy Bear 1000, small bear 200, King Cheddar 3000. The bears and King Cheddar read their entries when they're built (4d, 5).
- **State:** `GameState.score`, capped at 999 999.
  - It is outside the campfire snapshot, so retry never lowers it, and New Game sets it to 0.
  - Step 2 adds it to the save file.
- **Awarding:** `ScoreTable.Award(points, where)` adds the points and shows the popup.
  - Pickups award when they're collected (a medicine left lying because the flasks are full gives nothing).
  - Enemies award in `EnemyBase.Die`, at the moment of the kill, through a `ScorePoints` override per enemy. Respawned enemies award again.
- **HUD:** "SCORE 000000" top-right, with the crumbs and cherries moved down one line. Small pink "+N" popups float up a little above the spot, so they don't cover a crumb's "+2".
- **Defeat Screen:** the score under "Creampup got squished!". The Win screen shows it in Milestone 6.

**Choice made while coding (say if you want it changed):** crumbs dropped by a defeated enemy give no extra points, because the kill already did. Crumb pickups lying in the level give 10 each.

## Submission scope (Dec 17, deadline 10:00): Castle, Boss Room, Win
Your emergency scope: Main Menu → Outdoor → Castle → Boss Room → Win, a Windows build by 06:15. The save step, Castle floors 2-3, floor doors, the Gummy Bear and the shop are skipped.
- **Castle:** one hand-painted room baked from `levels/castle.txt` (zone `castle_hall`, Normal): *Castle Gate* candle, a door to the Boss Room, `BG_Castle` (castle01 + castle02).
- **Boss Room:** `levels/boss_room.txt` (48 × 18, `K` = King Cheddar). The door shuts behind Creampup and the HP bar shows; dying sends Creampup back to the last campfire (normally Throne Stairs in the Castle, changed Dec 17).
- **King Cheddar** (`Bosses/KingCheddar`, frames from `Art/Sprites/KingCheddar/KingCheddar(_p2)`): Fork Lunge, Leap Slam with a shadow and shockwaves, and Cheese Wheel with one rebound; HP 100; phase 2 at 50% after a 1.5 s roar. Tuned after your test: longer gaps and tells, ×0.7 speeds, phase 2 ×1.15. Attack objects have hard lifetimes and are cleared on roar, death and defeat. Build All keeps the prefab's Inspector tuning (`tuningVersion`).
- **Win screen:** "Thanks for playing!", score, play time, Main Menu.

### New art and the elite Rat Guard (Dec 17)
- **Frame importer:** `FrameSourceSpec.folderMap` maps a source folder (or a frame range of it) to an animation. `.PNG` is accepted.
  - **Rat Guard** (`ArtSource/RatGuard`, 768 px, mirrored, baseline 104): walk → walk, attack 01-02 → telegraph, attack 03-04 → lunge, skill → block, die → die.
  - **Soldier Bee** (`ArtSource/SoldierBee`, 512 px, mirrored, baseline 109) is the Mercenary Bee's art: walk → fly, attack 01-02 → telegraph, attack 03-04 → swoop, die → die.
  - **Mr. Maneki** (`ArtSource/Maneki`, 768 px, baseline 21): idle and interact, new sprite set `maneki`.
  - **Princess Cudding** (`ArtSource/Cudding`, 512 px, baseline 21): idle, new sprite set `cudding`.
- **Rat Guard is the elite enemy:**
  - `difficulty.json` gained `eliteHealth` and `eliteScale` per zone: Town 6 HP at 1×, Castle (and Boss) 10 HP at 1.3×.
  - Applied through `EnemyBase.OnDifficultyChanged`, so the zone the rat stands in decides. Its body width and the wall and ledge checks grow with the scale.
  - The block animation shows for 0.5 s (`blockAnimTime`) after a frontal hit is blocked. Prefab default HP is 6.
  - Score 400. The placeholder shield child is gone, because the drawn frames include the shield.
- **Mr. Maneki** (`Level/MrManeki`, prefab `Prefabs/Entities/MrManeki`):
  - Idle loop. Within 1.8 tiles, E plays the interact animation and shows the greeting (`menu.json` `manekiGreeting`, from spec §8). No shop.
  - The Castle's Boss Room door places him 3.5 tiles to its left on Play (`SceneDoor.manekiOffset`) when the scene has none. Drag the prefab in to choose his spot; then the door leaves him alone.
- **Win screen:** Princess Cudding (idle) beside Creampup (yay).
- **Scenes not touched:** Build All never opens or saves `Outdoor.unity` or `Castle.unity`. The rat, bee and Maneki prefabs are rebuilt, and placed instances follow them.

### Two-way doors Outdoor ↔ Castle (Dec 17)
- **New fields on `SceneDoor`:** Door Id and Arrive At Door Id. Using a door stores Arrive At in `GameState.PendingArrivalDoor`. The next level's bootstrap puts Creampup 1.2 tiles in front of the matching door (`arriveStepOut`), on the room's side and facing into the room. With no match he starts at the PlayerStart.
  - A campfire arrival (retry, travel) wins over a door. Retry and New Game clear the pending door, so dying still sends Creampup to the last campfire.
- **Empty fields are filled on Play,** so no scene edits are needed:
  - Outdoor: `town_gate` → Castle, arriving at `castle_entrance`.
  - Castle, a door within 8 tiles of the PlayerStart (`entranceRange`): `castle_entrance` → Outdoor, arriving at `town_gate`, "[E] Back to town".
  - Castle, any other door: `castle_end` → BossRoom.
  - Values typed in the Inspector win.
- **Fixed:** an empty Target Scene used to mean "the next scene", so the Castle entrance door led to the Boss Room. Only the Castle's end door goes there now. Elsewhere an empty target only says "The door is shut".

### Mr. Maneki's minimal shop (Dec 17)
- **Shop items:** E at Mr. Maneki opens `UI/ShopMenu`, a code-built panel in the menu colours over a dim, with the game paused. The items come from `Resources/Data/shop.json`: Bigger Pouch 120, Heart Macaron 150, Sugar Jar 100. Each can be bought once.
- **Panel:** it shows your crumbs and each price, or SOLD. Items you can't afford are greyed. W/S choose, E/Enter/Space buy, Esc close.
- **Effects:** each applies at once and is stored in `GameState.upgrades`. The pouch's new flask arrives filled, and the macaron also heals 1 heart.
- **Purchases survive death:** closing the shop after a purchase re-saves the campfire snapshot at the same campfire (spec §8 "Closing the shop saves"). A retry keeps the items, and the crumbs stay spent. No pity stock, golden-cherry items or travel.
