# MhaCake The Adventure — Build Spec

**Game title: MhaCake The Adventure** ("Mha" = หมา, dog in Thai). Use it for the main menu title, the window title and Player Settings → Product Name. Code namespace and tool menus stay `CakeDog`.

You are building a complete, playable 2D side-view action-platformer for a university course project (CSC265 final).
Single-player, cute dessert theme, pixel art. Combat feel inspired by Hollow Knight: tight controls, telegraphed enemy attacks, fair difficulty.

**Engine: Unity (C#), edited in VS Code — required by the course.**

**Before writing code:** read this whole spec, then reply with (1) a short implementation plan following the milestones in §13 and (2) the folder/file structure you intend to create. Then start Milestone 1.

---

## 0. Hard requirements (graded — every item must be met)

**Requirements**
- [ ] Gameplay **> 15 minutes** for a first-time player, **excluding** loading screens and cutscenes
- [ ] Main scenes: **Main Menu (with Quit)**, **Defeat Screen**, **Win / End Screen**
- [ ] Cutscenes (optional — we include 3)
- [ ] Tutorial (optional — we include one in Level 1)
- [ ] **Difficulty ramps by scene:** Level 1 Easy → Level 2 Normal → Level 3 (final) Hard
- [ ] **The game must NOT be winnable by spamming a single button** (see §4)

**To-do checklist**
- [ ] Protagonist
- [ ] Protagonist animations: **Idle, Walk, Dash, Attack, Hurt, Die, Climb, Yay**
- [ ] Attack mechanics: **Punch** and **Shoot**
- [ ] Lives: **≥ 3 hearts**
- [ ] Normal enemies + **Elite enemy**
- [ ] **Boss**
- [ ] Items: **Medicine** (restores hearts)
- [ ] Checkpoints (campfires, §5)
- [ ] **Merchant in front of the boss room**
- [ ] **Ambient sounds** (required)
- [ ] Music, fight music, boss music (optional — implement the system, fill with files if available)
- [ ] Scene transitions

---

## 1. Story

**Characters**
- **Brownie** — the protagonist. A round chocolate-sponge cake puppy with floppy cream ears and a cherry on top. Goofy, Kirby-like: chases its own tail, easily distracted, brave when it counts.
- **Princess Mochi** — a cake cat princess, Brownie's best friend. Mischievous, loves stealing the cherry off Brownie's head.
- **King Cheddar** — the boss. A pompous rat king living in the Cheesecake Castle who fences with a giant silver fork. Rats have been chased by cats all their lives, so he kidnaps the cat princess to serve her as the main dish at his coronation feast (the mouse wants to eat the cat).
- **Uncle Scoop** — an ice-cream cart merchant who sets up shop right before the boss room.

**Plot**
1. Brownie and Princess Mochi are having a picnic. Mochi steals Brownie's cherry and runs off; Brownie chases her, gets distracted chasing its own tail, and gets dizzy.
2. King Cheddar's rat army throws a net over Mochi and carries her away. Only her **bell** is left behind.
3. Brownie sniffs the bell and follows the scent: **Cookie Meadow** (ants preparing the feast) → **Chocolate Cave** (a hired Gummy Bear bodyguard; after defeating it Brownie hears Mochi's meow in the distance) → **Cheesecake Castle**.
4. A Hollow Knight-style duel with King Cheddar, who gets furious in phase 2.
5. Ending: Brownie frees Mochi. Mochi stares at King Cheddar... and the final shot before the end screen is Mochi chasing the king off-screen, with Brownie running behind, tongue out. Cat chases mouse again — order restored.

---

## 2. Tech setup (Unity — required by the course)

- **Engine:** **Unity 6000.6.10f1** (Unity 6). Every teammate installs exactly this Editor version through Unity Hub (mixed versions cause reimports and broken merges). Project template: **Universal 2D (URP)**.
- **Language / IDE:** C#, edited in **VS Code** (VS Code set as Unity's External Script Editor). Namespace `CakeDog`.
- **First step for you (Claude Code):** read `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json` to learn the Unity version and installed packages before writing anything.
- **Rendering:** URP **Pixel Perfect Camera**, reference resolution 320×180, Assets PPU 16; game view 1280×720 (×4). Sprite import settings: PPU 16, Filter Mode **Point**, Compression **None**. Camera follow with level bounds and pixel snapping (Cinemachine if installed, otherwise a simple custom follow script).
- **Physics:** Rigidbody2D (Dynamic, rotation frozen, interpolate) + colliders. Ground check via BoxCast. One-way platforms via `PlatformEffector2D`. Physics layers: Player, Enemy, Ground, OneWay, Hazard, Climbable, PlayerAttack, EnemyAttack, Pickup (created by the setup tool, §3).
- **Input:** Input System package. Define actions in code (or an `.inputactions` JSON asset):

| Action | Keys |
|---|---|
| Move left/right | A/D, ←/→ |
| Up/Down (climb; Down on a one-way platform drops through it) | W/S, ↑/↓ |
| Jump (press again in the air to double jump) | Space |
| Punch | J or left mouse button (in the air above a nearby enemy, it becomes a pogo punch automatically; holding Down also forces it) |
| Shoot | K or right mouse button |
| Dash | L / Shift |
| Use Medicine | R |
| Throw Jelly Bomb (pity item) | F |
| Meteor Sprinkle (pity item, hold) | G |
| Interact / advance dialog | E |
| Pause / skip cutscene | Esc |

- **Tile size:** 16×16. Brownie sprite ≈ 16×16.
- **UI:** TextMeshPro. **In-game text in English** (avoids Thai font asset issues). All display strings live in data files.
- **Placeholder art:** the team will draw the real pixel art later. Generate simple placeholder sprites (colored shapes with a visible facing direction), e.g. with an editor tool that writes PNGs via `Texture2D.EncodeToPNG`. Rules:
  - Sprite sheets live in `Assets/Art/Sprites/<Character>/` and are named `<character>_<anim>.png`: a horizontal strip of 16×16 frames (larger frame size allowed for bosses, documented in the README)
  - Brownie's animations are named exactly: `idle, walk, jump, fall, dash, attack, attack_down, shoot, heal, hurt, die, climb, yay, rest`. Enemies use the subset they need.
  - Replacing a placeholder PNG with real art of the same name and frame layout must not require code changes — only re-running the setup tool.
- **Animation:** Unity **Animator**, generated by the setup tool: one AnimationClip per sprite strip and one AnimatorController per character, **states only, no transition graph**. The player/enemy state machines in code call `animator.Play("<anim>")` directly.
- **Tunable values** (speeds, HP, damage, prices, timings, difficulty multipliers) are `[SerializeField]` fields or live in the JSON data files. All numbers in this spec are **starting values** — tune by feel.
- Code comments in English. No copyrighted assets of any kind.

### Unity workflow rules (important)
Unity scene (`.unity`) and prefab (`.prefab`) files are YAML full of internal IDs and GUIDs. **Do not hand-write or hand-edit them.** Instead:
1. **Build as much as possible from code at runtime.** Each gameplay scene only needs a bootstrap object; the level loader builds tilemaps and spawns entities from the ASCII map. Menus and HUD can be built from code too.
2. **Anything that must exist as an asset** (scenes, prefabs, tile assets, animation clips/controllers, layers/tags, the Build Settings scene list) **is generated by Editor scripts** in `Assets/Editor/`, exposed as menu items such as `Tools > Cake Dog > Build All`. Tools must be **idempotent** (safe to re-run after every pull or art change).
3. Managers (`GameState`, `SceneFlow`, `AudioManager`, `GameTimer`) are singletons created automatically with `[RuntimeInitializeOnLoadMethod]` + `DontDestroyOnLoad`, so pressing Play in any level scene works for testing.
4. If a package is missing (Input System, TextMeshPro, 2D Tilemap, Cinemachine…), add it to `Packages/manifest.json` and tell me; Unity resolves it when the editor regains focus.
5. I test in Play mode and paste Console errors back to you. The Unity Editor is usually open, so only use command-line batch mode (`-batchmode -quit`) to check compilation if I say the editor is closed.
6. Maintain `Assets/README_SETUP.md`: which menu items to run, in what order, and how to test each milestone.

### Suggested structure
```
Assets/
  Scripts/    Core/ (GameState, SceneFlow, AudioManager, GameTimer), Player/, Enemies/, Bosses/, Level/, UI/, Cutscenes/
  Editor/     setup tools (layers, placeholder art, animators, tiles, prefabs, scenes, Build Settings)
  Scenes/     MainMenu, Level1, Level2, Level3, Cutscene, DefeatScreen, WinScreen   (generated)
  Prefabs/    generated by setup tools
  Art/        Sprites/, Tiles/, UI/
  Audio/      Ambient/, Music/, SFX/
  Resources/
    Data/     levels/*.txt, cutscenes/*.json, shop.json, signs.json, campfires.json, difficulty.json, credits.json
```

---

## 3. Architecture

- **`GameState`** (singleton): current/max hearts, sugar, medicine (current + capacity), crumbs (currency), golden cherries, owned upgrades, collected-pickup IDs, defeated elite/boss flags, **campfire snapshot** (scene, campfire ID, and a copy of the above). Kept **outside** the snapshot so they survive retries: `bossDeaths`, unlocked pity tiers, purchased pity items
- **`SceneFlow`** (singleton): all scene changes go through it with a transition (fade to black on a persistent overlay canvas; optional circular iris-wipe centered on Brownie). Also tells the single `Cutscene` scene which cutscene JSON to play next.
- **`AudioManager`** (singleton): separate AudioSources for ambient, two music sources (for crossfades) and a small SFX pool; volumes controlled in code (no AudioMixer required). API: `PlaySfx(name)`, `SetAmbient(name)`, `PlayMusic(name)`, `SetFightMode(bool)` (crossfade to fight layer), boss-music switch. Clips loaded by name; missing clips fail silently.
- **`GameTimer`** (singleton): gameplay timer that counts only while the player has control (paused during cutscenes, menus, pause, transitions, defeat/win screens). **F3** toggles a debug overlay (timer + FPS). The Win screen shows total play time — proof of the >15 min requirement.
- **Player:** explicit state machine in C# (Idle, Walk, Jump, Fall, Dash, Attack, AttackDown, Shoot, Heal, Climb, Hurt, Dead, Yay)
- **Enemy base class:** HP, contact damage, knockback, white hit-flash, death effect, drop table, reads difficulty multipliers

### Level authoring
Levels are **ASCII text maps** in `Assets/Resources/Data/levels/*.txt` (1 char = 1 tile), parsed at load time into Unity **Tilemaps** (solid: `TilemapCollider2D` + `CompositeCollider2D`; one-way: separate tilemap with `PlatformEffector2D`; climbable and hazards: trigger tilemaps) plus entity prefab instances. Each entity gets a stable ID (level + grid position) for collected-pickup tracking.

```
#  solid ground (tile style per level theme)
=  one-way platform
H  climbable (licorice rope / candy-cane ladder)
^  rock-candy spikes (1 damage + respawn at last safe ground)
~  chocolate river (same as spikes)
J  jelly bounce pad
I  melting ice-cream platform
P  player start
C  campfire (checkpoint; name from campfires.json, in order of appearance)
a  soldier ant    b  mercenary bee    t  bitter beetle    r  rat guard
$  crumb pickup   *  golden cherry    m  medicine pickup
S  tutorial sign (text from signs.json, in order of appearance)
L  locked gate (opens when the elite is defeated)
G  gummy bear arena
M  merchant       K  King Cheddar arena
D  exit to next scene
```

---

## 4. Anti-spam rule — no single-button win

This is a graded requirement. Enforce it through design:

- **Punch** has a 2-hit combo followed by a 0.3 s recovery; mashing does not speed it up.
- **Punch recoil:** every punch that connects pushes Brownie back a little (~3 px), so you can't stand inside an enemy and mash.
- **Shoot costs sugar**, and sugar is only earned by landing punches → shots can't be spammed.
- **Every enemy attack must be avoided with jump or dash** — contact damage plus telegraphed attacks mean standing still and punching gets you hurt.
- **Rat Guard** (Level 3) blocks frontal punches and shots with a cracker shield → you must jump over it or dash behind it.
- **Elite and boss** use attacks that each have one correct answer (dash through, jump over, back off) and only open up during short punish windows (§7).
- **Healing** (Medicine 0.8 s, limited flasks) slows Brownie down (~50% walk speed; a low jump is allowed, no double jump, attacks or dash) and is cancelled by any hit → it must be timed into safe windows.

**Acceptance test:** a playtest where the player uses left/right movement plus exactly one other key (jump and dash count as that key) must fail to get past the Gummy Bear elite. In particular, mashing punch with only left/right movement must fail.

---

## 5. Player — Brownie

Animations rely on **squash & stretch** (3–4 frames per animation is enough).

| Action | Behavior (starting values) |
|---|---|
| Walk | 90 px/s, bouncy squash |
| Jump | Fixed height (~3.25 tiles) plus one **double jump**: press Space again in the air (~2.6 tiles, 80% of a jump). Landing or grabbing a ladder gives the double jump back. Coyote time 0.1 s, jump buffer 0.1 s |
| Dash | Roll forward, 0.15 s at ~3× walk speed, 0.6 s cooldown, **invincible during dash**, 1 air dash per airtime |
| Climb | Press Up/Down while overlapping `H` to grab. 60 px/s. Jump to let go. No attacks while climbing; taking damage knocks Brownie off |
| Drop down | Press Down (S) while standing on a one-way platform: Brownie falls straight through it (no hop). Does nothing on solid ground. At the top of a ladder, Down climbs the ladder instead |
| Punch (Attack) | Paw punch, hitbox ~20 px ahead, 1 dmg, 2-hit combo + 0.3 s recovery. On hit: Brownie recoils back slightly (~3 px). **Each hit on an enemy or boss gives +1 sugar** (max 9) |
| Pogo punch | In the air, press Punch with an enemy close below Brownie (within ~2 tiles) → he punches downward instead of forward (holding Down forces it). Mash Punch while bouncing to chain pogos. On hitting an enemy or boss, Brownie bounces up (≈80% of jump height) and both the double jump and the air dash come back (the 0.6 s dash cooldown still applies). Lets the player answer "jump over the attack" with "hit on the way down" |
| Shoot | **Bark wave** projectile, costs 3 sugar, 2 dmg, travels straight |
| Medicine | Press R on the ground: 0.8 s drink → +1 heart. Works like Estus flasks: capacity **2** (3 with the Bigger Pouch), **refilled at campfires**. Medicine pickups in levels refill 1 flask. The only way to heal outside campfires; Brownie can walk at ~50% speed and do a low jump (~55% of a normal jump) while drinking, but can't double jump (that airtime's double jump is used up), attack or dash, and a hit cancels it (the flask is lost) |
| Hurt | −1 heart, knockback, 1.0 s invincibility with flicker |
| Die | Cream slides off, cake collapses → Defeat Screen |
| Rest | Sits by the campfire, eyes closed, little "z" floating up (loop) |
| Yay | Happy jump with sparkles. Plays when lighting a campfire, buying an item, picking up a golden cherry, clearing a level, and on the Win screen |

Start with **3 hearts** (max can be raised to 5). Add hit-stop (~0.05 s) and small screen shake on hits.

### Death & retry
Hearts reach 0 → Die animation → transition → **Defeat Screen**: "Brownie got squished!" with **Retry** (from the last campfire) and **Main Menu**.
On retry, Brownie wakes up at the last campfire he rested at: hearts full, medicine refilled, crumbs/cherries/upgrades as they were at that rest. Pickups collected before that rest stay collected; everything after resets.

### Campfires (checkpoints) — Dark Souls bonfire feel
A campfire is a giant birthday candle stuck in a cupcake.
- **Lighting:** the first time Brownie touches an unlit campfire it lights up with a big **"CANDLE LIT"** banner and the `yay` animation. Lighting counts as a rest.
- **Resting:** press **E** at a lit campfire. Brownie plays `rest`, the screen dims briefly (~0.5 s), and:
  - hearts are fully restored
  - medicine flasks are refilled to capacity
  - progress is saved (crumbs, cherries, upgrades, collected pickups, defeated elite/boss, this campfire as the respawn point)
  - **regular enemies respawn** (elite, boss, opened gates and collected pickups stay as they are)
  - sugar stays as it is
- While resting, a small menu opens: **Travel** / **Stand up** (any movement input also stands up).
- **Can't rest while enemies are close** (any enemy within ~8 tiles or aggroed): show "You can't rest with enemies nearby".
- **No leveling** — a campfire heals, refills, saves and lets you travel.
- **Fast travel:** choosing **Travel** lists every campfire lit so far, grouped by level, with its name. Picking one fades out, loads that level if needed and places Brownie resting at that campfire — **arriving counts as a rest** (heal, refill, save, enemies respawn, new respawn point). Only lit campfires appear, so the safe room can only be reached by travel after walking there once. Useful for going back for missed golden cherries.
- Campfire names (in `Resources/Data/campfires.json`): Level 1 — *Picnic Blanket* (level start), *Lollipop Grove*, *Wafer Bridge*; Level 2 — *Cave Mouth*, *Jelly Falls*; Level 3 — *Castle Gate*, *Uncle Scoop's Corner* (safe room).
- Dying always sends Brownie back to the last campfire he rested at.

---

## 6. Difficulty by scene

Difficulty values live in `Resources/Data/difficulty.json` and are applied by the level loader.

| | Level 1 — Cookie Meadow | Level 2 — Chocolate Cave | Level 3 — Cheesecake Castle |
|---|---|---|---|
| Difficulty | **Easy** | **Normal** | **Hard** |
| Enemies | Ants, bees | + Bitter beetles | All + Rat guards |
| Grouping | Mostly single enemies | Pairs | Mixed groups of 3–4 |
| Enemy speed / attack rate | ×0.8 | ×1.0 | ×1.3 |
| Attack telegraph | 0.5 s | 0.4 s | 0.3 s (always still visible) |
| Hazards | A few pits | Chocolate river, bounce pads, melting platforms | All previous + rock-candy spikes |
| Climbing | Short tutorial ladders | Ropes over the chocolate river | Long vertical tower climb under fire from bees |
| Campfires | 3 | 2 | 1 + safe room |
| Medicine pickups (refill 1 flask) | 2 | 1 | 0 |
| Golden cherries | 2 | 2 | 1 |
| Ends with | Exit | Elite: Gummy Bear | Merchant → Boss: King Cheddar |
| Target first-time playtime | ~5 min | ~7 min | ~5 min + boss ~3–4 min |

The targets add up to about 20 minutes. Aim for **18–20 minutes for a first-time player before retries**, so the >15 minute requirement still holds for a player who never dies.

**Level 3 and the boss are tuned to Hollow Knight difficulty** (see §7). Levels 1 and 2 stay Easy and Normal — the difficulty ramp is a graded requirement.

Level 1 includes **tutorial signs**: move, jump, punch, pogo punch, shoot, dash, climb, medicine, campfire (rest). Place a few enemies where pogo and shooting are worth practicing before the elite.

Starting size: each level ~350–500 tiles wide with vertical sections. **Adjust lengths after measuring with the gameplay timer** — a developer plays much faster than a first-time player.

---

## 7. Enemies

Every enemy attack has a **visible telegraph** (wind-up animation or flash). All enemies drop crumbs.

**Normal**
- **Soldier Ant** — HP 2. Patrols, turns at walls/edges, contact damage. Teaches punching.
- **Mercenary Bee** — HP 2. Hovers in a sine wave, swoops at the player every few seconds. Teaches shooting.
- **Bitter Beetle** — HP 3. Stationary turret, fires a coffee bean every 2 s when the player is in range. Teaches dashing through bullets.
- **Rat Guard** (Level 3 only) — HP 4. Walks toward the player holding a cracker shield that blocks frontal punches and shots. Lunges with a spear (telegraphed). Must be hit from behind or above → jump over / dash behind.

**Elite — Giant Gummy Bear** (end of Level 2, King Cheddar's hired bodyguard)
- HP 20. Arena locks on entry; fight music starts; unlocks on defeat.
- **Jump Slam:** shockwaves travel along the floor both ways → jump
- **Bounce Charge:** bounces across the arena → dash through or over
- At 50% HP: **splits into 2 small bears** (HP 6 each, same sprite at half scale, faster)
- On defeat: opens the locked gate `L`, short "meow" sound cue from the distance

**Boss — King Cheddar** (Level 3, after the merchant) — a **Hollow Knight-style duel**

The fight is a rhythm: **read → dodge → punish → (heal) → repeat**.
```
Boss telegraphs an attack
  → Brownie dodges (dash through / jump over / back off)
  → punish window: 2–3 punches or a pogo (+sugar)
  → safe gap? drink medicine, or spend 3 sugar to bark for damage
  → next attack
```

**Design rules**
- **Arena:** flat floor, walls on both sides, one screen wide (camera locked). No ladders, no platforms — pure footwork.
- **One attack = one correct answer.** Each attack is built to be avoided by a specific move (tables below), and its telegraph pose must make that answer readable.
- **Every attack ends in a recovery the player can punish** (lengths listed per attack).
- **Heal windows are deliberate:** at least one attack per phase leaves a gap of ≥ 1.3 s for a player who dodged well — room for the 0.8 s medicine drink with margin. Drinking during a short recovery should be a gamble.
- Contact damage and most attacks deal 1 heart. In phase 2, **Double Lunge** and **Lunge → Slam** deal **2 hearts**.
- **Attack selection:** weighted random by distance to Brownie (near/far), never the same attack twice in a row. Idle gap between attacks: 0.4–0.7 s in phase 1, 0.2–0.4 s in phase 2.
- **No minions** — it's a duel.
- **Hitboxes:** the boss's damage box may be narrower than its sprite so a dash can pass through it (a dash covers ~40 px). If the damage box looks much smaller than the sprite in playtests, increase the dash distance instead of shrinking hitboxes further.
- **HP 70.** Punch 1 dmg, bark 2 dmg, peppermint bark 4 dmg. Target 3–4 minutes for a player who doesn't die.
- Boss HP bar at the bottom of the screen. Boss music on fight start.

**Phase 1 (100–50% HP) — the fencer**

| Attack | Telegraph | Correct answer | Punish window |
|---|---|---|---|
| Fork Lunge | Crouches, fork glints (0.4 s) | **Dash through** him (i-frames) or jump over | Fork stuck in the floor: 1.0 s |
| Fork Flurry (when near) | Rears back (0.35 s) | Back off, or dash behind him | 0.6 s after the 3rd jab |
| Leap Slam | Jumps high; a shadow tracks Brownie | Dash away from the shadow, then **jump** the small shockwaves | Lands dizzy: 1.2 s |
| Cheese Wheel | Throw wind-up (0.4 s) | **Jump** the wheel, and again when it rebounds off the wall | Throw recovery: 0.6 s |
| Retreat & Toss | Hops back to the wall, tosses 3 arcing cheese chunks (landing spots marked) | Stay out of the marked spots | **Heal window ≈ 1.5 s** |

**Stagger:** every 8 damage, King Cheddar trips and lies dizzy for 2.0 s → free hits or a safe heal.

**Phase transition (at 50%):** he snaps his fork back and roars (1.5 s, invulnerable, pushes Brownie back). This is the intended breather — the "heal now" moment.

**Phase 2 (50–0% HP) — furious** (red face, steam from his ears): ×1.25 speed, telegraphs never shorter than 0.3 s, punish windows ~30% shorter, stagger every 10 damage.

| Attack | Telegraph | Correct answer | Punish window |
|---|---|---|---|
| Double Lunge | Lunge glint, then turns and glints again (0.35 s each) | **Dash through twice** — make sure the timing fits the 0.6 s dash cooldown | 0.8 s after the second |
| Cheese Rain | Leaps to the back wall; floor shadows appear in a pattern with gaps (0.6 s) | Walk/dash between shadows; ends in a Leap Slam | Same as Leap Slam |
| Lunge → Slam | Lunge, then immediately a Leap Slam | Dash through, then dash away + jump | 1.0 s |
| Phase-1 attacks | Faster versions | Same answers | Shorter |

Retreat & Toss stays in phase 2 (4 chunks) so a heal window still exists — don't remove it, or phase 2 becomes impossible to heal in.

**Feel acceptance (checked in Milestone 8):**
- A player who only mashes punch must lose.
- After each death, a first-time player should be able to tell what hit them (every hit was telegraphed).
- **Hollow Knight difficulty:** a first-time player is expected to die to King Cheddar several times. A skilled player who has learned the patterns can still win **without buying anything**. Purchases only add margin (Bigger Pouch, Heart Macaron, Sugar Jar) or shorten the fight (Peppermint). Retries count toward gameplay time.

---

## 8. Merchant — Uncle Scoop (ice-cream cart)

In a **safe room right before the boss arena**, next to a campfire. Press E to open the shop (item list, price, owned/count state, buy). Prices live in `Resources/Data/shop.json`.

**Currencies**
- **Crumbs** — dropped by enemies, found as pickups
- **Golden Cherries** — 5 hidden off the main path (2 / 2 / 1)

| Item | Effect | Price |
|---|---|---|
| Bigger Pouch | +1 medicine capacity, 2 → 3 (once) | 120 crumbs |
| Heart Macaron | +1 max heart (once) | 150 crumbs |
| Sugar Jar | +3 max sugar — stores one extra bark (once) | 100 crumbs |
| Peppermint Candy | Shots deal ×2 to King Cheddar (once) | 3 golden cherries |

Balance so a typical run earns enough crumbs for ~2 items. Balance anchor: one full Level 1 run (~5 min, fighting most enemies) should earn ~150 crumbs, so farming at old campfires is slow but worth it.
Greeting: *"The rat king's feast is right through that door. Fancy a snack before you go?"*

### Uncle Scoop's pity stock (unlocks when the player keeps losing to the boss)
`GameState` counts **deaths in the King Cheddar arena** (`bossDeaths`). As it grows, Uncle Scoop starts talking to the player and adds stronger items to his shop.

- **Unlocks are permanent.** `bossDeaths`, unlocked tiers and bought items are **not** part of the campfire snapshot, so retrying never resets them.
- **Bought items are never lost.** Permanent items stay forever; consumables are only used up when used (Jelly Bombs thrown in a failed attempt stay used).
- **Closing the shop saves**, so crumbs spent stay spent and a retry can't refund them.
- Crumbs can be farmed by fast-traveling to old campfires (enemies respawn on rest).
- **Still no one-button win:** every pity item is limited (per carried count or once per fight), and the boss still has to be dodged. A player who never dies never sees this stock, so the fight stays Hollow Knight-hard for skilled players.

| Boss deaths | Uncle Scoop says | New items |
|---|---|---|
| 0 | *"The rat king's feast is right through that door. Fancy a snack before you go?"* | Normal stock |
| 3 | *"Back again? You look a bit... squished. I found something in the back."* | **Candy Cane Glove** — permanent: punches deal 2 damage to King Cheddar (instead of 1) — 150 crumbs<br>**Jelly Bomb** — consumable, carry max 3: press **F** to throw in an arc, 4 damage on hit — 25 crumbs each |
| 6 | *"Okay, okay. Between you and me, this one's from my secret stash."* | **Whipped Cream Shield** — permanent: blocks the first hit Brownie takes in each boss attempt (recharges on retry) — 200 crumbs |
| 9 | *"Kid, I'm calling in the big one. Literally. Look up."* | **Meteor Sprinkle** — permanent, **once per boss attempt**: hold **G** for 1.2 s (Brownie can't move and can be interrupted), then a giant candy meteor crashes onto King Cheddar for 14 damage (20% of his HP) and staggers him — 300 crumbs |
| 12+ | *"Honestly? Take it half price. I believe in you."* | **Everything in the shop costs 50% less** |

When a new tier unlocks, show a small "!" over Uncle Scoop the next time the player enters the safe room.

---

## 9. Scenes & flow

```
Main Menu ──New Game──> Cutscene: Intro ──> Level 1 (Easy) ──> Level 2 (Normal) ──> Level 3 (Hard)
    │                                                                                │
   Quit                                                    safe room + Merchant ──> Cutscene: Boss Intro ──> Boss
                                                                                                      │
              Any level: hearts = 0 ──> Defeat Screen (Retry from campfire / Main Menu)                │
                                                                                                      ▼
                                                                          Cutscene: Ending ──> Win / End Screen
```

| Scene | Content |
|---|---|
| **Main Menu** | Title, Brownie idling on a dessert plate. **Continue** (only if a save exists), **New Game** (asks to confirm before overwriting a save), **How to Play** (controls), **Quit** |
| **Defeat Screen** | Squished Brownie, "Brownie got squished!", **Retry** (from the last campfire), **Main Menu**, short defeat jingle |
| **Win / End Screen** | Brownie and Mochi playing the `yay` animation, "Thanks for playing!", **total play time**, scrolling credits (team + asset credits from `credits.json`), **Main Menu** |
| Levels 1–3 | See §6 |
| Pause menu | Resume / Retry from last campfire / Main Menu |

**Continue** (main menu) loads the autosave (§15) and places Brownie resting at the last campfire.

Every scene change uses `SceneManager` transitions.

---

## 10. Cutscenes

Data-driven: still image panels (placeholders) + typewriter dialog box. E/Space advances, Esc skips. Content in `Resources/Data/cutscenes/*.json`, played in the single `Cutscene` scene.

**Intro**
1. *[Picnic on a checkered blanket]* — Mochi: "Your cherry looks tastier on MY head!" *(she grabs it and runs)*
2. *[Brownie chasing Mochi, then spinning after its own tail]* — Brownie: "Come back! ...ooh, a tail!"
3. *[Rats throw a net over Mochi; King Cheddar on a cheese throne]* — King Cheddar: "At last! The cat princess will be the main dish of my coronation feast!"
4. *[Brownie alone, dizzy, holding Mochi's bell]* — Brownie: "Mochi?! ...*sniff sniff*... I've got your scent. Hang on!"

**Boss Intro**
1. *[Feast hall. Mochi tied up in a giant serving dish]* — Mochi: "Brownie! Took you long enough!"
2. *[King Cheddar draws a giant silver fork]* — King Cheddar: "A cake dog? Ha! You'll make a fine dessert after the main course!"
3. Brownie: "Nobody eats my best friend!"

**Ending**
1. *[King Cheddar dizzy on the floor, his fork bent. Brownie unties Mochi]* — Mochi: "...Thanks, Brownie. You can have your cherry back."
2. *[Mochi slowly turns to look at King Cheddar]* — King Cheddar: "N-now now, let's talk about this..."
3. *[Mochi chases the king off-screen; Brownie runs behind, tongue out]* — Brownie: "Wait for meee!"
4. → Win / End Screen

---

## 11. Audio

**Ambient (required)** — one loop per area via `AudioManager.SetAmbient()`:
- Main Menu: soft kitchen ambience
- Level 1 Cookie Meadow: wind, birds, crunchy wafer leaves
- Level 2 Chocolate Cave: cave drips, bubbling chocolate
- Level 3 Cheesecake Castle: castle echo, distant rat squeaks, faint feast drums
- Safe room: calm version of castle ambience + crackling campfire + ice-cream cart jingle

**SFX hooks:** footstep, jump, land, punch, punch hit, pogo bounce, bark shot, dash, climb, heal complete, hurt, die, crumb pickup, cherry pickup, medicine drink, campfire light, campfire rest, shop buy, yay, enemy hit, enemy die, shield block, boss telegraph glint, boss attacks, boss stagger, boss roar, jelly bomb throw/burst, shield block (cream), meteor whistle + impact, UI click/confirm.

**Music (optional, system must support it):** menu theme, level theme, **fight layer** (crossfade in when an arena locks or ≥2 enemies are aggroed, out when clear), **boss theme**, win jingle, defeat jingle.

**Sources:** placeholder silence is fine for now. Real audio comes from CC0 libraries (e.g., Kenney, OpenGameArt filtered by CC0, Freesound filtered by CC0) or is made by the team. Every third-party asset gets an entry in `Resources/Data/credits.json` (shown on the Win screen).

---

## 12. HUD

- Top-left: hearts, sugar meter (split into 3-sugar segments so the player sees when a bark is ready), medicine flasks (current/capacity)
- Top-right: crumbs, golden cherries
- Bottom: boss/elite HP bar during those fights
- During the boss fight, if owned: Jelly Bomb count, Meteor Sprinkle ready/used icon, Whipped Cream Shield icon
- "+N crumbs" popups; "CANDLE LIT" banner with Brownie's `yay`

---

## 13. Milestones (work in this order)

After each milestone: make sure the code compiles with no Console errors, update `Assets/README_SETUP.md`, then give a short summary of what was added, **which menu items I must run**, and **how to test it** in Play mode.

1. **Setup & movement**, in two parts. **Stop after 1a** so I can test; continue with 1b when I say so.
   - **1a — Tooling:** read the project's Unity version/packages, add missing packages, `Tools > Cake Dog > Build All` (layers, placeholder art generator, sprite import, animator generator, test scene), singleton managers, input actions
   - **1b — Movement:** Brownie movement incl. **climb**, all animation states with placeholders, Pixel Perfect Camera follow with level bounds, ASCII test room
2. **Combat core** — punch (light recoil + pogo), shoot, sugar, medicine flasks, hurt/die, **campfires** (light, rest, refill, save, enemy respawn), **Defeat Screen + retry**, HUD
3. **Enemies + Level 1 (Easy)** — ant, bee, beetle, ASCII level loader, difficulty config, Level 1 with tutorial signs
4. **Level 2 (Normal) + Elite** — hazards, bounce pads, melting platforms, rope climbing, Gummy Bear
5. **Level 3 (Hard) + Merchant + Boss** — rat guard, safe room, shop UI, King Cheddar duel (two phases, punish windows, stagger, heal windows); then, once the fight works, **Uncle Scoop's pity stock** (§8)
6. **Flow** — main menu (**Continue / New Game / How to Play / Quit**), how-to-play, pause, **save to disk (§15)**, cutscene system + 3 cutscenes, **Win / End Screen** with play time and credits, scene transitions, all scenes registered in Build Settings by the setup tool, **campfire fast travel** between levels
7. **Audio** — ambient per area, SFX hooks, music system with fight-layer crossfade and boss music
8. **Polish & verification** — hit-stop, screen shake, hit flash, particles; run the **one-button test** (§4), check the boss **feel acceptance** list (§7), report gameplay time from the timer, and make a Windows build (the Quit button only works in a build, not in the editor)

If something here is ambiguous or technically problematic, make a reasonable choice, note it in your summary, and keep going. Ask before major deviations from the design.

---

## 14. Assist Mode (for the class demo)

Hidden and **off by default**. Toggled with **F9 in the pause menu**. While on: damage to Brownie is halved and rounded down (1-heart hits deal 0, 2-heart hits deal 1), and a **level select** is available in the pause menu (Level 1, Level 2, Level 3, safe room, boss arena). A small "ASSIST" tag shows on the HUD so it is never on by accident. While Assist Mode is on, the pause menu also has a **+3 boss deaths** button that raises `bossDeaths` by 3, so every pity-stock tier (§8) can be shown in a short demo. Purpose: show every feature during a short presentation even if the presenter can't beat the Hollow Knight-level boss live.

---

## 15. Save to disk

- **File:** one JSON file, `savegame.json`, in `Application.persistentDataPath`. It holds a format version, the campfire snapshot, the progress that survives retries (`bossDeaths`, unlocked pity tiers, pity items, boss-intro-seen flag) and total play time.
- **When:** autosave whenever the campfire snapshot is saved — **resting** (including lighting a campfire and arriving by fast travel), **closing the shop**, and **starting a level** (the level-start campfire).
- **Writing:** write to a temporary file, then replace the save, so a crash never leaves a half-written file. If the file can't be read, treat it as missing and keep a `.bak` copy.
- **Main menu:** **Continue** appears only if a valid save exists. It restores the snapshot and the retry-surviving progress and places Brownie resting at the last campfire (this counts as a rest). **New Game** asks "Overwrite your saved game?" before it starts; the old save stays on disk until the new game's first autosave replaces it.
- **Retry** (§5) restores from the in-memory snapshot and never reads the file. Assist Mode (§14) is not saved and is off on every launch.
