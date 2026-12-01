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
| Git | Not a repository |

## Milestones (§13)

| # | Build | Test |
|---|---|---|
| 1 | `Tools > Cake Dog > Build All` (layers, placeholder art, animators, prefabs, scenes), Product Name, camera, input (including F and G), managers, Brownie movement and climb, a minimal ASCII loader with a test room | Move, jump, dash and climb; preview all 14 animations with a debug key |
| 2 | Punch, pogo, shoot, sugar, Sugar Heal, medicine flasks, hurt and death, campfires (light, rest, refill, save, enemy respawn), Defeat Screen and retry, HUD, training dummy | Rest, die, retry; confirm state is restored and the dummy respawns |
| 3 | Enemy base, ant, bee, beetle, full loader, difficulty config, Level 1 and tutorial signs | Play Level 1, time it with F3, check crumbs per run; resting is blocked near enemies |
| 4 | Hazards, bounce pads, melting platforms, rope climbing, Level 2, Gummy Bear | One-button test on the elite |
| 5 | Rat guard, Level 3, safe room, shop, King Cheddar; then Uncle Scoop's pity stock | Both phases, stagger, heal windows; each pity tier using a debug key for boss deaths |
| 6 | Main menu, how-to-play, pause, 3 cutscenes, Win Screen, transitions, Build Settings, campfire fast travel, Assist Mode | Full run from menu to credits; travel between all lit campfires; F9 level select |
| 7 | Ambient, SFX, music with fight-layer crossfade and boss music | Each area and fight transition |
| 8 | Polish, acceptance tests (§4, §7), Assist Mode check, playtime report, Windows build | Spec checklist (§0) on the build |

After each milestone: no Console errors, `Assets/README_SETUP.md` updated, and a summary of what was added, which menu items to run, and how to test.

SFX calls go in as each feature is built and stay silent until Milestone 7. Testing happens in Play mode, with Console errors pasted back for fixing.

## Changes from the earlier spec

| Change | Spec | Milestone |
|---|---|---|
| Title: Product Name and window title | Intro | 1 |
| Title on the main menu | Intro, §9 | 6 |
| `rest` animation | §2, §5 | 1 |
| F (Jelly Bomb) and G (Meteor Sprinkle) input actions | §2 | 1 (actions), 5 (behavior) |
| Campfires: lighting, "CANDLE LIT" banner, resting, enemy respawn, Stand up, new death and retry rules | §5 | 2 |
| Blocking rest near or aggroed enemies | §5 | 2 (distance), 3 (aggro) |
| Medicine flasks and refill pickups | §5 | 2 |
| `campfires.json` | §2, §5 | 2 |
| Progress that survives retries (boss deaths, pity tiers, pity items) | §3 | 2 (data), 5 (use) |
| Bigger Pouch replaces buying medicine | §8 | 5 |
| King Cheddar: 70 HP, 2-heart phase 2 attacks, Hollow Knight difficulty | §7 | 5 |
| Level 3 enemy speed ×1.3 | §6 | 5 |
| Crumb balance: about 150 per full Level 1 run | §8 | 3 (drops), 5 (prices) |
| Pity stock: Candy Cane Glove, Jelly Bomb, Whipped Cream Shield, Meteor Sprinkle, half price, "!" marker, HUD icons | §8, §12 | 5, after the fight works |
| Fast travel (Travel in the rest menu) | §5 | 6 |
| Assist Mode: F9, reduced damage, level select, "ASSIST" tag | §14 | 6, checked in 8 (not listed in §13) |
| Campfire crackle and new sound hooks | §11 | Hooks in 2 and 5, audio in 7 |

## Folder and file structure

```
.gitignore
PLAN.md
Assets/
  README_SETUP.md
  Scripts/
    Core/       GameState, CampfireSnapshot, PersistentProgress, SceneFlow,
                TransitionOverlay, AudioManager, GameTimer, InputActions, DataLoader,
                AssetCatalog, Layers, AssistMode, DebugTools
    Player/     PlayerController, PlayerStateMachine, PlayerStates, PlayerMotor,
                PlayerCombat, PlayerHealth, Hitbox, BarkWave, JellyBomb,
                MeteorSprinkle, CreamShield
    Enemies/    EnemyBase, SoldierAnt, MercenaryBee, BitterBeetle, RatGuard,
                CoffeeBean, DropTable
    Bosses/     BossBase, GummyBear, KingCheddar, BossAttacks, CheeseWheel,
                CheeseChunk, Shockwave, FloorMarker, ArenaController
    Level/      LevelLoader, LevelBootstrap, DifficultyConfig, CameraFollow, Campfire,
                EnemySpawner, Pickup, Hazard, BouncePad, MeltingPlatform, LockedGate,
                TutorialSign, LevelExit, Merchant, SafeRoomZone
    UI/         UIFactory, HUD, BossHealthBar, Popup, CandleLitBanner, RestMenu,
                TravelMenu, MainMenu, HowToPlay, PauseMenu, LevelSelect, ShopUI,
                DefeatScreen, WinScreen, DebugOverlay
    Cutscenes/  CutscenePlayer, CutsceneData
  Editor/       BuildAll, LayerSetup, ProjectSetup, PlaceholderArt, SpriteImportSetup,
                AnimatorGenerator, TileGenerator, PrefabGenerator, CatalogGenerator,
                SceneGenerator
  Scenes/       MainMenu, Level1, Level2, Level3, Cutscene, DefeatScreen,
                WinScreen                                              (generated)
  Prefabs/      (generated)
  Art/          Sprites/<Character>/, Tiles/, UI/, Panels/
  Audio/        Ambient/, Music/, SFX/
  Resources/
    AssetCatalog.asset                                                 (generated)
    Data/       levels/level1.txt, levels/level2.txt, levels/level3.txt,
                cutscenes/intro.json, cutscenes/boss_intro.json, cutscenes/ending.json,
                tuning.json, difficulty.json, shop.json, signs.json, campfires.json,
                strings.json, credits.json
```

All code is in the `CakeDog` namespace.

## Spec problems and proposed fixes

1. **Playtime is close to the limit.** §6 still lists the boss at 2–3 minutes while §7 says 3–4. Using §7, the targets add up to 15–18 minutes, and the requirement is over 15. Aim for about 18–20 first-time minutes before counting retries.
2. **The phase 2 heal window conflicts.** Cutting Retreat & Toss's 1.5 s window by 30% gives 1.05 s, below the required 1.3 s. That window stays at 1.5 s.
3. **Dash-through needs narrow bosses.** A dash covers about 40 px. Boss damage boxes stay about 22 px wide (art can be larger), with no solid collision between Brownie and enemies.
4. **Boss "open up" windows.** Bosses can be hit at any time except during the phase-transition roar. Attack pressure makes hitting outside punish windows risky, with no hidden armor.
5. **One-button test.** One button alone can't reach the elite, so the test uses movement plus one action button, with a debug warp to the arena. Assist Mode is off; the boss is checked with and without pity items.
6. **Assist Mode can't show the pity stock quickly.** Meteor Sprinkle needs 9 boss deaths. Proposed addition: a "+3 boss deaths" button in the pause menu, visible only in Assist Mode.
7. **No save to disk is specified.** Progress lasts while the game is open. Retry keeps boss deaths and pity items; Start on the main menu begins a new game and clears everything.

## Smaller choices

- **Tuning:** values live in `tuning.json`, so re-running setup never overwrites balance changes.
- **Art safety:** the placeholder generator only creates missing PNGs and never overwrites real art.
- **Audio:** a generated catalog references the clips in `Assets/Audio`; re-run `Build All` after adding files.
- **Level maps:** a few extra map characters mark arena bounds and the safe-room zone.
- **Level starts:** Picnic Blanket, Cave Mouth and Castle Gate sit at the player start, so arriving lights them and saves.
- **Safe room:** the campfire is on the path before Uncle Scoop, so it is lit before any purchase. Their interact ranges don't overlap.
- **Shop:** the flask from Bigger Pouch arrives filled. Half price rounds up (Peppermint costs 2 cherries).
- **Pity items:** pogo counts as a punch for the Glove. Thrown Jelly Bombs are saved at once. A hit blocked by the Shield does no damage or knockback and doesn't cancel healing.
- **Meteor:** the once-per-attempt use is spent only when the meteor falls. It can't be started during the roar, and it staggers once and resets the stagger counter.
- **Boss intro:** Level 3 reloads at the arena after the cutscene. The "seen" flag survives retries, so it doesn't replay.
- **Git:** Milestone 1 adds a Unity `.gitignore`. No repository setup or commits unless requested.

## Status

Planning only. No code written yet. Next step: Milestone 1.
