using System;
using UnityEngine;

namespace CakeDog
{
    /// <summary>One difficulty setting (spec §6): enemy speed, attack rate and telegraph length.</summary>
    [Serializable]
    public class DifficultyValues
    {
        public string key = "meadow";

        /// <summary>Multiplies enemy movement speeds.</summary>
        public float speed = 1f;

        /// <summary>Multiplies how often enemies attack (cooldowns are divided by it).</summary>
        public float attackRate = 1f;

        /// <summary>Seconds an attack is telegraphed before it happens.</summary>
        public float telegraph = 0.5f;

        /// <summary>HP of the elite enemy (the Rat Guard) in this zone; 0 = the prefab's own value.</summary>
        public int eliteHealth;

        /// <summary>How big the elite enemy is drawn (and its body box) in this zone; 0 or 1 = normal size.</summary>
        public float eliteScale = 1f;
    }

    [Serializable]
    public class DifficultyFile
    {
        public string defaultKey = "meadow";
        public DifficultyValues[] zones = new DifficultyValues[0];
    }

    /// <summary>Reads Resources/Data/difficulty.json. Each zone (meadow, cave, approach, castle_hall) has one entry.</summary>
    public static class DifficultyConfig
    {
        static DifficultyFile file;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => file = null;

        static DifficultyFile File
        {
            get
            {
                if (file == null) file = DataLoader.Load<DifficultyFile>("difficulty") ?? new DifficultyFile();
                return file;
            }
        }

        /// <summary>The values for <paramref name="key"/>; an empty or unknown key gives the default entry.</summary>
        public static DifficultyValues Get(string key)
        {
            if (string.IsNullOrEmpty(key)) key = File.defaultKey;

            foreach (DifficultyValues values in File.zones)
            {
                if (values != null && values.key == key) return values;
            }
            foreach (DifficultyValues values in File.zones)
            {
                if (values != null && values.key == File.defaultKey) return values;
            }

            Debug.LogWarning("DifficultyConfig: no entry '" + key + "' in difficulty.json; using 1x values.");
            return new DifficultyValues { key = key };
        }
    }
}
