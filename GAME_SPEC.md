# MhaCake The Adventure — Build Spec

**Game title: MhaCake The Adventure** ("Mha" = หมา, dog in Thai). Use it for the main menu title, the window title and Player Settings → Product Name. Code namespace and tool menus stay `CakeDog`.

You are building a complete, playable 2D side-view action-platformer for a university course project (CSC265 final).
Single-player, cute dessert theme, **soft pastel HD low-poly art (not pixel art)**. Combat feel inspired by Hollow Knight: tight controls, telegraphed enemy attacks, fair difficulty.

**Engine: Unity (C#), edited in VS Code — required by the course.**

**Before writing code:** read this whole spec, then reply with (1) a short implementation plan following the milestones in §13 and (2) the folder/file structure you intend to create. Then start Milestone 1.

---

## 0. Hard requirements (graded — every item must be met)

**Requirements**
- [ ] Gameplay **> 15 minutes** for a first-time player, **excluding** loading screens and cutscenes
- [ ] Main scenes: **Main Menu (with Quit)**, **Defeat Screen**, **Win / End Screen**
- [ ] Cutscenes (optional — we include 3)
- [ ] Tutorial (optional — signs in the Dessert Forest zone)
- [ ] **Difficulty ramps by scene:** Scene 1 Outdoor (Easy) → Scene 2 Castle (Normal) → Scene 3 Boss Room (Hard) (§6). Each is its own Unity scene, loaded with a transition
- [ ] **The game must NOT be winnable by spamming a single button** (see §4)

**To-do checklist**
- [ ] Protagonist
- [ ] Protagonist animations: **Idle, Walk, Dash, Attack, Hurt, Die, Climb, Yay**
- [ ] Attack mechanics: **Punch** and **Shoot**
- [ ] Lives: **≥ 3 hearts**
- [ ] Normal enemies + **Elite enemy** (the Rat Guard, §7)
- [ ] **Boss**
- [ ] Items: **Medicine** (restores hearts)
- [ ] **Score:** points from items and from defeating enemies (§12a)
- [ ] Checkpoints (campfires, §5)
- [ ] **Merchant in front of the boss room**
- [ ] **Ambient sounds** (required)
- [ ] Music, fight music, boss music (optional — implement the system, fill with files if available)
- [ ] Scene transitions

---

## 1. Story

**Characters**
- **Creampup** — the protagonist. A round vanilla-orange sponge cake puppy with floppy cream ears and a cherry on top. Goofy, Kirby-like: chases its own tail, easily distracted, brave when it counts.
- **Princess Cudding** — a caramel pudding cat princess (custard body, caramel sauce and caramel ears, whipped cream and a cherry on top), Creampup's best friend. Mischievous, loves stealing the cherry off Creampup's head, but gets scared when she is all alone.
- **King Cheddar** — the boss. A pompous rat king living in the Cheesecake Castle who fences with a giant silver fork. Rats have been chased by cats all their lives, so he kidnaps the cat princess to serve her as the main dish at his coronation feast (the mouse wants to eat the cat).
- **Mr. Maneki** — a lucky-cat (maneki-neko) merchant who sells his wares right before the throne-room doors. The rats think he is just a lucky-cat statue decorating the castle, so he can trade with Creampup in secret.

**Plot**
1. Creampup and Princess Cudding are having a picnic. Cudding steals the cherry off Creampup's head and runs off; Creampup chases her, gets distracted chasing its own tail, and gets dizzy.
2. Suddenly King Cheddar's rat army throws a net over Cudding and carries her away. All that's left is the cherry she stole, dropped on the grass.
3. Creampup puts the cherry back on its head, sniffs the **caramel drops** Cudding left on the ground, and follows the scent to King Cheddar's **Cheesecake Castle** at the top of the hill: through the **Dessert Forest** (snails gathering treats for the feast) → through the **Town** the rats have taken over (the king's soldiers lie in wait) → the castle gate. Inside the castle Creampup climbs floor by floor; on the top floor a hired **Gummy Bear** bodyguard guards the hall before the throne room. After beating it Creampup hears Cudding's frightened meow behind the big doors.
4. A Hollow Knight-style duel with King Cheddar, who gets furious in phase 2.
5. Ending: Creampup frees Cudding. No longer alone, she isn't scared any more: Cudding stares at King Cheddar... and the final shot before the end screen is Cudding chasing the king off-screen, with Creampup running behind, tongue out. Cat chases mouse again — order restored.

---

## 2. Tech setup (Unity — required by the course)

- **Engine:** **Unity 6000.6.10f1** (Unity 6). Every teammate installs exactly this Editor version through Unity Hub (mixed versions cause reimports and broken merges). Project template: **Universal 2D (URP)**.
- **Language / IDE:** C#, edited in **VS Code** (VS Code set as Unity's External Script Editor). Namespace `CakeDog`.
- **First step for you (Claude Code):** read `ProjectSettings/ProjectVersion.txt` and `Packages/manifest.json` to learn the Unity version and installed packages before writing anything.
- **Rendering (HD art):** **no Pixel Perfect Camera** (it renders at 320×180 and would blur/pixelate the HD art). Plain orthographic camera, **size 5.625** (20 × 11.25 tiles visible; at 1280×720 one tile = 64 screen px). Game view 1280×720. Camera follow with level bounds, no pixel snapping (a small smoothing is fine). Import settings per art type are in §2a.
- **Physics:** Rigidbody2D (Dynamic, rotation frozen, interpolate) + colliders. Ground check via BoxCast. One-way platforms are thin trigger strips handled in code (standing, landing, dropping through), not `PlatformEffector2D`. Solid ground can include slopes (45° now; 22.5° tiles exist too, §2a). Physics layers: Player, Enemy, Ground, OneWay, Hazard, Climbable, PlayerAttack, EnemyAttack, Pickup (created by the setup tool, §3).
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

- **Tile size / units:** **1 world unit = 1 tile.** Gameplay numbers in this spec are in **game px = 1/16 tile** (e.g. walk 90 px/s ≈ 5.6 tiles/s); keep them that way in code and data. Art resolution is separate (below). Creampup ≈ 1 tile tall.
- **Art style: soft pastel HD low-poly, NOT pixel art** (the team switched in Dec 2026). Flat triangle facets, light from the top-left, anti-aliased edges, no outlines. The art rules, file lists, sizes, pivots, colliders and sorting live in `Docs/Art/` (copied from the team's art docs): `TILESET.md`, `BACKGROUNDS.md`, `DECO.md`, `OBJECTS.md`, `ITEMS.md`. **Read the relevant doc before building prefabs, tiles or backgrounds.** Where those docs and this spec disagree, §2a below decides.
- **UI:** TextMeshPro. **In-game text in English** (avoids Thai font asset issues). All display strings live in data files.
- **Placeholder art:** real art now exists for tiles, Meadow deco, gameplay objects, items, HUD and backgrounds (see `Docs/Art/`). Creampup (most animations) and the Soldier Snail are drawn (§2a); the other enemies, bosses, Mr. Maneki, Princess Cudding, UI panels and cutscene panels are **not drawn yet**, so the placeholder generator keeps making them. Rules:
  - Sprite sheets live in `Assets/Art/Sprites/<Character>/` and are named `<character>_<anim>.png`: a horizontal strip of square frames at **PPU 128** — **128×128 frames** for 1-tile characters (Creampup, snails, bees, beetles, rat guard), **256×256** for the Gummy Bear, King Cheddar and Mr. Maneki. Bottom-centre pivot.
  - Creampup's animations are named exactly: `idle, walk, jump, fall, dash, attack, attack_down, shoot, heal, hurt, die, climb, yay, rest`. Enemies use the subset they need.
  - Replacing a placeholder PNG with real art of the same name and frame layout must not require code changes — only re-running the setup tool. The placeholder generator never overwrites an existing file.
- **Animation:** Unity **Animator**, generated by the setup tool: one AnimationClip per sprite strip and one AnimatorController per character, **states only, no transition graph**. The player/enemy state machines in code call `animator.Play("<anim>")` directly.
- **Tunable values** (speeds, HP, damage, prices, timings, difficulty multipliers) are `[SerializeField]` fields or live in the JSON data files. All numbers in this spec are **starting values** — tune by feel.
- Code comments in English. No copyrighted assets of any kind.

### 2a. Art integration rules (decides conflicts between the art docs)
- **Import:** every sprite **PPU 128** (128 px = 1 tile), Filter **Bilinear**, Compression **None** (or High Quality), Mip Maps **off**, Wrap **Clamp**, Generate Physics Shape **off** except tiles. **Exception — backgrounds:** the generated `*_hd.png` files use **PPU 64** (BACKGROUNDS.md keeps its game-px maths); the pixel-art v1 files are obsolete. The team's hand-drawn backgrounds (`Backgrounds/DessertForest/`, `Town/`, `Castle/`, 2304×1296 layers whose left and right edges tile) use **PPU 115.2** (one image = one screen, 20 × 11.25 units) and **Max Size 4096**. They replace the generated sets zone by zone (§6); the setup tool applies these settings by folder.
- **Tiles** (`TILESET.md`): zone sheets with a **4 px extruded gutter** → slice Grid 128×128, **Offset 4×4, Padding 8×8**. Ground RuleTile = 4-neighbour mask (UP 1, RIGHT 2, DOWN 4, LEFT 8) with fill/top random variants; slope tiles, feet and hazard cells count as solid for the ground rule. Slope physics shapes are set by the setup tool from the table in `TILESET.md` (not the auto outline).
- **Slopes:** the controller already handles 45°. The tile sheets also have **22.5°** slopes (2 cells, ASCII `[[` / `]]`). Support them too (the controller's walkable limit is ~53°, so it should mostly work); test in the test room first. Feet tiles go under the low end of each slope (the baker places them).
- **One-way platforms:** the art is a 56 px wafer at the top of the cell; the code keeps its own thin trigger strip (not `PlatformEffector2D`, ignore that line in `TILESET.md`). Line the strip up with the visual top of the wafer.
- **Pickups:** use the **ITEMS.md** sprites (`item_crumb_a/b/c`, `item_golden_cherry`) and `PickupBob`; the medicine bottle is the hand-drawn **green** `medicine.png` (from `ArtSource/Items`, also the HUD flask icon). The duplicate pickup sprites in OBJECTS.md (`obj_crumb_*`, `obj_golden_cherry`, `obj_medicine`) are not used. Two different files are both called `fx_sparkle.png`: use the **white ITEMS version** (tinted particle); rename the OBJECTS strip to `fx_sparkle_strip.png` if it is kept.
- **Sorting orders** (one table for the whole game; tilemaps = 0):

| Order | What |
|---|---|
| −100 … −60 | background layers (BACKGROUNDS.md) |
| −10 | back deco |
| −8 | doors |
| −6 | campfire glow |
| −5 | campfire, sign, merchant stall, Mr. Maneki |
| 0 | tilemaps |
| +1 | shortcut gate · pickup glow |
| +2 | pickups |
| +3 | enemies, Creampup |
| +5 | foreground grass (covers Creampup's feet) |
| +8 | fx (sparkles, puffs) |
| +20 | world prompts (`E`, `!`) |

- **Readability rules** (all art follows them; keep them for new art): no outlines except hazards (a **dark outline means hazard**); **candy-cane stripes / licorice mean climbable**, nothing else uses them; **gold is reserved for the golden cherry**; art stays ≥ 40 RGB away from Creampup's colours (sponge `#EBAD5F`, shade `#E39A53`, darker shade `#CF7A45`, cream `#FEEDB6`, white `#FEFEFC`, cherry `#C24343`); "cream" elsewhere in the game is pink-lilac. Campfire flame is pink, not orange.
- **Scripts from the art work** (namespace `CakeDog`, written outside Unity and never compiled): `ParallaxLayer.cs`, `ParallaxGroup.cs` (backgrounds; zone triggers call `ParallaxGroup.ShowOnly`), `DecoSway.cs` (deco sway), `PickupBob.cs` (pickup bob + glow pulse). Review, fix and integrate them rather than writing new ones.
- **Hand-drawn art pipeline:** characters, enemies and items are drawn as 512 px frames (768 px canvases where a pose needs room) in `Assets/ArtSource/<Character>/<anim>/` and `ArtSource/Items/`; Build All's frame importer lines them up and scales them down 4× to the strips/sprites (README_SETUP.md). Nothing in `ArtSource` is used at runtime.
- **Drawn so far:** Creampup (all animations except `attack_down` and `rest`; `walk` is due for a redraw), Soldier Snail (`walk`, `attack`, `die`), the cherry bullet and the green medicine; backgrounds for the Dessert Forest, the Town and the castle floors; a ladder (128 px, tiles vertically); Town deco in `Art/Deco/Town` (lamp, banner, barrel, bench, fence, bush, gumdrops, and a crate used as a one-way platform). Princess Cudding (cutscene/Win screen) and Mr. Maneki have first drawings. Drawn Dec 17: Rat Guard (`walk`, `attack`, `skill`, `die`), Soldier Bee (used for the Mercenary Bee: `walk`, `attack`, `die`), Mr. Maneki (`idle`, `interact`), Princess Cudding (`idle`), and placeholder frames for King Cheddar (both phases). **Not drawn yet:** beetle, Gummy Bear, the Boss Room background, deco for the castle, UI panels, cutscene panels.
- **Open art issues:** recheck background vs. ground contrast once each new background is in its scene; tint the Town sky (peach/yellow, close to Creampup's cream) ~25% toward a cooler colour so Creampup reads.

### Unity workflow rules (important)
Unity scene (`.unity`) and prefab (`.prefab`) files are YAML full of internal IDs and GUIDs. **Do not hand-write or hand-edit them.** Instead:
1. **Build as much as possible from code at runtime** — managers and Creampup. **UI is the exception:** the main menu, Defeat and Win screens are real Canvas objects saved in their scenes, and the HUD, pause, rest/travel and shop menus are prefabs placed in each gameplay scene, so they can be seen and edited in the editor without pressing Play; scripts hold references to their UI objects and only fill them at runtime (game text still comes from data files). They are generated once by the setup tool and then edited by hand; Build All never overwrites them. Gameplay scenes are the other exception: each one is **baked once** from its ASCII draft into real Tilemaps and prefab instances (§3) and then edited by hand in Unity. On Play, a bootstrap object in the scene reads what is there (painted tiles, placed prefabs), builds the one-way platform and ladder zones from the painted tiles and spawns Creampup at the player start. The dev test room is baked the same way, but **re-baked from its ASCII map by Build All every time** (it is a dev scene nobody edits by hand, so overwriting it is fine); on Play it is read like the other scenes. Build All never overwrites Outdoor, Castle or BossRoom.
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
  Scenes/     MainMenu, Outdoor, Castle, BossRoom, Cutscene, DefeatScreen, WinScreen   (generated; gameplay scenes are edited by hand after baking, §3)
  Prefabs/    generated by setup tools
  Art/        Sprites/<Character>/, Tiles/, Backgrounds/, Deco/, Objects/, Items/, UI/Icons/, UI/HUD/
  Audio/      Ambient/, Music/, SFX/
  Resources/
    Data/     levels/outdoor.txt, levels/castle.txt, levels/boss_room.txt (first drafts), cutscenes/*.json, shop.json, signs.json, campfires.json, difficulty.json, credits.json
```

---

## 3. Architecture

- **`GameState`** (singleton): current/max hearts, sugar, medicine (current + capacity), crumbs (currency), golden cherries, owned upgrades, collected-pickup IDs, defeated elite/boss flags, **campfire snapshot** (scene, campfire ID, and a copy of the above except sugar, which is never kept: rest and retry reset it to 0). Kept **outside** the snapshot so they survive retries: `bossDeaths`, unlocked pity tiers, purchased pity items
- **`SceneFlow`** (singleton): all scene changes go through it with a transition (fade to black on a persistent overlay canvas; optional circular iris-wipe centered on Creampup). Also tells the single `Cutscene` scene which cutscene JSON to play next.
- **`AudioManager`** (singleton): separate AudioSources for ambient, two music sources (for crossfades) and a small SFX pool; volumes controlled in code (no AudioMixer required). API: `PlaySfx(name)`, `SetAmbient(name)`, `PlayMusic(name)`, `SetFightMode(bool)` (crossfade to fight layer), boss-music switch. Clips loaded by name; missing clips fail silently.
- **`GameTimer`** (singleton): gameplay timer that counts only while the player has control (paused during cutscenes, menus, pause, transitions, defeat/win screens). **F3** toggles a debug overlay (timer + FPS). The Win screen shows total play time — proof of the >15 min requirement.
- **Player:** explicit state machine in C# (Idle, Walk, Jump, Fall, Dash, Attack, AttackDown, Shoot, Heal, Climb, Hurt, Dead, Yay)
- **Enemy base class:** HP, contact damage, knockback (from punches, normal enemies only), white hit-flash, death effect, drop table, reads difficulty multipliers

### Level authoring
**Final workflow: scenes are edited visually in Unity.** The ASCII maps below are only the first draft. `Tools > Cake Dog > Bake ASCII Level to Scene` converts a draft once into its scene (Tilemaps painted with a generated **Tile Palette** + **prefab instances** for every entity). After baking, **the scene is the source of truth**: the team paints tiles with the Tile Palette and drags prefabs from `Assets/Prefabs/` into the scene. `Build All` must never overwrite a gameplay scene that already exists. Per-instance data (campfire name, sign text, zone name, etc.) is set in the Inspector. Only one person edits a given scene at a time (Git can't merge scene files well). The Outdoor scene also needs **zone trigger areas** (name, ambient, difficulty) placed as prefabs. **A zone can also be built entirely by hand** (the Town): its `@zone` line ends in `hand`, the bake tool never bakes it and only sets up its zone trigger, background and camera area, and the team paints and places everything else. Its trigger and the camera area can be resized with handles; the background, title card and enemy difficulty follow the trigger.

Draft format (ASCII):
Drafts are **ASCII text maps** in `Assets/Resources/Data/levels/*.txt` (1 char = 1 tile). The bake tool turns them into Unity **Tilemaps** (solid and slopes: `TilemapCollider2D` + `CompositeCollider2D`; one-way platforms, ladders and hazards: their own tilemaps, whose trigger zones are built from the painted tiles on Play) plus entity prefab instances. A header line per zone declares its rectangle and settings (`@zone <id> <x> <y> <width> <height> "<TITLE>" <ambient> <difficulty>`), and the bake tool bakes **one zone at a time**, touching only that zone's rectangle, so a zone can be added later without wiping hand edits in the others. Each pickup gets a stable ID (scene + tile position) for collected-pickup tracking, including pickups placed by hand.

```
#  solid ground (tile style per level theme)
/  45° slope rising to the right     \  45° slope rising to the left
[[ 22.5° slope rising to the right (low cell, high cell)   ]] 22.5° slope rising to the left (high cell, low cell)
=  one-way platform
H  climbable (licorice rope / candy-cane ladder)
^  rock-candy spikes (1 damage + respawn at last safe ground)
~  river (chocolate / mint; same as spikes)
J  jelly bounce pad
I  melting ice-cream platform
P  player start
C  campfire (checkpoint; name from campfires.json, in order of appearance)
a  soldier snail  b  mercenary bee    t  bitter beetle    r  rat guard
$  crumb pickup   *  golden cherry    m  medicine pickup
S  tutorial sign (text from signs.json, in order of appearance)
L  locked gate / one-way shortcut (opens from the upper side, or when the elite is defeated)
G  gummy bear arena
M  merchant       K  King Cheddar arena
D  door to the next scene (castle gate, throne-room doors)
F  floor door (Castle only: links to a door on another floor, set per instance)
Z  zone trigger (name, ambient, difficulty; set per instance)
```

---

## 4. Anti-spam rule — no single-button win

This is a graded requirement. Enforce it through design:

- **Punch** has a 2-hit combo followed by a 0.3 s recovery; mashing does not speed it up.
- **Punch recoil:** every punch that connects pushes Creampup back a little (~3 px), so you can't stand inside an enemy and mash.
- **Shoot costs sugar**, and sugar is only earned by landing punches → shots can't be spammed.
- **Every enemy attack must be avoided with jump or dash** — contact damage plus telegraphed attacks mean standing still and punching gets you hurt.
- **Rat Guard** (Town and Castle) blocks frontal punches and shots with a cracker shield → you must jump over it or dash behind it.
- **Elite and boss** use attacks that each have one correct answer (dash through, jump over, back off) and only open up during short punish windows (§7).
- **Healing** (Medicine 0.8 s, limited flasks) slows Creampup down (~50% walk speed; a low jump is allowed, no double jump, attacks or dash) and is cancelled by any hit → it must be timed into safe windows.

**Acceptance test:** a playtest where the player uses left/right movement plus exactly one other key (jump and dash count as that key) must fail to get past the Gummy Bear elite. In particular, mashing punch with only left/right movement must fail.

---

## 5. Player — Creampup

Animations rely on **squash & stretch** (3–4 frames per animation is enough).

| Action | Behavior (starting values) |
|---|---|
| Walk | 90 px/s, bouncy squash |
| Jump | Fixed height (~3.25 tiles) plus one **double jump**: press Space again in the air (~2.6 tiles, 80% of a jump). Landing or grabbing a ladder gives the double jump back. Coyote time 0.1 s, jump buffer 0.1 s |
| Dash | Roll forward, 0.15 s at ~3× walk speed, 0.6 s cooldown, **invincible during dash**, 1 air dash per airtime |
| Climb | Press Up/Down while overlapping `H` to grab. 60 px/s. Jump to let go. No attacks while climbing; taking damage knocks Creampup off |
| Drop down | Press Down (S) while standing on a one-way platform: Creampup falls straight through it (no hop). Does nothing on solid ground. At the top of a ladder, Down climbs the ladder instead |
| Slopes (45° and 22.5°) | Standing still on a slope: no sliding. Walks at the same speed up and down. Running down stays glued to the slope (no bouncing off). Counts as ground for jumping and coyote time. Dash follows the slope. Enemies that walk (snails) walk over slopes and only turn at real ledges and walls |
| Punch (Attack) | Paw punch, hitbox ~20 px ahead, 1 dmg, 2-hit combo + 0.3 s recovery. Each swing is the drawn 6-frame attack (0.2 s at 30 fps): frames 1–3 wind up, the hit lands on frame 4, frames 5–6 follow through. On hit: Creampup recoils back slightly (~3 px). **Each hit on an enemy or boss gives +1 sugar** (max 9) |
| Pogo punch | In the air, press Punch with an enemy close below Creampup (within ~2 tiles) → he punches downward instead of forward (holding Down forces it). Mash Punch while bouncing to chain pogos. On hitting an enemy or boss, Creampup bounces up (≈80% of jump height) and both the double jump and the air dash come back (the 0.6 s dash cooldown still applies). Lets the player answer "jump over the attack" with "hit on the way down" |
| Shoot | **Bark wave** projectile (drawn as a cherry bullet, `Art/Items/bullet.png`), costs 3 sugar, 2 dmg, travels straight |
| Medicine | Press R on the ground: 0.8 s drink → +1 heart. Works like Estus flasks: capacity **2** (3 with the Bigger Pouch), **refilled at campfires**. Medicine pickups in levels refill 1 flask. The only way to heal outside campfires; Creampup can walk at ~50% speed and do a low jump (~55% of a normal jump) while drinking, but can't double jump (that airtime's double jump is used up), attack or dash, and a hit cancels it (the flask is lost) |
| Hurt | −1 heart, knockback, 1.0 s invincibility with flicker |
| Die | Cream slides off, cake collapses → Defeat Screen |
| Rest | Sits by the campfire, eyes closed, little "z" floating up (loop) |
| Yay | Happy jump with sparkles. Plays when lighting a campfire, buying an item, picking up a golden cherry, clearing a level, and on the Win screen |

Start with **3 hearts** (max can be raised to 5). Add hit-stop (~0.05 s) and small screen shake on hits.

### Death & retry
Hearts reach 0 → Die animation → transition → **Defeat Screen**: "Creampup got squished!" with **Retry** (from the last campfire) and **Main Menu**.
On retry, Creampup wakes up at the last campfire he rested at: hearts full, medicine refilled, **sugar 0**, crumbs/cherries/upgrades as they were at that rest. Only crumbs and golden cherries (and bought upgrades) carry over; sugar never does. Pickups collected before that rest stay collected; everything after resets.

### Campfires (checkpoints) — Dark Souls bonfire feel
A campfire is a giant birthday candle stuck in a cupcake.
- **Lighting:** the first time Creampup touches an unlit campfire it lights up with a big **"CANDLE LIT"** banner and the `yay` animation. Lighting makes it the respawn point (Retry comes back here, with crumbs and collected pickups as they are now) but is **not** a rest: no heal, no refill, sugar is kept and enemies stay as they are. Press E to rest.
- **Resting:** press **E** at a lit campfire. Creampup plays `rest`, the screen dims briefly (~0.5 s), and:
  - hearts are fully restored
  - medicine flasks are refilled to capacity
  - progress is saved (crumbs, cherries, upgrades, collected pickups, defeated elite/boss, this campfire as the respawn point)
  - **regular enemies respawn** (elite, boss, opened gates and collected pickups stay as they are)
  - **sugar is reset to 0** (only crumbs and golden cherries carry over)
- While resting, a small menu opens: **Travel** / **Stand up** (any movement input also stands up).
- **Can't rest while enemies are close** (any enemy within ~8 tiles or aggroed): show "You can't rest with enemies nearby".
- **No leveling** — a campfire heals, refills, saves and lets you travel.
- **Fast travel:** choosing **Travel** lists every campfire lit so far, grouped by level, with its name. Picking one fades out, loads that level if needed and places Creampup resting at that campfire — **arriving counts as a rest** (heal, refill, save, enemies respawn, new respawn point). Only lit campfires appear, so a castle campfire can only be reached by travel after walking there once. Useful for going back for missed golden cherries.
- Campfires (names set on each campfire in the scene, defaults in `Resources/Data/campfires.json`): Outdoor — *Picnic Blanket* (start), *Lollipop Grove* (Dessert Forest), *Bakery Corner* (Town entrance), *Fountain Square*, *Clock Tower* (Town, the last one before the castle gate); Castle — *Castle Gate* (floor 1), *Royal Pantry* (floor 2), *Throne Stairs* (floor 3, beside Mr. Maneki and the throne-room doors). The Boss Room has none; dying there sends Creampup to *Throne Stairs*.
- Dying always sends Creampup back to the last campfire he rested at.

---

## 6. World layout & difficulty by scene

The game is **one connected world in three gameplay scenes** (each its own Unity scene, loaded through `SceneFlow` with a transition), Castlevania / Hollow Knight style but small: an outdoor map that leads right, through the forest and the town, to King Cheddar's castle, the castle itself (several floors in one scene, linked by floor doors), then the throne room.

```
  Scene 1: Outdoor (one big scene, the path leads right)
  +------------------------------+------------------------------+
  | Dessert Forest (start)  -->  | Town (built by hand)  -->  D |--gate--+
  +------------------------------+------------------------------+        |
                                                                         v
  +------------------------ Scene 2: Castle -------------------------------------+
  | Floor 1 Entrance Hall --F--> Floor 2 Royal Kitchen --F--> Floor 3 Throne     |
  | Antechamber (Gummy Bear, Mr. Maneki, Throne Stairs) --doors--+               |
  +--------------------------------------------------------------|---------------+
                                             Scene 3: Boss Room <--+
```

This maps the graded requirement "1st scene Easy → 2nd scene Normal → 3rd/final scene Hard" directly: **Outdoor = Easy, Castle = Normal, Boss Room = Hard**.

| | Scene 1 — Outdoor | Scene 2 — Castle | Scene 3 — Boss Room |
|---|---|---|---|
| Difficulty | **Easy** (ramps gently by zone) | **Normal** | **Hard** (Hollow Knight, §7) |
| Layout | One map, **400 × 34**: the **Dessert Forest** zone on the left (x 0–200, built as "Cookie Meadow"), the **Town** zone to its right (x 200–400, the same height band, **built by hand** in the scene, §3), ending at the castle gate on the far right (x ≈ 392). The Forest's right end steps down into the Town's street at ground level | **Three floors in one scene**, each its own room with its own camera bounds, linked by **floor doors** (§6 Castle floors). Floor 1 about 60 × 12, floor 2 about 50 × 24 (a vertical kitchen climb), floor 3 about 40 × 14 | One room about **48 × 18 tiles** (≈2.4 × 1.6 screens); camera follows inside the room bounds |
| Route | Dessert Forest (left, start) → Town (streets, a tower and raised walkways, heading right) → castle gate at the right end | Gate → Entrance Hall → Royal Kitchen → Throne Antechamber: Gummy Bear arena → Mr. Maneki + *Throne Stairs* → throne-room doors | King Cheddar |
| Enemies | Forest: snails, bees. Town: rat guards (5, on the streets) and bees (4). Bitter beetles first appear in the Castle | Rat guards, beetles, bees, snails mixed; **Gummy Bear** (elite) on floor 3 | King Cheddar |
| Enemy speed / attack rate | Forest ×0.8, Town ×0.9 | ×1.0 | §7 |
| Attack telegraph | Forest 0.5 s, Town 0.45 s | 0.4 s | ≥ 0.3 s |
| Hazards | Forest: pits only. Town: 3 chocolate pools in the street (5, 5 and 8 tiles wide; falling in costs 1 heart) and 2 jelly bounce pads. Ropes over a river, melting platforms and rock-candy spikes are not used outdoors | Floor 2 (kitchen): spikes and melting platforms; floors 1 and 3: none | none |
| Climbing | Forest: short tutorial ladders. Town: a tall tower ladder (with a rope back down from the top) and one more ladder before the gate | Floor 2: ladders/ropes up the kitchen shelves | — |
| Campfires | *Picnic Blanket* (start), *Lollipop Grove* (forest), *Bakery Corner* (town entrance, x 210), *Fountain Square* (town, halfway, x 300), *Clock Tower* (town, by the castle gate, x 388) | *Castle Gate* (floor 1, just inside), *Royal Pantry* (floor 2), *Throne Stairs* (floor 3, after the Gummy Bear, beside Mr. Maneki) | none — dying here sends Creampup to *Throne Stairs* |
| Medicine pickups (refill 1 flask) | 3 | 1 (floor 2) | 0 |
| Golden cherries | 4, in side branches (2 forest; 2 town: high above the first jelly pad by the tower, and high above the second jelly pad) | 1, hidden | 0 |
| Shortcuts | Town: none (the Town has no one-way shortcut) | 1 floor door from floor 2 back to floor 1 that unlocks from the upper side | — |
| Target first-time playtime | **~10 min** (forest ~5, town ~5). Developer run Dec 16: 4:08 for the whole Outdoor, 0 deaths, 205 crumbs, 4/4 golden cherries | **~6–7 min** (floor 1 ~1.5, floor 2 ~3, floor 3 ~2 incl. the Gummy Bear) | ~3–4 min |

The targets add up to about 20 minutes. Aim for **18–20 minutes for a first-time player before retries**, so the >15 minute requirement still holds for a player who never dies.

### Castle floors (one scene, floor doors)
- Each floor is a **room**: a rectangle with its own camera bounds, title, ambient and difficulty. The rooms sit apart in the scene (not visible from each other); the camera is always clamped to the current room.
- A **floor door** (`F`, prefab) is linked to one door on another floor (set per instance). Press **E** at it: fade out, Creampup is moved to the linked door, the camera snaps to the new room's bounds, fade in. No scene load, so it is quick and keeps everything in memory.
- Floor doors can be locked until a condition (the one-way shortcut opens from floor 2; the door to floor 3's throne area stays shut while the Gummy Bear arena is locked).
- Entering a floor for the first time shows its title card.
- Campfires, respawn, enemy respawn on rest and fast travel work per campfire as usual (a campfire on floor 2 respawns Creampup on floor 2, in that room's camera bounds).

### Backgrounds per area
| Area | Background |
|---|---|
| Dessert Forest | `Backgrounds/DessertForest/` bg01 sky (opaque, locked to the camera), bg02 clouds, bg03 caramel cliffs, bg04 trees + waterfall and bg05 trees without waterfall (alternate them), bg06 pink cream (nearest) |
| Town | `Backgrounds/Town/` town01 sky (tint ~25%), town02 clouds, town03 castle wall, town04 buildings with the fountain and town05 without (alternate) |
| Castle floors | `Backgrounds/Castle/` castle01 wooden wall (back) + castle02 curtains/pillars/fork statues (front); the kitchen floor may get its own set later |
| Boss Room | to be drawn (until then reuse the castle set) |

Tiles: the Dessert Forest keeps `tiles_hd_meadow`; the Town uses the team's drawn Town tiles (`ArtSource/Tiles/Town`: `town_tile*`, `town_slope*`; Build All sets their colliders by name) with the `cave` one-way wafers; the Castle floors and the Boss Room use `tiles_hd_castle`; of `tiles_hd_cave` only the one-way wafer is used. Ladders use the drawn `ladder.png` (128 px, tiles vertically).

Generated `_hd` sets that are no longer used once these are in: `bg_meadow_*`, `bg_cave_*`, `bg_approach_*`, `bg_hall_*` (keep the files until the new ones are hooked up). Hand-drawn layers: horizontal parallax, far layers slower, follow the camera vertically (§2a, existing parallax rules), tiled horizontally.

- **Zone title cards:** entering a zone or castle floor for the first time shows its name ("DESSERT FOREST", "TOWN", "ENTRANCE HALL", "ROYAL KITCHEN", "THRONE ANTECHAMBER") for ~2 s, Hollow Knight style. Outdoor zones are trigger areas; they also switch the ambient loop and the difficulty values.
- **Internal ids may stay as they are** (`meadow` zone id, `Zone_meadow`, `tiles_hd_meadow`, `ambient_meadow`): only the displayed names change, so nothing already baked has to be re-baked.
- **No in-game map** (scope). The world must read by sight instead: the castle is visible from the start, and the main path always leads right, toward the castle.
- **The boss and the Castle are tuned to Hollow Knight difficulty** (see §7). The Outdoor scene stays Easy — the difficulty ramp is a graded requirement.
- **Tutorial:** the Dessert Forest zone has **tutorial signs**: move, jump and double jump, punch, pogo punch, shoot, dash, climb, medicine, campfire (rest). Place a few enemies where pogo and shooting are worth practicing.
- **Adjust sizes after measuring with the gameplay timer** — a developer plays much faster than a first-time player.

---

## 7. Enemies

Every enemy attack has a **visible telegraph** (wind-up animation or flash). All enemies drop crumbs. A defeated enemy stops at once (no more attacks or touch damage, nothing can hit it), plays its die animation if it has one, then puffs and drops its crumbs.

**Normal**
- **Soldier Snail** — HP 3. Patrols, turns at walls/edges, contact damage. Never attacks first: when a punch, pogo or bark hits it and it survives, it turns to face Creampup, winds up (attack frames 1–2 for the zone telegraph, 0.5 s in the Meadow), headbutts ~1.5 tiles forward (frames 3–4) and recovers for ~0.5 s. Hits during the wind-up still damage it (it can die there) but don't interrupt it, so mashing punch gets you headbutted; a ~1.5 s cooldown after each counter stops repeated hits from chaining counters. The headbutt only goes forward, so shooting from range or pogoing from above is safe. No hurt animation (white hit-flash). Teaches punching, and not mashing.
- **Mercenary Bee** — HP 2. Hovers in a sine wave, swoops at the player every few seconds. Teaches shooting.
- **Bitter Beetle** — HP 5. Stationary turret, fires a slow coffee bean about every 2.6 s when the player is in range. Teaches dashing through bullets.
- **Rat Guard — the ELITE enemy** (Town and Castle) — HP **6 in the Town, 10 in the Castle**, drawn **1.3x bigger in the Castle** (`difficulty.json` `eliteHealth` / `eliteScale` per zone), 400 points. Walks toward the player holding a cracker shield that blocks frontal punches and shots. Lunges with a spear (telegraphed). Must be hit from behind or above → jump over / dash behind.

**Giant Gummy Bear** (dropped for the Dec 17 submission; was the elite on Castle floor 3, the Throne Antechamber; King Cheddar's hired bodyguard)
- HP 20. Arena locks on entry; fight music starts; unlocks on defeat.
- **Jump Slam:** shockwaves travel along the floor both ways → jump
- **Bounce Charge:** bounces across the arena → dash through or over
- At 50% HP: **splits into 2 small bears** (HP 6 each, same sprite at half scale, faster)
- On defeat: the arena unlocks, the way to Mr. Maneki, the *Throne Stairs* campfire and the throne-room doors opens, and a short frightened "meow" plays behind the doors

**Boss — King Cheddar** (Boss Room, behind the throne-room doors on Castle floor 3) — a **Hollow Knight-style duel**

The fight is a rhythm: **read → dodge → punish → (heal) → repeat**.
```
Boss telegraphs an attack
  → Creampup dodges (dash through / jump over / back off)
  → punish window: 2–3 punches or a pogo (+sugar)
  → safe gap? drink medicine, or spend 3 sugar to bark for damage
  → next attack
```

**Design rules**
- **Arena:** the Boss Room — flat floor, walls on both sides, about 48 × 18 tiles; the camera follows Creampup inside the room bounds. No ladders, no platforms — pure footwork. The doors lock behind Creampup when the fight starts.
- **One attack = one correct answer.** Each attack is built to be avoided by a specific move (tables below), and its telegraph pose must make that answer readable.
- **Every attack ends in a recovery the player can punish** (lengths listed per attack).
- **Heal windows are deliberate:** at least one attack per phase leaves a gap of ≥ 1.3 s for a player who dodged well — room for the 0.8 s medicine drink with margin. Drinking during a short recovery should be a gamble.
- Contact damage and most attacks deal 1 heart. In phase 2, **Double Lunge** and **Lunge → Slam** deal **2 hearts**.
- **Attack selection:** weighted random by distance to Creampup (near/far), never the same attack twice in a row. Idle gap between attacks: 0.4–0.7 s in phase 1, 0.2–0.4 s in phase 2.
- **No minions** — it's a duel.
- **Hitboxes:** the boss's damage box may be narrower than its sprite so a dash can pass through it (a dash covers ~40 px). If the damage box looks much smaller than the sprite in playtests, increase the dash distance instead of shrinking hitboxes further.
- **HP 70.** Punch 1 dmg, bark 2 dmg, peppermint bark 4 dmg. Target 3–4 minutes for a player who doesn't die.
- Boss HP bar at the bottom of the screen. Boss music on fight start.

**Phase 1 (100–50% HP) — the fencer**

| Attack | Telegraph | Correct answer | Punish window |
|---|---|---|---|
| Fork Lunge | Crouches, fork glints (0.4 s) | **Dash through** him (i-frames) or jump over | Fork stuck in the floor: 1.0 s |
| Fork Flurry (when near) | Rears back (0.35 s) | Back off, or dash behind him | 0.6 s after the 3rd jab |
| Leap Slam | Jumps high; a shadow tracks Creampup | Dash away from the shadow, then **jump** the small shockwaves | Lands dizzy: 1.2 s |
| Cheese Wheel | Throw wind-up (0.4 s) | **Jump** the wheel, and again when it rebounds off the wall | Throw recovery: 0.6 s |
| Retreat & Toss | Hops back to the wall, tosses 3 arcing cheese chunks (landing spots marked) | Stay out of the marked spots | **Heal window ≈ 1.5 s** |

**Stagger:** every 8 damage, King Cheddar trips and lies dizzy for 2.0 s → free hits or a safe heal.

**Phase transition (at 50%):** he snaps his fork back and roars (1.5 s, invulnerable, pushes Creampup back). This is the intended breather — the "heal now" moment.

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

## 8. Merchant — Mr. Maneki (lucky cat)

**Submission build (Dec 17):** Mr. Maneki stands in the one Castle room, a few steps before the door to the Boss Room (placed there automatically unless the team drags his prefab in). He idles; E plays his interact animation and shows his greeting. No shop yet.

Planned: on **Castle floor 3, right beside the throne-room doors** (in front of the boss room). The rats think he is a lucky-cat statue; he sits on a pedestal and only waves his paw at Creampup. He is behind the Gummy Bear arena, so he's reachable once the bear is beaten. The *Throne Stairs* campfire is next to him, so dying to the boss is a few steps from his shop. Press E to open the shop (item list, price, owned/count state, buy). Prices live in `Resources/Data/shop.json`. Until his stall is drawn, reuse `obj_merchant_cart` or a plain pedestal.

**Currencies**
- **Crumbs** — dropped by enemies, found as pickups
- **Golden Cherries** — 5 hidden off the main path (4 in the Outdoor side branches, 1 in the Castle)

| Item | Effect | Price |
|---|---|---|
| Bigger Pouch | +1 medicine capacity, 2 → 3 (once) | 120 crumbs |
| Heart Macaron | +1 max heart (once) | 150 crumbs |
| Sugar Jar | +3 max sugar — stores one extra bark (once) | 100 crumbs |
| Peppermint Candy | Shots deal ×2 to King Cheddar (once) | 3 golden cherries |

Balance so a typical run earns enough crumbs for ~2 items. Balance anchor: one full Dessert Forest run (~5 min, fighting most enemies) should earn ~150 crumbs; the whole Outdoor map ~350, the Castle ~100 more, so farming at old campfires is slow but worth it.
Greeting: *"Psst! The rats think I'm a statue. Buy something lucky before the feast?"*

### Mr. Maneki's pity stock (unlocks when the player keeps losing to the boss)
`GameState` counts **deaths in the King Cheddar arena** (`bossDeaths`). As it grows, Mr. Maneki starts talking to the player and adds stronger items to his shop.

- **Unlocks are permanent.** `bossDeaths`, unlocked tiers and bought items are **not** part of the campfire snapshot, so retrying never resets them.
- **Bought items are never lost.** Permanent items stay forever; consumables are only used up when used (Jelly Bombs thrown in a failed attempt stay used).
- **Closing the shop saves**, so crumbs spent stay spent and a retry can't refund them.
- Crumbs can be farmed by fast-traveling to old campfires (enemies respawn on rest).
- **Still no one-button win:** every pity item is limited (per carried count or once per fight), and the boss still has to be dodged. A player who never dies never sees this stock, so the fight stays Hollow Knight-hard for skilled players.

| Boss deaths | Mr. Maneki says | New items |
|---|---|---|
| 0 | *"Psst! The rats think I'm a statue. Buy something lucky before the feast?"* | Normal stock |
| 3 | *"Back again? Your luck looks a bit... squished. I found something under my pedestal."* | **Candy Cane Glove** — permanent: punches deal 2 damage to King Cheddar (instead of 1) — 150 crumbs<br>**Jelly Bomb** — consumable, carry max 3: press **F** to throw in an arc, 4 damage on hit — 25 crumbs each |
| 6 | *"Okay, okay. Between you and me, this one's my lucky secret."* | **Whipped Cream Shield** — permanent: blocks the first hit Creampup takes in each boss attempt (recharges on retry) — 200 crumbs |
| 9 | *"Kid, I'm calling in the big one. Literally. Look up."* | **Meteor Sprinkle** — permanent, **once per boss attempt**: hold **G** for 1.2 s (Creampup can't move and can be interrupted), then a giant candy meteor crashes onto King Cheddar for 14 damage (20% of his HP) and staggers him — 300 crumbs |
| 12+ | *"Lucky cat discount! Half price, just for you. I believe in you."* | **Everything in the shop costs 50% less** |

When a new tier unlocks, show a small "!" over Mr. Maneki the next time the player reaches Castle floor 3.

---

## 9. Scenes & flow

```
Main Menu ──New Game──> Cutscene: Intro ──> Outdoor (Easy) ──castle gate──> Castle (Normal, floors 1-3)
    │                                                                                │
   Quit                                    Floor 3: Gummy Bear + Mr. Maneki ──doors──> Cutscene: Boss Intro ──> Boss Room (Hard)
                                                                                                      │
              Any scene: hearts = 0 ──> Defeat Screen (Retry from campfire / Main Menu)                │
                                                                                                      ▼
                                                                          Cutscene: Ending ──> Win / End Screen
```

| Scene | Content |
|---|---|
| **Main Menu** | Title "MhaCake The Adventure", Creampup idling on a dessert plate. **New Game** (asks to confirm before overwriting a save), **Continue** (greyed when there is no save), **Options**, **Quit Game** |
| **Options** (shared by the main menu and the pause menu) | Tabs **Control** (read-only, scrollable list of every action and its keys, read from the input bindings; this is the How to Play; no rebinding), **Audio** (Master, Music, SFX, Background = ambient, as sliders), **Video** (Display Mode: Full Screen (borderless) / Windowed; Resolution), and **Back**. Settings are saved in `settings.json` (separate from the game save) and applied on start; first launch is full screen at the monitor's native resolution. Keyboard and mouse both work: W/S move, A/D change a value, Esc steps back |
| **Defeat Screen** | Squished Creampup, "Creampup got squished!", the **score** so far, **Retry** (from the last campfire), **Main Menu**, short defeat jingle |
| **Win / End Screen** | Creampup (`yay`) and Princess Cudding (`idle`) side by side, "Thanks for playing!", **final score**, **total play time**, scrolling credits (team + asset credits from `credits.json`), **Main Menu** |
| Outdoor, Castle, Boss Room | See §6 |
| Pause menu | Esc in a level: **Resume / Options / Quit To Menu** (asks first: progress since the last rest is lost). Not during fades, after death, or while resting |

Menu colours come from Creampup: background `#FFF6DC`, panels `#EBAD5F`, tab column `#E39A53`, text `#611616`, selected item `#C24343` with white text, slider track `#CF7A45` and knob `#C24343`; rounded corners.

**Continue** (main menu) loads the autosave (§15) and places Creampup resting at the last campfire.

Every scene change uses `SceneManager` transitions.

---

## 10. Cutscenes

Data-driven: still image panels (placeholders) + typewriter dialog box. E/Space advances, Esc skips. Content in `Resources/Data/cutscenes/*.json`, played in the single `Cutscene` scene.

**Intro**
1. *[Picnic on a checkered blanket]* — Cudding: "Your cherry looks tastier on MY head!" *(she grabs it and runs)*
2. *[Creampup chasing Cudding, then spinning after its own tail]* — Creampup: "Come back! ...ooh, a tail!"
3. *[Rats throw a net over Cudding; the cherry drops on the grass; King Cheddar on a cheese throne]* — King Cheddar: "At last! The cat princess will be the main dish of my coronation feast!" — Cudding: "Creampup! Heeelp!"
4. *[Creampup alone and dizzy, puts the cherry back on its head; a trail of caramel drops leads away toward the castle on the hill]* — Creampup: "Cudding?! ...*sniff sniff*... caramel! I've got your scent. Hang on!"

**Boss Intro**
1. *[Feast hall. Cudding tied up in a giant serving dish, teary-eyed]* — Cudding: "Creampup! It was so scary being all alone..."
2. *[King Cheddar draws a giant silver fork]* — King Cheddar: "A cake dog? Ha! You'll make a fine dessert after the main course!"
3. Creampup: "Nobody eats my best friend!"

**Ending**
1. *[King Cheddar dizzy on the floor, his fork bent. Creampup unties Cudding]* — Cudding: "...Thanks, Creampup. I won't steal your cherry again. Probably."
2. *[Cudding slowly turns to look at King Cheddar, not scared any more]* — King Cheddar: "N-now now, let's talk about this..."
3. *[Cudding chases the king off-screen; Creampup runs behind, tongue out]* — Creampup: "Wait for meee!"
4. → Win / End Screen

---

## 11. Audio

**Ambient (required)** — one loop per area via `AudioManager.SetAmbient()`:
- Main Menu: soft kitchen ambience
- Outdoor, switched by zone triggers: Dessert Forest — birds, breeze through cotton-candy trees, the waterfall and river; Town — empty streets, the clock tower ticking, the bubbling chocolate fountain, distant rat squeaks
- Castle, switched per floor: Entrance Hall — castle echo, crackling campfire; Royal Kitchen — bubbling pots, clattering pans; Throne Antechamber — faint feast drums behind the doors, a lucky-cat bell jingle near Mr. Maneki
- Boss Room: castle echo + feast drums

**SFX hooks:** footstep, jump, land, punch, punch hit, pogo bounce, bark shot, dash, climb, heal complete, hurt, die, crumb pickup, cherry pickup, medicine drink, campfire light, campfire rest, shop buy, yay, enemy hit, enemy die, shield block, boss telegraph glint, boss attacks, boss stagger, boss roar, jelly bomb throw/burst, shield block (cream), meteor whistle + impact, UI click/confirm.

**Music (optional, system must support it):** menu theme, level theme, **fight layer** (crossfade in when an arena locks or ≥2 enemies are aggroed, out when clear), **boss theme**, win jingle, defeat jingle.

**Sources:** placeholder silence is fine for now. Real audio comes from CC0 libraries (e.g., Kenney, OpenGameArt filtered by CC0, Freesound filtered by CC0) or is made by the team. Every third-party asset gets an entry in `Resources/Data/credits.json` (shown on the Win screen).

---

## 12. HUD

- Top-left: hearts, sugar meter (split into 3-sugar segments so the player sees when a bark is ready), medicine flasks (current/capacity)
- Top-right: "SCORE 000000" (six digits), with crumbs and golden cherries below it
- Bottom: boss/elite HP bar during those fights
- During the boss fight, if owned: Jelly Bomb count, Meteor Sprinkle ready/used icon, Whipped Cream Shield icon
- "+N crumbs" popups; "CANDLE LIT" banner with Creampup's `yay`

---

## 12a. Score (course requirement)

Points for items **and** for defeating enemies. Values live in `Resources/Data/score.json`:

| Item | Points | Enemy | Points |
|---|---|---|---|
| Crumb pickup | 10 | Soldier Snail | 100 |
| Medicine pickup | 50 | Mercenary Bee | 100 |
| Golden cherry | 500 | Bitter Beetle | 150 |
| | | Rat Guard (elite) | 400 |
| | | Gummy Bear | 1000 (each small bear 200) |
| | | King Cheddar | 3000 |

- **Only goes up.** The score is kept in `GameState` for the run, outside the campfire snapshot, so a retry never takes points away. Enemies that respawn after a rest give their points again, and pickups that come back after a retry can be scored again. New Game starts at 0. The save file (§15) stores it.
- Crumbs **dropped by defeated enemies** give no extra points (the kill already did); crumb pickups lying in the level do. A medicine bottle left lying because the flasks are full gives nothing until it is picked up.
- Each award shows a small "+N" popup where it happened. Capped at 999 999.
- Shown on the HUD (§12), the Defeat screen and the Win screen (§9).

## 13. Milestones (work in this order)

After each milestone: make sure the code compiles with no Console errors, update `Assets/README_SETUP.md`, then give a short summary of what was added, **which menu items I must run**, and **how to test it** in Play mode.

1. **Setup & movement**, in two parts. **Stop after 1a** so I can test; continue with 1b when I say so.
   - **1a — Tooling:** read the project's Unity version/packages, add missing packages, `Tools > Cake Dog > Build All` (layers, placeholder art generator, sprite import, animator generator, test scene), singleton managers, input actions
   - **1b — Movement:** Creampup movement incl. **climb**, all animation states with placeholders, camera follow with level bounds, ASCII test room (built with the Pixel Perfect Camera; replaced by the HD camera in 3b, §2)
2. **Combat core** — punch (light recoil + pogo), shoot, sugar, medicine flasks, hurt/die, **campfires** (light, rest, refill, save, enemy respawn), **Defeat Screen + retry**, HUD
3. **Enemies + Outdoor part 1** *(done; the zone was built as Cookie Meadow and becomes the Dessert Forest in 4b)* — snail, bee, beetle; **switch to the HD art pipeline (§2, §2a): camera, import settings, real tiles/objects/items/HUD/Meadow deco/backgrounds, 22.5° slopes**; Tile Palette, prefabs and **Bake ASCII Level to Scene**; zone triggers (name card, ambient, difficulty); the **Outdoor** scene with the first zone playable, tutorial signs included
4. **Outdoor part 2 + Castle** — 4a (done): hazards, bounce pads, melting platforms, ropes, rat guard in the test room. Then: the Cookie Meadow zone renamed and re-dressed as the **Dessert Forest** (its backgrounds); the **Town** zone above it with its backgrounds, the Town shortcut and the castle gate; the **Castle** scene with three floors, floor doors and per-room camera bounds, and the Gummy Bear on floor 3
5. **Merchant + Boss Room** — Mr. Maneki and the shop UI on Castle floor 3, the **Boss Room** scene, King Cheddar duel (two phases, punish windows, stagger, heal windows); then, once the fight works, **Mr. Maneki's pity stock** (§8)
6. **Flow** — main menu (**New Game / Continue / Options / Quit Game**), Options (Control = how to play, Audio, Video), pause, **save to disk (§15)**, cutscene system + 3 cutscenes, **Win / End Screen** with play time and credits, scene transitions, all scenes registered in Build Settings by the setup tool, **campfire fast travel** between the Outdoor and Castle campfires; the menus, HUD and Defeat/Win screens become **real Canvas objects saved in their scenes and prefabs** (§2, workflow rule 1)
7. **Audio** — ambient per area, SFX hooks, music system with fight-layer crossfade and boss music
8. **Polish & verification** — hit-stop, screen shake, hit flash, particles; run the **one-button test** (§4), check the boss **feel acceptance** list (§7), report gameplay time from the timer, and make a Windows build (the Quit button only works in a build, not in the editor)

If something here is ambiguous or technically problematic, make a reasonable choice, note it in your summary, and keep going. Ask before major deviations from the design.

---

## 14. Assist Mode (for the class demo)

Hidden and **off by default**. Toggled with **F9 in the pause menu**. While on: damage to Creampup is halved and rounded down (1-heart hits deal 0, 2-heart hits deal 1), and a **level select** is available in the pause menu (every Outdoor and Castle campfire, Boss Room). A small "ASSIST" tag shows on the HUD so it is never on by accident. While Assist Mode is on, the pause menu also has a **+3 boss deaths** button that raises `bossDeaths` by 3, so every pity-stock tier (§8) can be shown in a short demo. Purpose: show every feature during a short presentation even if the presenter can't beat the Hollow Knight-level boss live.

---

## 15. Save to disk

- **File:** one JSON file, `savegame.json`, in `Application.persistentDataPath`. It holds a format version, the campfire snapshot, the progress that survives retries (`bossDeaths`, unlocked pity tiers, pity items, boss-intro-seen flag), the score (§12a) and total play time.
- **When:** autosave whenever the campfire snapshot is saved — **resting** (and arriving by fast travel), **lighting a campfire**, **closing the shop**, and **starting a level** (the level-start campfire).
- **Writing:** write to a temporary file, then replace the save, so a crash never leaves a half-written file. If the file can't be read, treat it as missing and keep a `.bak` copy.
- **Main menu:** **Continue** appears only if a valid save exists. It restores the snapshot and the retry-surviving progress and places Creampup resting at the last campfire (this counts as a rest). **New Game** asks "Overwrite your saved game?" before it starts; the old save stays on disk until the new game's first autosave replaces it.
- **Retry** (§5) restores from the in-memory snapshot and never reads the file. Assist Mode (§14) is not saved and is off on every launch.
