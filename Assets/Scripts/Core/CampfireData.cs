using System;
using UnityEngine;

namespace CakeDog
{
    [Serializable]
    public class CampfireInfo
    {
        public string id;
        public string name;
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

        public static CampfireInfo Get(string levelName, int index)
        {
            if (file == null) file = DataLoader.Load<CampfireFile>("campfires") ?? new CampfireFile();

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
