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
| **1a** | `Tools > Cake Dog > Build All` (project setup, layers, placeholder art, sprite import, animators, asset catalog, animation-preview test scene), managers, input. **Stop here for your test.** | Run Build All; open the preview scene and step through all 14 Brownie animations; check the timer, F3 overlay and fade |
| **1b** | Brownie movement and climb, Pixel Perfect Camera follow with level bounds, all animation states, ASCII test room. **Stop here for your test.** | Move, jump, dash and climb in the test room |
| 2 | Punch, pogo, shoot, sugar, Sugar Heal, medicine flasks, hurt and death, campfires (light, rest, refill, save, enemy respawn), Defeat Screen and retry, HUD, training dummy | Rest, die, retry; confirm state is restored and the dummy respawns |
| 3 | Enemy base, ant, bee, beetle, full loader, difficulty config, Level 1 and tutorial signs | Play Level 1, time it with F3, check crumbs per run; resting is blocked near enemies |
| 4 | Hazards, bounce pads, melting platforms, rope climbing, Level 2, Gummy Bear | One-button test on the elite |
| 5 | Rat guard, Level 3, safe room, shop, King Cheddar; then Uncle Scoop's pity stock | Both phases, stagger, heal windows; each pity tier using a debug key for boss deaths |
| 6 | Main menu (Continue, New Game, How to Play, Quit), pause, **save to disk (§15)**, 3 cutscenes, Win Screen, transitions, Build Settings, campfire fast travel, Assist Mode with the "+3 boss deaths" button | Full run from menu to credits; quit and Continue; travel between campfires; F9 level select |
| 7 | Ambient, SFX, music with fight-layer crossfade and boss music | Each area and fight transition |
| 8 | Polish, acceptance tests (§4, §7), Assist Mode check, playtime report, Windows build | Spec checklist (§0) on the build |

After each milestone: no Console errors, `Assets/README_SETUP.md` updated, and a summary of what was added, which menu items to run, and how to test.

SFX calls go in as each feature is built and stay silent until Milestone 7. Testing happens in Play mode, with Console errors pasted back for fixing.

## Where each spec feature goes

| Feature | Spec | Milestone |
|---|---|---|
| Title: Product Name and window title | Intro | 1a |
| Title on the main menu | Intro, §9 | 6 |
| `rest` animation (14 Brownie animations) | §2, §5 | 1a (art and animator), 1b (state) |
| F (Jelly Bomb) and G (Meteor Sprinkle) input actions | §2 | 1a (actions), 5 (behavior) |
| Persistent data shape: campfire snapshot, progress that survives retries | §3 | 1a (classes), 2 (use), 5 (pity use) |
| Campfires: lighting, "CANDLE LIT" banner, resting, enemy respawn, Stand up, retry rules | §5 | 2 |
| Blocking rest near or aggroed enemies | §5 | 2 (distance), 3 (aggro) |
| Medicine flasks and refill pickups | §5 | 2 |
| `campfires.json` | §2, §5 | 2 |
| Bigger Pouch replaces buying medicine | §8 | 5 |
| King Cheddar: 70 HP, 2-heart phase 2 attacks | §7 | 5 |
| Level 3 enemy speed ×1.3 | §6 | 5 |
| Crumb balance: about 150 per full Level 1 run | §8 | 3 (drops), 5 (prices) |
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
    Enemies/    EnemyBase, SoldierAnt, MercenaryBee, BitterBeetle, RatGuard,
                CoffeeBean, DropTable
    Bosses/     BossBase, GummyBear, KingCheddar, BossAttacks, CheeseWheel,
                CheeseChunk, Shockwave, FloorMarker, ArenaController
    Level/      GameCamera (1a), CameraFollow, LevelLoader, LevelBootstrap, DifficultyConfig,
                Campfire, EnemySpawner, Pickup, Hazard, BouncePad, MeltingPlatform,
                LockedGate, TutorialSign, LevelExit, Merchant, SafeRoomZone
    UI/         DebugOverlay (1a), UIFactory, HUD, BossHealthBar, Popup, CandleLitBanner,
                RestMenu, TravelMenu, MainMenu, ConfirmDialog, HowToPlay, PauseMenu,
                LevelSelect, ShopUI, DefeatScreen, WinScreen
    Cutscenes/  CutscenePlayer, CutsceneData
  Editor/       BuildAll, ArtCatalog, EditorUtil, ProjectSetup, LayerSetup, PlaceholderArt,
                SpriteImportSetup, AnimatorGenerator, CatalogGenerator,
                SceneGenerator                                                  (1a)
                TileGenerator, PrefabGenerator                                  (1b and later)
  Scenes/       Dev/AnimPreview (1a); MainMenu, Level1, Level2, Level3, Cutscene,
                DefeatScreen, WinScreen (later, generated)
  Prefabs/      (generated)
  Art/          Sprites/<Character>/, Sprites/Objects/, Animations/<Character>/,
                Tiles/, UI/, Panels/
  Audio/        Ambient/, Music/, SFX/
  Resources/
    AssetCatalog.asset                                                 (generated)
    Data/       levels/level1.txt, levels/level2.txt, levels/level3.txt,
                cutscenes/intro.json, cutscenes/boss_intro.json, cutscenes/ending.json,
                tuning.json, difficulty.json, shop.json, signs.json, campfires.json,
                strings.json, credits.json
```

All code is in the `CakeDog` namespace. `GAME_SPEC.md` now sits in the project root.

## Spec problems and decisions

| # | Issue | Status |
|---|---|---|
| 1 | Playtime too close to the limit | **Fixed in the spec:** L1 ~5, L2 ~7, L3 ~5, boss 3–4 min; aim for 18–20 minutes before retries |
| 2 | Phase 2 heal window: a 30% cut to Retreat & Toss gives 1.05 s, under the required 1.3 s | Retreat & Toss keeps its 1.5 s window in phase 2 |
| 3 | Dash covers about 40 px, a wide boss can't be passed | Boss damage boxes may be narrower than the sprite. **If they look much smaller in playtests, increase dash distance instead of shrinking them further.** |
| 4 | Boss "open up" windows | Bosses can be hit at any time except during the roar; attack pressure makes hitting outside punish windows risky |
| 5 | One-button test | **Fixed in the spec:** left/right plus exactly one other key (jump and dash count). Mashing punch with only left/right must fail at the Gummy Bear. Assist Mode off. |
| 6 | Assist Mode can't show the pity stock quickly | **Added:** a "+3 boss deaths" button in the Assist Mode pause menu |
| 7 | No save to disk | **Added as §15** (JSON in `Application.persistentDataPath`), built in Milestone 6 |

## Smaller choices

- **Tuning:** values live in `tuning.json`, so re-running setup never overwrites balance changes.
- **Art safety:** the placeholder generator only creates missing PNGs and never overwrites real art.
- **Sprite strips:** frames are square, so frame width equals the PNG height. 16×16 for most characters, 32×32 for the bears, King Cheddar and Uncle Scoop. Characters use a bottom-center pivot; objects use a center pivot.
- **Audio:** a generated catalog references the clips in `Assets/Audio` by file name; re-run `Build All` after adding files.
- **Level maps:** a few extra map characters mark arena bounds and the safe-room zone.
- **Level starts:** Picnic Blanket, Cave Mouth and Castle Gate sit at the player start, so arriving lights them and saves.
- **Safe room:** the campfire is on the path before Uncle Scoop, so it is lit before any purchase. Their interact ranges don't overlap.
- **Shop:** the flask from Bigger Pouch arrives filled. Half price rounds up (Peppermint costs 2 cherries).
- **Pity items:** pogo counts as a punch for the Glove. Thrown Jelly Bombs are saved at once. A hit blocked by the Shield does no damage or knockback and doesn't cancel healing.
- **Meteor:** the once-per-attempt use is spent only when the meteor falls. It can't be started during the roar, and it staggers once and resets the stagger counter.
- **Boss intro:** Level 3 reloads at the arena after the cutscene. The "seen" flag survives retries, so it doesn't replay.
- **Save timing (my addition, say no to drop it):** besides rest, shop close and level start, the game also saves when `bossDeaths` changes, so quitting from the Defeat Screen doesn't lose a death.
- **Iris wipe:** the optional circular transition is left for Milestone 8; the fade comes first.

## Status

| Milestone | State |
|---|---|
| 1a Tooling | **Done**, tested in Unity |
| 1b Movement | **Done**, playtested in the test room; your feedback below is applied |
| 2 Combat core | **Next**, not started |
| 3 to 8 | Not started |

### Done in Milestone 1a
- `Tools > Cake Dog > Build All`: project setup (title, 1280x720 window, folders, TextMeshPro essentials), layers, placeholder art, sprite import, animators, tiles, asset catalog, dev scenes, and a font metadata fix for the TextMesh Pro `LiberationSans.ttf` warning.
- Managers: `GameState` (with campfire snapshot and retry-surviving progress), `GameTimer` with the F3 overlay, `SceneFlow` fade, `AudioManager`, and all input actions including F and G.
- AnimPreview scene for checking every animation.

### Done in Milestone 1b
- Brownie: walk, jump with coyote time and jump buffer, dash (0.6 s cooldown, one air dash, invincible), ladder climbing, and all 14 animation states (combat ones are placeholders on debug keys 1–8).
- Pixel Perfect camera follow with look-ahead and level bounds.
- ASCII level loader for `#`, `=`, `H` and `P`, plus the TestRoom scene and map.

### Changed from your playtest feedback
- **Jump:** fixed height (52 px) plus a **double jump** (42 px, 80% of a jump) instead of hold-for-higher. The spec (§2, §5) is updated.
- **Pink platforms:** 3 px strip. Standing, landing and dropping through them are handled in code, not by physics, which fixed the slow sinking, the blinking after a dash, and getting stuck against a tile beside a platform. A landing assist lifts Brownie on when his feet are up to about 5 px inside the strip.
- **Drop down:** tap S on a pink platform to fall straight through it, with no hop. It does nothing on solid ground and climbs down at a ladder top.
- **Ladders:** the art reaches up behind the pink strip, and the grab zone is narrowed to the rails, with Brownie needing to be roughly in front of the ladder.
- **Test room:** the zig-zag pink platforms are 3 tiles (48 px) apart.
- **Ladder rule kept as is:** every ladder needs a `=` directly above its top tile (documented in `README_SETUP.md`).

### Notes for later milestones
- Brownie is built in code (`PlayerFactory`), not a prefab, so `PrefabGenerator` isn't needed yet.
- Ladders are one trigger box per vertical run, and pink platforms are trigger boxes, not trigger tilemaps.
- Physics ignores pink platforms, so **enemies in Milestone 3 need the same platform check** as Brownie.
- The test room was built for the old jump. Levels 1–3 will be sized around the double jump.
- Player scripts: `PlayerState`, `PlayerController`, `PlayerFactory`. Tuning: `Tuning` and `Resources/Data/tuning.json`.

### Next: Milestone 2, combat core
Punch (2-hit combo, recoil, pogo), shoot (bark wave), sugar, Sugar Heal, medicine flasks, hurt and death, campfires (light, rest, refill, save, enemy respawn), Defeat Screen with retry, the HUD, and a training dummy to hit in the test room. Decided: a pogo resets the air dash only, not the double jump.
