using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Creampup's attacks and healing: the 2-hit punch combo, the pogo punch, the bark wave and
    /// Medicine. Input is read here; the body is moved by PlayerController.
    ///
    /// Anti-spam rules (spec section 4) live in this class: a 0.3 s recovery after the combo, a light
    /// recoil on a connecting punch, a sugar
    /// cost for shooting (sugar comes only from landing punches), and a drink that slows Creampup down.
    /// </summary>
    [RequireComponent(typeof(PlayerController))]
    public class PlayerCombat : MonoBehaviour
    {
        enum Swing { None, Hit1, Hit2, Pogo }

        PlayerController controller;
        CombatTuning tuning;
        AssetCatalog catalog;

        // Punch state.
        Swing swing = Swing.None;
        float swingStartedAt;
        float swingEndsAt;
        float recoveryUntil;       // no new punch before this
        float comboOpenUntil;      // hit 2 may start before this (set when hit 1 ends)
        bool hitLanded;            // this swing has connected at least once
        bool punchChecked;         // the hitbox has been tested at least once this swing
        readonly HashSet<IDamageable> hitThisSwing = new HashSet<IDamageable>();

        // Input buffering (a press just before the swing ends still counts).
        float punchPressedAt = -10f;
        float shootPressedAt = -10f;
        const float InputBuffer = 0.12f;

        float nextShotAt;

        // Drinking medicine.
        bool channeling;
        float channelEndsAt;

        readonly List<Collider2D> overlapBuffer = new List<Collider2D>();
        ContactFilter2D enemyFilter;

        public void Init(AssetCatalog assetCatalog)
        {
            catalog = assetCatalog;
        }

        void Awake()
        {
            controller = GetComponent<PlayerController>();
            tuning = Tuning.Combat;
            enemyFilter = new ContactFilter2D { useTriggers = true };
            enemyFilter.SetLayerMask(LayerMask.GetMask(Layers.EnemyName));
        }

        void Update()
        {
            if (controller.State == PlayerState.Dead) return;

            if (GameInput.Punch.WasPressedThisFrame()) punchPressedAt = Time.time;
            if (GameInput.Shoot.WasPressedThisFrame()) shootPressedAt = Time.time;

            UpdateChannel();
            UpdateSwing();

            if (controller.CanAct && swing == Swing.None && !channeling)
            {
                if (GameInput.Medicine.WasPressedThisFrame()) TryDrinkMedicine();
                else if (Time.time - shootPressedAt <= InputBuffer) TryShoot();
                else if (Time.time - punchPressedAt <= InputBuffer) TryPunch();
            }
        }

        // --- Punch ---

        void TryPunch()
        {
            // Hit 2 may chain inside the combo window after hit 1. Anything else has to wait out the
            // recovery, so mashing never speeds the punch up.
            bool chain = swing == Swing.None && Time.time <= comboOpenUntil && lastSwing == Swing.Hit1;
            if (!chain && Time.time < recoveryUntil) return;

            // In the air, punching with an enemy close below turns into a pogo punch on its own.
            // Holding Down still forces a pogo, for players who prefer it.
            if (!controller.Grounded && (controller.DownHeld || EnemyBelow()))
            {
                StartSwing(Swing.Pogo, tuning.pogoTime);
                return;
            }

            StartSwing(chain ? Swing.Hit2 : Swing.Hit1, tuning.punchHitTime);
        }

        /// <summary>
        /// True when something hittable is under Creampup's feet, within the auto-pogo box. An enemy
        /// level with him (its top above his feet) does not count: that one gets a normal punch.
        /// </summary>
        bool EnemyBelow()
        {
            float width = tuning.pogoAutoWidthPx / Tuning.PixelsPerUnit;
            float depth = tuning.pogoAutoDepthPx / Tuning.PixelsPerUnit;
            Vector2 feet = controller.FeetPosition;

            overlapBuffer.Clear();
            Physics2D.OverlapBox(feet + new Vector2(0f, -depth / 2f), new Vector2(width, depth), 0f, enemyFilter, overlapBuffer);
            foreach (Collider2D collider in overlapBuffer)
            {
                if (collider.bounds.max.y > feet.y + 0.25f) continue; // beside him, not below
                if (collider.GetComponentInParent<IDamageable>() != null) return true;
            }
            return false;
        }

        Swing lastSwing = Swing.None;

        void StartSwing(Swing next, float duration)
        {
            swing = next;
            lastSwing = next;
            swingStartedAt = Time.time;
            swingEndsAt = Time.time + duration;
            hitLanded = false;
            hitThisSwing.Clear();
            punchChecked = false;
            punchPressedAt = -10f;

            if (next == Swing.Pogo) controller.BeginAction(PlayerState.AttackDown, duration);
            else controller.BeginAction(PlayerState.Attack, duration);

            AudioManager.Instance?.PlaySfx("punch", 1f, 0.05f);
        }

        void UpdateSwing()
        {
            if (swing == Swing.None) return;

            // The controller ended the attack state on its own timer (a hit clears the swing earlier,
            // through Interrupt). Finish the swing so its recovery still applies.
            if (controller.State != PlayerState.Attack && controller.State != PlayerState.AttackDown)
            {
                EndSwing();
                return;
            }

            float t = Time.time - swingStartedAt;
            if (swing == Swing.Pogo)
            {
                if (t >= tuning.pogoActiveFrom) DoPogoHit();
            }
            else if (t >= tuning.punchActiveFrom && (t <= tuning.punchActiveTo || !punchChecked))
            {
                // The live window is only frame 4 (about 33 ms); at a low frame rate one Update can step
                // over it, so the box is always tested at least once after it opens.
                punchChecked = true;
                DoPunchHit();
            }

            if (Time.time >= swingEndsAt) EndSwing();
        }

        void EndSwing()
        {
            Swing finished = swing;
            swing = Swing.None;

            switch (finished)
            {
                case Swing.Hit1:
                    comboOpenUntil = Time.time + tuning.comboWindow;
                    recoveryUntil = Time.time + tuning.singleRecovery;
                    break;
                case Swing.Hit2:
                    comboOpenUntil = 0f;
                    recoveryUntil = Time.time + tuning.comboRecovery;
                    break;
                case Swing.Pogo:
                    if (!hitLanded) recoveryUntil = Time.time + tuning.pogoMissRecovery;
                    break;
            }

            // A punch pressed during the swing chains straight into hit 2 (the buffer allows it).
            // The controller already ended the action state on its own timer.
        }

        void DoPunchHit()
        {
            float reach = tuning.punchReachPx / Tuning.PixelsPerUnit;
            float height = tuning.punchHeightPx / Tuning.PixelsPerUnit;
            Vector2 feet = controller.FeetPosition;
            int facing = controller.Facing;

            // The box starts at Creampup's front edge and reaches 20 px forward.
            Vector2 center = feet + new Vector2(facing * (0.34f + reach / 2f), 0.4f);
            var size = new Vector2(reach, height);

            int connected = HitAll(center, size, tuning.punchDamage, HitKind.Punch, new Vector2(facing, 0f));
            if (connected > 0 && !hitLanded)
            {
                hitLanded = true;
                // A light push back (once per swing), so Creampup can't stand inside an enemy and mash.
                if (tuning.recoilPx > 0f && tuning.recoilTime > 0f)
                {
                    float speed = (tuning.recoilPx / Tuning.PixelsPerUnit) / tuning.recoilTime;
                    controller.SetForcedVelocityX(-facing * speed, tuning.recoilTime);
                }
            }
        }

        void DoPogoHit()
        {
            float reach = tuning.pogoReachPx / Tuning.PixelsPerUnit;
            float width = tuning.pogoWidthPx / Tuning.PixelsPerUnit;
            Vector2 feet = controller.FeetPosition;

            Vector2 center = feet + new Vector2(0f, 0.1f - reach / 2f + 0.15f);
            var size = new Vector2(width, reach + 0.3f);

            int connected = HitAll(center, size, tuning.punchDamage, HitKind.Pogo, Vector2.down);
            if (connected > 0)
            {
                hitLanded = true;
                controller.Bounce(tuning.pogoHeightFraction);
                swing = Swing.None;
                recoveryUntil = 0f;
            }
        }

        /// <summary>Hits every IDamageable in the box once per swing. Returns how many were hit (not blocked).</summary>
        int HitAll(Vector2 center, Vector2 size, int damage, HitKind kind, Vector2 direction)
        {
            overlapBuffer.Clear();
            Physics2D.OverlapBox(center, size, 0f, enemyFilter, overlapBuffer);

            int connected = 0;
            foreach (Collider2D collider in overlapBuffer)
            {
                IDamageable target = collider.GetComponentInParent<IDamageable>();
                if (target == null || !hitThisSwing.Add(target)) continue;

                HitResult result = target.ReceiveHit(new HitInfo
                {
                    damage = damage,
                    kind = kind,
                    origin = controller.FeetPosition,
                    direction = direction
                });

                if (result == HitResult.Hit)
                {
                    connected++;
                    GameState.Instance?.AddSugar(1);
                    AudioManager.Instance?.PlaySfx(kind == HitKind.Pogo ? "pogo_bounce" : "punch_hit", 1f, 0.05f);
                    HitStop.Do(tuning.hitStop);
                    CameraFollow.Shake(tuning.shakeAmount * 0.5f, tuning.shakeTime);
                }
                else if (result == HitResult.Blocked)
                {
                    AudioManager.Instance?.PlaySfx("shield_block");
                }
            }
            return connected;
        }

        // --- Shoot ---

        void TryShoot()
        {
            if (Time.time < nextShotAt) return;
            GameState state = GameState.Instance;
            if (state == null) return;

            shootPressedAt = -10f;
            if (!state.TrySpendSugar(tuning.shootCost))
            {
                HUD.Say("Need " + tuning.shootCost + " sugar to bark");
                HUD.FlashSugar();
                nextShotAt = Time.time + 0.25f;
                return;
            }

            nextShotAt = Time.time + tuning.shootCooldown;
            controller.BeginAction(PlayerState.Shoot, tuning.shootTime);

            int facing = controller.Facing;
            Vector2 start = controller.FeetPosition + new Vector2(facing * 0.7f, 0.45f);
            BarkWave.Spawn(start, facing, tuning.shootDamage, catalog);
            AudioManager.Instance?.PlaySfx("bark_shot", 1f, 0.05f);
        }

        // --- Medicine ---

        void TryDrinkMedicine()
        {
            GameState state = GameState.Instance;
            if (state == null || !controller.Grounded) return;

            if (state.hearts >= state.maxHearts)
            {
                HUD.Say("Hearts are already full");
                return;
            }
            if (state.medicine <= 0)
            {
                HUD.Say("No medicine left");
                return;
            }

            // The flask is used up when the drink starts, so a hit during the drink wastes it.
            state.medicine--;
            state.NotifyChanged();

            channeling = true;
            channelEndsAt = Time.time + tuning.medicineTime;
            controller.BeginHeal();
            AudioManager.Instance?.PlaySfx("medicine_drink");
        }

        void UpdateChannel()
        {
            if (!channeling) return;

            // A hit (or anything else) took Creampup out of the Heal state: the flask is lost.
            if (controller.State != PlayerState.Heal)
            {
                channeling = false;
                return;
            }

            if (Time.time >= channelEndsAt)
            {
                channeling = false;
                GameState.Instance?.Heal(1);
                controller.EndAction();
                AudioManager.Instance?.PlaySfx("heal_complete");
            }
        }

        /// <summary>Called by PlayerHealth when Creampup is hit: drops any swing or channel.</summary>
        public void Interrupt()
        {
            swing = Swing.None;
            channeling = false;
            punchPressedAt = -10f;
            shootPressedAt = -10f;
            comboOpenUntil = 0f;
        }
    }
}
