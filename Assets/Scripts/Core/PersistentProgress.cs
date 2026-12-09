using System;
using System.Collections.Generic;

namespace CakeDog
{
    /// <summary>
    /// Progress that survives retries and is NOT part of the campfire snapshot
    /// (spec section 3 and Uncle Scoop's pity stock in section 8).
    /// Plain serializable data so the save file can store it later.
    /// </summary>
    [Serializable]
    public class PersistentProgress
    {
        /// <summary>Deaths inside the King Cheddar arena.</summary>
        public int bossDeaths;

        /// <summary>Highest pity tier Uncle Scoop has already announced (for the "!" marker).</summary>
        public int announcedTier;

        /// <summary>The boss intro cutscene has been seen and will not replay.</summary>
        public bool bossIntroSeen;

        // Purchased pity items. Permanent items are flags; Jelly Bombs are a carried count.
        public bool hasCandyCaneGlove;
        public int jellyBombs;
        public bool hasCreamShield;
        public bool hasMeteorSprinkle;

        /// <summary>Zones whose title card has been shown.</summary>
        public List<string> seenZones = new List<string>();

        /// <summary>One-way shortcuts (drop ropes) that have been opened. They stay open after a death too.</summary>
        public List<string> openedShortcuts = new List<string>();

        public const int JellyBombCapacity = 3;

        /// <summary>0 = normal stock, 1 = 3 deaths, 2 = 6, 3 = 9, 4 = 12 or more.</summary>
        public int UnlockedTier
        {
            get
            {
                if (bossDeaths >= 12) return 4;
                if (bossDeaths >= 9) return 3;
                if (bossDeaths >= 6) return 2;
                if (bossDeaths >= 3) return 1;
                return 0;
            }
        }

        /// <summary>Tier 4 makes everything in the shop cost half.</summary>
        public float PriceMultiplier => UnlockedTier >= 4 ? 0.5f : 1f;

        /// <summary>True when a tier has unlocked since Uncle Scoop last spoke about it.</summary>
        public bool HasUnseenTier => UnlockedTier > announcedTier;
    }
}
