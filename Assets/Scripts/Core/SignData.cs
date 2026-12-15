using System;
using UnityEngine;

namespace CakeDog
{
    [Serializable]
    public class SignInfo
    {
        public string id;
        public string text;
        /// <summary>The zone it belongs to, in levels baked zone by zone.</summary>
        public string zone;
    }

    [Serializable]
    public class SignLevel
    {
        /// <summary>The level map name, for example "outdoor".</summary>
        public string level;
        public SignInfo[] signs = new SignInfo[0];
    }

    [Serializable]
    public class SignFile
    {
        public SignLevel[] levels = new SignLevel[0];
    }

    /// <summary>
    /// Tutorial sign texts from Resources/Data/signs.json. The Nth 'S' in a level map (in reading
    /// order: top row first, left to right) gets the Nth entry of that level.
    /// </summary>
    public static class SignDirectory
    {
        static SignFile file;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => file = null;

        /// <summary>Forgets the loaded file, so the next lookup reads it again (the baker calls this).</summary>
        public static void ClearCache() => file = null;

        static void Load()
        {
            if (file == null) file = DataLoader.Load<SignFile>("signs") ?? new SignFile();
        }

        /// <summary>The <paramref name="index"/>th entry of one zone of a level (its signs, left to right).</summary>
        public static SignInfo GetForZone(string levelName, string zoneId, int index)
        {
            Load();
            int seen = 0;
            foreach (SignLevel level in file.levels)
            {
                if (level.level != levelName) continue;
                foreach (SignInfo info in level.signs)
                {
                    if (info.zone == zoneId && seen++ == index) return info;
                }
            }

            Debug.LogWarning("SignDirectory: no entry " + index + " for zone '" + zoneId + "' of level '" + levelName + "' in signs.json.");
            return new SignInfo { id = levelName + "_" + zoneId + "_sign" + index, text = "..." };
        }

        /// <summary>The entry with this id in any level, or null (hand-placed signs look up their text).</summary>
        public static SignInfo FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Load();
            foreach (SignLevel level in file.levels)
            {
                foreach (SignInfo info in level.signs)
                {
                    if (info.id == id) return info;
                }
            }
            return null;
        }

        public static SignInfo Get(string levelName, int index)
        {
            Load();

            foreach (SignLevel level in file.levels)
            {
                if (level.level != levelName) continue;
                if (index >= 0 && index < level.signs.Length) return level.signs[index];
            }

            Debug.LogWarning("SignDirectory: no entry " + index + " for level '" + levelName + "' in signs.json.");
            return new SignInfo { id = levelName + "_sign" + index, text = "..." };
        }
    }
}
