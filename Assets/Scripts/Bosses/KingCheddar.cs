using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>A named animation of King Cheddar: frames for phase 1 and phase 2 (the _p2 set).</summary>
    [Serializable]
    public class BossAnim
    {
        public string name;
        public float fps = 6f;
        public bool loop = true;
        public Sprite[] phase1 = new Sprite[0];
        public Sprite[] phase2 = new Sprite[0];
    }

    /// <summary>
    /// King Cheddar (Boss Room, spec §7, simplified for the submission). Read → dodge → punish:
    /// <list type="bullet">
    /// <item><b>Fork Lunge:</b> crouches with a glint on the fork (0.4 s), dashes past Creampup; dash
    /// through him or jump over. The fork sticks in the floor: 1.0 s punish.</item>
    /// <item><b>Leap Slam:</b> jumps high, a shadow tracks Creampup, locks, he slams down and sends small
    /// shockwaves both ways (jump them). Lands dizzy: 1.2 s punish.</item>
    /// <item><b>Cheese Wheel:</b> throw wind-up (0.4 s), a wheel rolls along the floor (jump it), rebounds
    /// off the wall once and rolls back (jump it again). Recovery 0.6 s.</item>
    /// </list>
    /// HP 100, contact damage 1 heart, a body box narrower than the 6-tile picture so a dash passes through.
    /// At half health he roars for 1.5 s (no damage, hits bounce off) and switches to the _p2 pictures;
    /// every attack is then 1.25 times faster. Defeated: points, the defeat pose, then the Win screen.
    ///
    /// The pictures are single frames (Art/Sprites/KingCheddar/KingCheddar(_p2)/&lt;anim&gt;/), played by
    /// this script rather than an Animator; the prefab generator fills <see cref="anims"/>.
    /// </summary>
    public class KingCheddar : EnemyBase
    {
        public const string DisplayName = "KING CHEDDAR";

        enum Mode { Waiting, Intro, Idle, LungeTell, Lunge, LungeStuck, LeapUp, LeapHang, LeapLock, LeapFall, Dizzy, ThrowTell, ThrowRecover, Roar, Dead }
        enum Attack { None, Lunge, Leap, Wheel }

        [Header("King Cheddar")]
        public BossAnim[] anims = new BossAnim[0];

        /// <summary>
        /// Build All rebuilds the prefab's tuning from the code defaults only while this is below
        /// <see cref="TuningVersion"/>; after that it only refreshes the pictures, so values changed in the
        /// Inspector stay.
        /// </summary>
        public const int TuningVersion = 2;
        [HideInInspector] public int tuningVersion;
        [Tooltip("The pictures face left; flipped when he faces right.")]
        [SerializeField] bool artFacesRight;

        [Tooltip("The fight starts when Creampup is this many tiles past the left wall (the door), comes within the range below, or hits him.")]
        [SerializeField] float startFightOffset = 6f;
        [SerializeField] float startFightRange = 16f;
        [SerializeField] float introTime = 1.2f;

        [Header("Fork Lunge")]
        [SerializeField] float lungeTell = 0.6f;
        [Tooltip("Charge speed, tiles per second (playtest: x0.7).")]
        [SerializeField] float lungeSpeed = 10.5f;
        [Tooltip("He lunges this far past where Creampup stood.")]
        [SerializeField] float lungeOvershoot = 3f;
        [SerializeField] float lungeMaxDistance = 14f;
        [SerializeField] float lungeStuck = 1.0f;
        [SerializeField] Vector2 forkOffset = new Vector2(2.0f, 1.0f);
        [SerializeField] Vector2 forkSize = new Vector2(1.8f, 0.5f);

        [Header("Leap Slam")]
        [SerializeField] float leapRise = 0.45f;
        [SerializeField] float leapHeight = 9.5f;
        [SerializeField] float leapTrack = 0.9f;
        [Tooltip("The shadow stops and flashes this long before he falls.")]
        [SerializeField] float leapLock = 0.6f;
        [Tooltip("Sideways speed while rising, tiles per second (playtest: x0.7).")]
        [SerializeField] float leapDriftSpeed = 7f;
        [Tooltip("How fast the shadow follows Creampup, tiles per second (playtest: x0.7).")]
        [SerializeField] float leapTrackSpeed = 6.3f;
        [SerializeField] float leapFall = 0.22f;
        [SerializeField] float dizzyTime = 1.2f;
        [SerializeField] float shockwaveSpeed = 7f;
        [SerializeField] float shockwaveRange = 8f;
        [Tooltip("A shockwave is gone after this many seconds at the latest.")]
        [SerializeField] float shockwaveLife = 1.5f;

        [Header("Cheese Wheel")]
        [SerializeField] float throwTell = 0.6f;
        [SerializeField] float throwRecover = 0.6f;
        [SerializeField] float wheelSpeed = 7f;
        [Tooltip("A wheel is gone after this many seconds at the latest.")]
        [SerializeField] float wheelMaxLife = 4f;

        [Header("Phases")]
        [SerializeField] float roarTime = 1.5f;
        [SerializeField] float phase2Speed = 1.15f;
        [SerializeField] Vector2 idleGapPhase1 = new Vector2(1.0f, 1.5f);
        [SerializeField] Vector2 idleGapPhase2 = new Vector2(0.6f, 1.0f);

        [Header("End")]
        [SerializeField] float defeatShowTime = 2.5f;
        [SerializeField] string winScene = "WinScreen";

        public static KingCheddar Active { get; private set; }

        Mode mode;
        float modeTime;
        float modeLength;
        int phase = 1;
        Attack lastAttack;
        float arenaLeft = -1000f;
        float arenaRight = 1000f;
        float floorY;
        float lungeTargetX;
        float leapX;
        int playerMask;
        PlayerHealth playerHealth;

        BossAnim currentAnim;
        bool animLoop;
        float animTime;
        int heldFrame = -1;

        SpriteRenderer shadow;
        SpriteRenderer doorClosed;
        SpriteRenderer doorOpen;
        readonly List<GameObject> spawned = new List<GameObject>();

        float Speed => phase == 2 ? phase2Speed : 1f;
        float HalfWidth => box != null ? box.size.x * 0.5f : 1f;
        public float HealthFraction => maxHealth > 0 ? Mathf.Clamp01((float)health / maxHealth) : 0f;
        public bool FightStarted => mode != Mode.Waiting;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetBossStatics() => Active = null;

        protected override int ScorePoints(ScoreTable table) => table.kingCheddar;

        public override bool Telegraphs => true;

        protected override void Awake()
        {
            punchKnockback = false;
            playerMask = LayerMask.GetMask(Layers.PlayerName);
            base.Awake();
            Active = this;
            floorY = home.y;
        }

        void Start()
        {
            // After Awake, so the level's ground collider is in place for the wall checks.
            FindArena();
            MakeDoor();
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (Active == this) Active = null;
            ClearSpawned();
        }

        /// <summary>The walls left and right of where he stands (the room's sides).</summary>
        void FindArena()
        {
            int ground = LayerMask.GetMask(Layers.GroundName);
            Vector2 from = home + new Vector2(0f, 0.6f);
            RaycastHit2D left = Physics2D.Raycast(from, Vector2.left, 60f, ground);
            RaycastHit2D right = Physics2D.Raycast(from, Vector2.right, 60f, ground);
            arenaLeft = left.collider != null ? left.point.x : home.x - 20f;
            arenaRight = right.collider != null ? right.point.x : home.x + 20f;
            if (arenaRight - arenaLeft < 6f)
            {
                Debug.LogWarning("KingCheddar: the walls found are only " + (arenaRight - arenaLeft).ToString("0.0") +
                                 " tiles apart; using 20 tiles each side instead. Is he standing inside a wall?");
                arenaLeft = home.x - 20f;
                arenaRight = home.x + 20f;
            }
        }

        /// <summary>The Leap Slam's floor shadow: made when he hangs above Creampup, destroyed on landing.</summary>
        void ShowShadow()
        {
            if (shadow != null) return;
            var go = new GameObject("LeapShadow");
            shadow = go.AddComponent<SpriteRenderer>();
            shadow.sprite = SpriteFactory.Box();
            shadow.color = new Color(0.2f, 0.05f, 0.1f, 0.45f);
            shadow.sortingOrder = SortOrder.Characters - 1;
            go.transform.localScale = new Vector3(2.4f, 0.25f, 1f);
            go.transform.position = new Vector3(leapX, floorY + 0.02f, 0f);
        }

        void DestroyShadow()
        {
            if (shadow != null) Destroy(shadow.gameObject);
            shadow = null;
        }

        /// <summary>The door Creampup came in by, just inside the left wall; it shuts when the fight starts.</summary>
        void MakeDoor()
        {
            AssetCatalog catalog = Catalog;
            if (catalog == null) return;
            Sprite closed = catalog.FindSprite("obj_door_castle_closed");
            Sprite open = catalog.FindSprite("obj_door_castle_open");
            if (closed == null) return;

            var root = new GameObject("ThroneRoomDoor");
            root.transform.position = new Vector3(arenaLeft + 1.1f, floorY - LevelLoader.GroundSink, 0f);
            doorClosed = AddPicture(root.transform, "Closed", closed);
            doorOpen = open != null ? AddPicture(root.transform, "Open", open) : null;
            SetDoor(false);
        }

        static SpriteRenderer AddPicture(Transform parent, string name, Sprite picture)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sprite = picture;
            renderer.sortingOrder = SortOrder.Door;
            return renderer;
        }

        void SetDoor(bool shut)
        {
            if (doorClosed != null) doorClosed.enabled = shut || doorOpen == null;
            if (doorOpen != null) doorOpen.enabled = !shut;
        }

        protected override void ResetState()
        {
            phase = 1;
            lastAttack = Attack.None;
            facing = -1;
            SetMode(Mode.Waiting, 0f);
            PlayAnim("idle");
            DestroyShadow();
        }

        // --- Hits ---

        protected override bool Blocks(HitInfo hit) => mode == Mode.Roar || mode == Mode.Intro || mode == Mode.Dead;

        protected override void OnHit(HitInfo hit)
        {
            if (mode == Mode.Waiting) StartFight();
            HUD.BossBar(DisplayName, HealthFraction);
            if (phase == 1 && health > 0 && health <= maxHealth / 2) StartRoar();
        }

        protected override void Die()
        {
            health = 0;
            aggroed = false;
            TelegraphGlow(false);
            if (box != null) box.enabled = false;
            DestroyShadow();
            ClearSpawned();
            ScoreTable.Award(ScorePoints(ScoreTable.Get()), Position + new Vector2(0f, 3f));
            AudioManager.Instance?.PlaySfx("boss_die");
            AudioManager.Instance?.SetBossMusic(false);
            CameraFollow.Shake(0.2f, 0.4f);
            HUD.BossBar(DisplayName, 0f);
            if (GameState.Instance != null)
            {
                GameState.Instance.bossDefeated = true;
                GameState.Instance.NotifyChanged();
            }

            // Back on the floor if he died in the air.
            body.position = new Vector2(body.position.x, floorY);
            transform.position = body.position;
            SetMode(Mode.Dead, 0f);
            PlayAnim("defeat", false);
            StartCoroutine(GoToWin());
        }

        IEnumerator GoToWin()
        {
            yield return new WaitForSeconds(defeatShowTime);
            HUD.HideBossBar();
            if (SceneFlow.Instance != null && Application.CanStreamedLevelBeLoaded(winScene))
                SceneFlow.Instance.LoadScene(winScene);
            else
                Debug.LogError("KingCheddar: the scene '" + winScene + "' is not in Build Settings. Run Tools > Cake Dog > Build All.");
        }

        // --- Loop ---

        protected override void Update()
        {
            base.Update();
            if (sprite != null) sprite.flipX = artFacesRight ? facing < 0 : facing > 0;
            AdvanceAnim(Time.deltaTime);

            // Creampup down: nothing of the attack stays on the floor.
            PlayerController player = Player;
            bool playerDown = player == null || player.State == PlayerState.Dead;
            if (playerDown && (spawned.Count > 0 || shadow != null)) ClearSpawned();
        }

        protected override void Tick(float dt)
        {
            modeTime += dt;
            PlayerController player = Player;
            float playerX = player != null ? player.FeetPosition.x : Position.x;

            switch (mode)
            {
                case Mode.Waiting:
                    // A few steps into the room the door shuts behind Creampup and the duel starts.
                    if (player != null && (player.FeetPosition.x > arenaLeft + startFightOffset || PlayerWithin(startFightRange))) StartFight();
                    break;

                case Mode.Intro:
                    FacePlayer(playerX);
                    if (modeTime >= modeLength) StartIdle();
                    break;

                case Mode.Idle:
                    FacePlayer(playerX);
                    if (modeTime >= modeLength) ChooseAttack(playerX);
                    break;

                case Mode.LungeTell:
                    TelegraphGlow(true);
                    if (modeTime >= modeLength)
                    {
                        TelegraphGlow(false);
                        SetMode(Mode.Lunge, 5f);
                        PlayAnim("lunge", false);
                        AudioManager.Instance?.PlaySfx("boss_lunge");
                    }
                    break;

                case Mode.Lunge:
                {
                    float step = lungeSpeed * Speed * dt * facing;
                    float x = Position.x + step;
                    bool arrived = facing > 0 ? x >= lungeTargetX : x <= lungeTargetX;
                    if (arrived) x = lungeTargetX;
                    body.MovePosition(new Vector2(x, floorY));
                    ForkHit();
                    if (arrived || modeTime >= modeLength)
                    {
                        SetMode(Mode.LungeStuck, lungeStuck / Speed);
                        HoldLast("lunge");
                        CameraFollow.Shake(0.06f, 0.12f);
                    }
                    break;
                }

                case Mode.LungeStuck:
                    if (modeTime >= modeLength) StartIdle();
                    break;

                case Mode.LeapUp:
                {
                    float t = Mathf.Clamp01(modeTime / modeLength);
                    float y = floorY + leapHeight * (1f - (1f - t) * (1f - t));
                    leapX = Mathf.MoveTowards(Position.x, ClampX(playerX), leapDriftSpeed * dt);
                    body.MovePosition(new Vector2(leapX, y));
                    if (t >= 1f)
                    {
                        SetMode(Mode.LeapHang, leapTrack / Speed);
                        ShowShadow();
                    }
                    break;
                }

                case Mode.LeapHang:
                    // The shadow (and he, high above) follows Creampup.
                    leapX = Mathf.MoveTowards(leapX, ClampX(playerX), leapTrackSpeed * Speed * dt);
                    body.MovePosition(new Vector2(leapX, floorY + leapHeight));
                    MoveShadow(leapX, false);
                    if (modeTime >= modeLength) SetMode(Mode.LeapLock, leapLock / Speed);
                    break;

                case Mode.LeapLock:
                    MoveShadow(leapX, true);
                    if (modeTime >= modeLength)
                    {
                        SetMode(Mode.LeapFall, leapFall / Speed);
                        AudioManager.Instance?.PlaySfx("boss_slam_fall");
                    }
                    break;

                case Mode.LeapFall:
                {
                    float t = Mathf.Clamp01(modeTime / modeLength);
                    body.MovePosition(new Vector2(leapX, floorY + leapHeight * (1f - t * t)));
                    if (t >= 1f) Land();
                    break;
                }

                case Mode.Dizzy:
                    if (modeTime >= modeLength) StartIdle();
                    break;

                case Mode.ThrowTell:
                    TelegraphGlow(true);
                    if (modeTime >= modeLength)
                    {
                        TelegraphGlow(false);
                        HoldFrame("throw", 1);
                        ThrowWheel();
                        SetMode(Mode.ThrowRecover, throwRecover / Speed);
                    }
                    break;

                case Mode.ThrowRecover:
                    if (modeTime >= modeLength) StartIdle();
                    break;

                case Mode.Roar:
                    if (modeTime >= modeLength) StartIdle();
                    break;
            }
        }

        // --- Modes ---

        void SetMode(Mode next, float length)
        {
            mode = next;
            modeTime = 0f;
            modeLength = length;
        }

        void StartFight()
        {
            if (mode != Mode.Waiting) return;
            aggroed = true;
            SetDoor(true);
            AudioManager.Instance?.PlaySfx("door_close");
            AudioManager.Instance?.SetBossMusic(true);
            HUD.BossBar(DisplayName, HealthFraction);
            SetMode(Mode.Intro, introTime);
            PlayAnim("roar");
        }

        void StartIdle()
        {
            TelegraphGlow(false);
            Vector2 gap = phase == 2 ? idleGapPhase2 : idleGapPhase1;
            SetMode(Mode.Idle, UnityEngine.Random.Range(gap.x, gap.y));
            PlayAnim("idle");
        }

        void StartRoar()
        {
            phase = 2;
            TelegraphGlow(false);
            ClearSpawned();
            // A roar in mid-air would leave him floating: drop him to the floor first.
            body.position = new Vector2(ClampX(Position.x), floorY);
            transform.position = body.position;
            SetMode(Mode.Roar, roarTime);
            PlayAnim("roar");
            AudioManager.Instance?.PlaySfx("boss_roar");
            CameraFollow.Shake(0.12f, roarTime * 0.8f);
            HUD.Say("King Cheddar is furious!", 1.6f);
        }

        void ChooseAttack(float playerX)
        {
            bool near = Mathf.Abs(playerX - Position.x) < 6f;
            // Weighted by distance, never the same attack twice in a row (spec §7).
            float lunge = near ? 0.35f : 0.4f;
            float leap = near ? 0.45f : 0.25f;
            float wheel = near ? 0.2f : 0.35f;
            if (lastAttack == Attack.Lunge) lunge = 0f;
            if (lastAttack == Attack.Leap) leap = 0f;
            if (lastAttack == Attack.Wheel) wheel = 0f;

            float roll = UnityEngine.Random.value * (lunge + leap + wheel);
            if (roll < lunge) StartLunge(playerX);
            else if (roll < lunge + leap) StartLeap();
            else StartThrow(playerX);
        }

        void StartLunge(float playerX)
        {
            lastAttack = Attack.Lunge;
            FacePlayer(playerX);
            float target = playerX + facing * lungeOvershoot;
            float limit = Position.x + facing * lungeMaxDistance;
            target = facing > 0 ? Mathf.Min(target, limit) : Mathf.Max(target, limit);
            lungeTargetX = ClampX(target);
            SetMode(Mode.LungeTell, Mathf.Max(0.3f, lungeTell / Speed));
            PlayAnim("lunge_tell", false);
            Fx.Sparkle(Position + new Vector2(facing * (forkOffset.x + 0.6f), forkOffset.y + 0.2f), 1.3f);
            AudioManager.Instance?.PlaySfx("boss_glint");
        }

        void StartLeap()
        {
            lastAttack = Attack.Leap;
            leapX = Position.x;
            SetMode(Mode.LeapUp, leapRise / Speed);
            PlayAnim("air");
            AudioManager.Instance?.PlaySfx("boss_leap");
        }

        void Land()
        {
            DestroyShadow();
            body.MovePosition(new Vector2(leapX, floorY));
            CameraFollow.Shake(0.18f, 0.3f);
            AudioManager.Instance?.PlaySfx("boss_slam");
            SpawnShockwave(-1);
            SpawnShockwave(1);
            SetMode(Mode.Dizzy, dizzyTime / Speed);
            PlayAnim("dizzy");
        }

        void StartThrow(float playerX)
        {
            lastAttack = Attack.Wheel;
            FacePlayer(playerX);
            SetMode(Mode.ThrowTell, Mathf.Max(0.3f, throwTell / Speed));
            HoldFrame("throw", 0);
        }

        // --- Attack pieces ---

        void FacePlayer(float playerX)
        {
            if (Mathf.Abs(playerX - Position.x) > 0.2f) facing = playerX > Position.x ? 1 : -1;
        }

        float ClampX(float x) => Mathf.Clamp(x, arenaLeft + HalfWidth + 0.2f, arenaRight - HalfWidth - 0.2f);

        void ForkHit()
        {
            Vector2 center = Position + new Vector2(facing * forkOffset.x, forkOffset.y);
            if (Physics2D.OverlapBox(center, forkSize, 0f, playerMask) != null) HurtPlayer(1);
        }

        void HurtPlayer(int amount)
        {
            if (playerHealth == null && PlayerController.Current != null)
                playerHealth = PlayerController.Current.GetComponent<PlayerHealth>();
            if (playerHealth != null) playerHealth.TakeDamage(amount, Position);
        }

        void MoveShadow(float x, bool locked)
        {
            if (shadow == null) return;
            shadow.transform.position = new Vector3(x, floorY + 0.02f, 0f);
            float pulse = locked ? (Mathf.Sin(Time.time * 40f) > 0f ? 0.7f : 0.4f) : 0.45f;
            Color c = shadow.color;
            c.a = pulse;
            shadow.color = c;
        }

        void SpawnShockwave(int direction)
        {
            var go = new GameObject("Shockwave");
            go.transform.position = new Vector3(leapX + direction * (HalfWidth + 0.2f), floorY, 0f);
            var wave = go.AddComponent<BossShockwave>();
            wave.Launch(direction, shockwaveSpeed * Speed, shockwaveRange, shockwaveLife, arenaLeft, arenaRight, Catalog);
            spawned.Add(go);
        }

        void ThrowWheel()
        {
            var go = new GameObject("CheeseWheel");
            go.transform.position = new Vector3(Position.x + facing * (HalfWidth + 0.5f), floorY, 0f);
            var wheel = go.AddComponent<CheeseWheel>();
            wheel.Launch(facing, wheelSpeed * Speed, wheelMaxLife, arenaLeft, arenaRight, Catalog);
            spawned.Add(go);
            AudioManager.Instance?.PlaySfx("boss_throw");
        }

        /// <summary>Removes every shockwave, wheel and the shadow (phase change, Creampup's death, defeat).</summary>
        void ClearSpawned()
        {
            DestroyShadow();
            foreach (GameObject go in spawned)
            {
                if (go != null) Destroy(go);
            }
            spawned.Clear();
        }

        // --- Pictures ---

        BossAnim FindAnim(string animName)
        {
            foreach (BossAnim anim in anims)
            {
                if (anim != null && anim.name == animName) return anim;
            }
            return null;
        }

        Sprite[] FramesOf(BossAnim anim)
        {
            if (anim == null) return null;
            if (phase == 2 && anim.phase2 != null && anim.phase2.Length > 0) return anim.phase2;
            return anim.phase1;
        }

        void PlayAnim(string animName, bool loop = true)
        {
            BossAnim anim = FindAnim(animName) ?? FindAnim("idle");
            if (anim == null) return;
            currentAnim = anim;
            animLoop = loop && anim.loop;
            animTime = 0f;
            heldFrame = -1;
            ShowFrameNow(0);
        }

        void HoldFrame(string animName, int frame)
        {
            BossAnim anim = FindAnim(animName) ?? FindAnim("idle");
            if (anim == null) return;
            currentAnim = anim;
            heldFrame = frame;
            ShowFrameNow(frame);
        }

        void HoldLast(string animName)
        {
            BossAnim anim = FindAnim(animName);
            Sprite[] frames = FramesOf(anim);
            HoldFrame(animName, frames != null ? frames.Length - 1 : 0);
        }

        void AdvanceAnim(float dt)
        {
            if (currentAnim == null) return;
            if (heldFrame >= 0)
            {
                ShowFrameNow(heldFrame); // follows the phase switch
                return;
            }
            Sprite[] frames = FramesOf(currentAnim);
            if (frames == null || frames.Length == 0) return;
            animTime += dt * Speed;
            int index = Mathf.FloorToInt(animTime * Mathf.Max(0.1f, currentAnim.fps));
            index = animLoop ? index % frames.Length : Mathf.Min(index, frames.Length - 1);
            ShowFrameNow(index);
        }

        void ShowFrameNow(int index)
        {
            Sprite[] frames = FramesOf(currentAnim);
            if (frames == null || frames.Length == 0 || sprite == null) return;
            sprite.sprite = frames[Mathf.Clamp(index, 0, frames.Length - 1)];
        }
    }
}
