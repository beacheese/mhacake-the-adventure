using System;
using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Singleton holding the current run: hearts, sugar, medicine, currency, upgrades and
    /// collected pickups, plus the last campfire snapshot and the progress that survives retries.
    /// Created automatically by GameBootstrap.
    /// </summary>
    public class GameState : MonoBehaviour
    {
        public static GameState Instance { get; private set; }

        public const int DefaultHearts = 3;
        public const int HeartCap = 5;
        public const int DefaultMaxSugar = 9;
        public const int DefaultMedicineCapacity = 2;

        // Current run state (these are what a snapshot copies).
        public int hearts = DefaultHearts;
        public int maxHearts = DefaultHearts;
        public int sugar;
        public int maxSugar = DefaultMaxSugar;
        public int medicine = DefaultMedicineCapacity;
        public int medicineCapacity = DefaultMedicineCapacity;
        public int crumbs;
        public int goldenCherries;
        public List<string> upgrades = new List<string>();
        public List<string> collectedIds = new List<string>();
        public List<string> litCampfires = new List<string>();
        public bool eliteDefeated;
        public bool bossDefeated;

        public const int MaxScore = 999999;
        public const string BossRoomScene = "BossRoom";

        /// <summary>
        /// Points for the whole run (items and defeated enemies, <see cref="ScoreTable"/>). Only goes up:
        /// not part of the snapshot, so a retry keeps it. New Game sets it to 0.
        /// </summary>
        public int score;

        /// <summary>Survives retries; not part of the snapshot.</summary>
        public PersistentProgress Progress { get; private set; } = new PersistentProgress();

        /// <summary>The state saved at the last campfire rest, or null before the first one.</summary>
        public CampfireSnapshot Snapshot { get; private set; }

        /// <summary>Scene of the level Creampup is in (set by the level bootstrap). Retry uses it when there is no snapshot yet.</summary>
        public string LastLevelScene;

        /// <summary>
        /// When set, the next level to load places Creampup resting at this campfire instead of at the
        /// map's start (retry, Continue and fast travel). The level bootstrap clears it.
        /// </summary>
        public string PendingArrivalCampfire;

        /// <summary>
        /// Set by a SceneDoor: the next level places Creampup in front of the door with this Door Id. A pending
        /// campfire (retry, Continue, travel) wins over it; retry and New Game clear it.
        /// </summary>
        public string PendingArrivalDoor;

        /// <summary>Raised whenever a value changes, so the HUD can refresh.</summary>
        public event Action Changed;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>Resets everything for a new game, including the progress that survives retries.</summary>
        public void NewGame()
        {
            hearts = maxHearts = DefaultHearts;
            sugar = 0;
            maxSugar = DefaultMaxSugar;
            medicine = medicineCapacity = DefaultMedicineCapacity;
            crumbs = 0;
            goldenCherries = 0;
            upgrades = new List<string>();
            collectedIds = new List<string>();
            litCampfires = new List<string>();
            eliteDefeated = false;
            bossDefeated = false;
            score = 0;
            Progress = new PersistentProgress();
            Snapshot = null;
            PendingArrivalCampfire = null;
            PendingArrivalDoor = null;
            GameTimer.Instance?.ResetTimer();
            NotifyChanged();
        }

        // --- Snapshots ---

        /// <summary>
        /// Saves the current state as the respawn point at <paramref name="campfireId"/>.
        /// The campfire is added to the lit list first, so the snapshot includes it.
        /// </summary>
        public CampfireSnapshot SaveSnapshot(string sceneName, string campfireId)
        {
            if (!litCampfires.Contains(campfireId)) litCampfires.Add(campfireId);
            Snapshot = CampfireSnapshot.Capture(this, sceneName, campfireId);
            return Snapshot;
        }

        /// <summary>Restores the last snapshot (hearts and medicine come back full). False if there is none.</summary>
        public bool RestoreSnapshot()
        {
            if (Snapshot == null) return false;
            Snapshot.ApplyTo(this);
            NotifyChanged();
            return true;
        }

        /// <summary>
        /// Retry from the last campfire: restores the snapshot (full hearts and flasks) and returns the
        /// scene to load. With no snapshot yet, the level starts over with full hearts and flasks.
        /// Returns null if there is no scene to go back to.
        /// </summary>
        public string PrepareRetry()
        {
            PendingArrivalDoor = null; // dying never uses doors: the last campfire (or the Boss Room start)

            // The Boss Room has no campfire: dying there starts the duel again at its entrance with
            // full hearts and flasks (crumbs, cherries and the score stay as they are).
            if (LastLevelScene == BossRoomScene)
            {
                Progress.bossDeaths++;
                hearts = maxHearts;
                medicine = medicineCapacity;
                sugar = 0;
                PendingArrivalCampfire = null;
                NotifyChanged();
                return BossRoomScene;
            }

            if (Snapshot != null)
            {
                RestoreSnapshot();
                PendingArrivalCampfire = Snapshot.campfireId;
                return Snapshot.sceneName;
            }

            hearts = maxHearts;
            medicine = medicineCapacity;
            PendingArrivalCampfire = null;
            NotifyChanged();
            return LastLevelScene;
        }

        // --- Small helpers used by gameplay code from Milestone 2 on ---

        /// <summary>Adds points (see <see cref="ScoreTable.Award"/>, which also shows the popup). Never goes down.</summary>
        public void AddScore(int points)
        {
            if (points <= 0) return;
            score = (int)Mathf.Min(MaxScore, (long)score + points);
            NotifyChanged();
        }

        public void AddCrumbs(int amount)
        {
            crumbs = Mathf.Max(0, crumbs + amount);
            NotifyChanged();
        }

        public bool TrySpendCrumbs(int amount)
        {
            if (crumbs < amount) return false;
            crumbs -= amount;
            NotifyChanged();
            return true;
        }

        public void AddGoldenCherries(int amount)
        {
            goldenCherries = Mathf.Max(0, goldenCherries + amount);
            NotifyChanged();
        }

        public void AddSugar(int amount)
        {
            sugar = Mathf.Clamp(sugar + amount, 0, maxSugar);
            NotifyChanged();
        }

        public bool TrySpendSugar(int amount)
        {
            if (sugar < amount) return false;
            sugar -= amount;
            NotifyChanged();
            return true;
        }

        public void Heal(int amount)
        {
            hearts = Mathf.Clamp(hearts + amount, 0, maxHearts);
            NotifyChanged();
        }

        public bool HasUpgrade(string id) => upgrades.Contains(id);

        public void AddUpgrade(string id)
        {
            if (!upgrades.Contains(id)) upgrades.Add(id);
            NotifyChanged();
        }

        public bool IsCollected(string entityId) => collectedIds.Contains(entityId);

        public void MarkCollected(string entityId)
        {
            if (!collectedIds.Contains(entityId)) collectedIds.Add(entityId);
        }

        public void NotifyChanged() => Changed?.Invoke();
    }
}
