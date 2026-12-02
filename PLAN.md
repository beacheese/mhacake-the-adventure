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
| 2 | Punch, pogo, shoot, sugar, medicine flasks, hurt and death, campfires (light, rest, refill, save, enemy respawn), Defeat Screen and retry, HUD, training dummy | Rest, die, retry; confirm state is restored and the dummy respawns |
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
| 2 Combat core | **Done**, playtested in the test room; all feedback below is applied and tested (including walking while drinking and the pogo refilling both double jump and air dash) |
| 3 Enemies + Level 1 | **Next**: plan prepared (see "Next: Milestone 3" below), no code yet |
| 4 to 8 | Not started |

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

### Done in Milestone 2
- **Punch:** 2-hit combo with a 0.3 s recovery that mashing can't skip, +1 sugar per hit, light recoil, hit-stop and screen shake. Brownie moves at 40% speed while punching or shooting on the ground.
- **Pogo:**
  - **Trigger:** in the air, J or left click with an enemy up to 2 tiles below (20 px wide check) becomes a downward punch on its own. An enemy at Brownie's height gets a normal forward punch. Holding S/Down + J still forces a pogo.
  - **Hit:** the downward hitbox is 12 px wide and reaches about 14 px below his feet, live for 0.35 s, so it connects a little before his feet touch the enemy.
  - **Bounce:** a hit bounces Brownie up 80% of a jump, gives back both the double jump and the air dash (made easier after playtests; the 0.6 s dash cooldown still applies) and clears the punch recovery, so pressing J again on the way down chains pogos. Each hit gives +1 sugar like a punch.
  - **Miss:** a pogo that hits nothing has a 0.2 s recovery before the next punch.
  - **Tried and reverted:** a "stomp" version that only hit when his feet reached the enemy's head and then set him on it. It felt too strict.
  - Tuning (`combat` block): `pogoAutoWidthPx`, `pogoAutoDepthPx`, `pogoReachPx`, `pogoWidthPx`, `pogoTime`, `pogoHeightFraction`, `pogoMissRecovery`.
- **Bark wave:** 3 sugar, 2 damage, straight shot that stops at walls.
- **Medicine:** R, 0.8 s drink, +1 heart, 2 flasks refilled at campfires. Brownie walks at half speed and can do a low jump while drinking; a hit cancels it and the flask is lost.
- **Hurt and death:** −1 heart, knockback, 1 s flicker; at 0 hearts the die animation, then the Defeat Screen.
- **Campfires:** touching an unlit one lights it ("CANDLE LIT", yay) and counts as a rest; E at a lit one rests (dim, refill hearts and flasks, snapshot, enemies respawn, new respawn point), with a Travel / Stand up menu (Travel is greyed out until Milestone 6). Resting is blocked near enemies that block rest.
- **Defeat Screen** scene (generated by Build All): Retry restores the snapshot and puts Brownie resting at the last campfire, or restarts the level if no campfire was lit. Main Menu is greyed out until Milestone 6.
- **HUD:** hearts, sugar in groups of three, medicine, crumbs, golden cherries, message line, interact hint, "CANDLE LIT" banner, floating popups, rest dim.
- **Pickups:** `$` crumb (+2), `*` golden cherry, `m` medicine (refills a flask, stays if flasks are full); collected ids follow the campfire snapshot.
- **Test room:** two candles (start, tower top), a training dummy `d`, a spiky dummy `z` that hurts on touch, crumbs, a cherry and a medicine bottle. The old debug keys 1–8 are gone.
- **Mouse:** left click punches, right click barks.
- New code: `PlayerCombat`, `PlayerHealth`, `BarkWave`, `Damage` (hit interfaces, `EnemyRegistry`), `HitStop`, `SpriteFactory`, `CampfireData`, `Campfire`, `Pickup`, `TrainingDummy`, `EntitySpawner`, `UIFactory`, `HUD`, `MenuList`, `MenuItemView`, `RestMenu`, `DefeatScreen`. Data: `campfires.json`, `combat` block in `tuning.json`.

### Milestone 2 feedback applied
- **Sugar Heal removed** (Q key gone). Sugar now only pays for the bark wave; medicine flasks are the only heal outside campfires. The spec (§2, §4, §5, §6, §7, §8, §11, §12, §13) is updated.
- **Lighter punch recoil:** a connecting punch pushes Brownie back about 3 px over 0.06 s (was 6 px over 0.08 s). Set `recoilPx` to 0 in `tuning.json` to turn it off.
- **Easier pogo:** no need to hold Down any more; see the Pogo entry above for how it works now. The downward hitbox stays live 0.35 s (was 0.28 s).
- **Pogo refills:** a pogo hit first gave back only the air dash, then (one playtest) only the double jump; it now gives back both, to make the game easier.
- **Medicine on the move:** while drinking, Brownie walks at half speed (and can turn) instead of standing still; you set `medicineMoveMultiplier` to 0.5. He can do a low jump (55% height) from the ground, which uses up the double jump for that airtime. The drink lasts 0.8 s (was 0.5 s). No attack or dash during the drink.
- **Bug fixed:** a misplaced `else` made Brownie stop dead while drinking, punching or shooting on the ground. Walking at the tuned speeds now works in all three.
- **Mouse:** left click punches, right click barks (J and K still work).
- **Test room:** the second candle moved from the pocket beside the tower to the tower top.

### Notes for Milestone 3
- Real enemies implement `IDamageable` and `IRespawnable` and register with `EnemyRegistry`, like `TrainingDummy`. They set `BlocksRest` and `IsAggroed`, so rest blocking and the fight-music layer work.
- Enemies need the same pink-platform check as Brownie (physics ignores those platforms).
- Each enemy's white hit-flash needs a shader or material approach, because their sprites are animated (the dummy just tints a white box).
- Healing now comes only from flasks (2 per rest; medicine pickups: 2 in Level 1, 1 in Level 2, 0 in Level 3), so enemy damage and pickup placement should be tuned with that in mind.
- Pogo now refills the double jump and air dash, so bees and beetles placed over gaps can be used as stepping stones; place them with that in mind.
- `d` and `z` are test-only map characters; keep them out of Levels 1–3.

### Next: Milestone 3, enemies + Level 1 (Easy) — prepared, not started

**Build order** (each step compiles on its own):
1. Shared enemy pieces: `EnemyBase`, ground and platform check shared with Brownie, hit-flash shader, crumb drops, difficulty values.
2. Soldier Ant, Mercenary Bee, Bitter Beetle (+ `CoffeeBean`), each added to the test room first (`a`, `b`, `t`) so they can be tried before Level 1 exists.
3. Loader: `a b t`, tutorial signs `S`, level exit `D`, pits.
4. `Level1` scene and `level1.txt`, then playtest and tune.

**New files**
- `Scripts/Enemies/`: `EnemyBase`, `SoldierAnt`, `MercenaryBee`, `BitterBeetle`, `CoffeeBean`, `DropTable`.
- `Scripts/Level/`: `DifficultyConfig`, `TutorialSign`, `LevelExit`, `GroundProbe` (the pink-platform-aware ground check, pulled out of `PlayerController` so enemies use the same rules).
- `Shaders/SpriteFlash.shader`: unlit sprite shader with a "flash to white" amount (a plain text file, not a Unity YAML asset).
- Data: `difficulty.json`, `signs.json`, `levels/level1.txt`.
- Editor: `SceneGenerator` makes `Assets/Scenes/Level1.unity` with `LevelBootstrap` set to `level1` / meadow theme; `ArtCatalog` gets placeholder `sign` and `exit` objects.

**Enemies (spec §7, Level 1 values from §6)**

| | HP | Behaviour | Telegraph | Crumbs |
|---|---|---|---|---|
| Soldier Ant | 2 | Patrols, turns at walls and ledges (and pink-platform edges), contact damage 1 | none (contact only) | 3 |
| Mercenary Bee | 2 | Sine-wave hover around its spawn; when Brownie is near, flashes and swoops at where he was, then flies back | 0.5 s flash in Level 1 | 4 |
| Bitter Beetle | 3 | Stationary turret; when Brownie is in range, glows, then fires a coffee bean straight at him every 2 s | 0.5 s glow in Level 1 | 5 |

- All enemies: white hit-flash, small knockback on hit, a puff on death, crumbs pop out and fly to Brownie (no hunting for them). Contact damage 1.
- Aggro: an enemy is aggroed while Brownie is within ~6 tiles and it is attacking or chasing. Aggroed or within 8 tiles blocks resting (already built). Two or more aggroed enemies switch on the fight-music layer (`AudioManager.SetFightMode`), silent until audio arrives in Milestone 7.
- Beetles are built and tested now but first placed in Level 2, because the spec lists only ants and bees for Level 1.

**`difficulty.json`** (per level): speed ×0.8 / 1.0 / 1.3, attack rate ×0.8 / 1.0 / 1.3, telegraph 0.5 / 0.4 / 0.3 s. Enemies read their level's values when spawned.

**Level 1 — Cookie Meadow (~400 tiles wide, target ~5 min first-time)**
1. *Picnic Blanket* (campfire at the start). Signs: move, jump and double jump. Short tutorial ladder.
2. Punch section: single ants on flat ground, then an ant in a dip to teach the auto-pogo.
3. *Lollipop Grove* campfire. Signs: shoot, medicine. First bees, one at a time; a medicine pickup.
4. Dash and climb section: small pits to dash across, a taller ladder; an ant over a gap as a pogo stepping stone (pogo refills the double jump and dash).
5. *Wafer Bridge* campfire. Sign: resting at a campfire. A few pits, ants and bees mostly alone; the second medicine pickup.
6. Exit `D`.
- Golden cherries: 2, each off the main path (one up a side ladder, one below a drop you climb back out of).
- Crumbs: about 20 enemies × ~3.5 + ~40 crumb pickups × 2 ≈ 150 per full run (spec §8 anchor).
- Signs (from `signs.json`): move, jump, punch, pogo, shoot, dash, climb, medicine, campfire. Each sign shows its text in a box while Brownie stands near it.

**Decisions I'll use unless you say otherwise**
- **Pits:** falling into a pit costs 1 heart and puts Brownie back on the last safe ground he stood on (same rule the spec gives spikes and the chocolate river). Falling no longer sends him back to the campfire.
- **Level exit before Level 2 exists:** touching `D` plays yay and shows "Cookie Meadow cleared!"; it loads Level 2 from Milestone 4 on.
- **Forgiving defaults:** generous telegraphs, bees swoop at where Brownie *was* (so moving dodges them), and enemies over pits are placed so a missed pogo lands on ground, not in the pit.
- The test room stays as the sandbox: one ant, bee and beetle get added next to the dummies.

**How Milestone 3 will be tested**
- Test room: each enemy alone (hit, flash, knockback, death, crumbs, its telegraph); resting is blocked near them; dummies still work.
- Level 1: play start to exit with F3 on; report the time (target ~5 min) and crumbs collected (target ~150); rest blocked near enemies; dying sends you to the last candle with pickups restored as at that rest.
