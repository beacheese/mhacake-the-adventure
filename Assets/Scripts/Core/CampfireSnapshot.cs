using System;
using System.Collections.Generic;

namespace CakeDog
{
    /// <summary>
    /// A copy of the run state taken whenever Creampup rests at a campfire (or closes the shop).
    /// Retry restores it. Sugar is not kept: rest and retry always start with 0 sugar (spec §5); only
    /// crumbs and golden cherries (and bought upgrades) carry over. It is plain serializable data, so the save file (spec section 15)
    /// can store it with JsonUtility later.
    /// </summary>
    [Serializable]
    public class CampfireSnapshot
    {
        public string sceneName;
        public string campfireId;

        public int hearts;
        public int maxHearts;
        public int maxSugar;
        public int medicine;
        public int medicineCapacity;
        public int crumbs;
        public int goldenCherries;

        public List<string> upgrades = new List<string>();
        public List<string> collectedIds = new List<string>();
        public List<string> litCampfires = new List<string>();

        public bool eliteDefeated;
        public bool bossDefeated;

        /// <summary>Copies the current run state out of <paramref name="state"/>.</summary>
        public static CampfireSnapshot Capture(GameState state, string sceneName, string campfireId)
        {
            return new CampfireSnapshot
            {
                sceneName = sceneName,
                campfireId = campfireId,
                hearts = state.hearts,
                maxHearts = state.maxHearts,
                maxSugar = state.maxSugar,
                medicine = state.medicine,
                medicineCapacity = state.medicineCapacity,
                crumbs = state.crumbs,
                goldenCherries = state.goldenCherries,
                upgrades = new List<string>(state.upgrades),
                collectedIds = new List<string>(state.collectedIds),
                litCampfires = new List<string>(state.litCampfires),
                eliteDefeated = state.eliteDefeated,
                bossDefeated = state.bossDefeated,
            };
        }

        /// <summary>
        /// Writes this snapshot back into <paramref name="state"/> (retry). Hearts and medicine come back
        /// full and sugar starts at 0.
        /// </summary>
        public void ApplyTo(GameState state)
        {
            state.maxHearts = maxHearts;
            state.hearts = maxHearts;
            state.maxSugar = maxSugar;
            state.sugar = 0;
            state.medicineCapacity = medicineCapacity;
            state.medicine = medicineCapacity;
            state.crumbs = crumbs;
            state.goldenCherries = goldenCherries;
            state.upgrades = new List<string>(upgrades);
            state.collectedIds = new List<string>(collectedIds);
            state.litCampfires = new List<string>(litCampfires);
            state.eliteDefeated = eliteDefeated;
            state.bossDefeated = bossDefeated;
        }
    }
}
