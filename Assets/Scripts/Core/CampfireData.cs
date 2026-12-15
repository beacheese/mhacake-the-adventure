using System;
using UnityEngine;

namespace CakeDog
{
    [Serializable]
    public class CampfireInfo
    {
        public string id;
        public string name;
        /// <summary>The zone it belongs to, in levels baked zone by zone.</summary>
        public string zone;
    }

    [Serializable]
    public class CampfireLevel
    {
        /// <summary>The level map name, for example "level1".</summary>
        public string level;
        public CampfireInfo[] campfires = new CampfireInfo[0];
    }

    [Serializable]
    public class CampfireFile
    {
        public CampfireLevel[] levels = new CampfireLevel[0];
    }

    /// <summary>
    /// Names and ids of the campfires, from Resources/Data/campfires.json. The Nth 'C' in a level
    /// map (counted from the left) gets the Nth entry of that level.
    /// </summary>
    public static class CampfireDirectory
    {
        static CampfireFile file;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => file = null;

        /// <summary>Forgets the loaded file, so the next lookup reads it again (the baker calls this).</summary>
        public static void ClearCache() => file = null;

        static void Load()
        {
            if (file == null) file = DataLoader.Load<CampfireFile>("campfires") ?? new CampfireFile();
        }

        /// <summary>The <paramref name="index"/>th entry of one zone of a level (its candles, left to right).</summary>
        public static CampfireInfo GetForZone(string levelName, string zoneId, int index)
        {
            Load();
            int seen = 0;
            foreach (CampfireLevel level in file.levels)
            {
                if (level.level != levelName) continue;
                foreach (CampfireInfo info in level.campfires)
                {
                    if (info.zone == zoneId && seen++ == index) return info;
                }
            }

            Debug.LogWarning("CampfireDirectory: no entry " + index + " for zone '" + zoneId + "' of level '" + levelName + "' in campfires.json.");
            return new CampfireInfo { id = levelName + "_" + zoneId + "_fire" + index, name = "Campfire " + (index + 1) };
        }

        /// <summary>The entry with this id in any level, or null (hand-placed candles look up their name).</summary>
        public static CampfireInfo FindById(string id)
        {
            if (string.IsNullOrEmpty(id)) return null;
            Load();
            foreach (CampfireLevel level in file.levels)
            {
                foreach (CampfireInfo info in level.campfires)
                {
                    if (info.id == id) return info;
                }
            }
            return null;
        }

        public static CampfireInfo Get(string levelName, int index)
        {
            Load();

            foreach (CampfireLevel level in file.levels)
            {
                if (level.level != levelName) continue;
                if (index >= 0 && index < level.campfires.Length) return level.campfires[index];
            }

            Debug.LogWarning("CampfireDirectory: no entry " + index + " for level '" + levelName + "' in campfires.json.");
            return new CampfireInfo { id = levelName + "_fire" + index, name = "Campfire " + (index + 1) };
        }
    }
}
