using System;
using UnityEngine;

namespace CakeDog
{
    [Serializable]
    public class SignInfo
    {
        public string id;
        public string text;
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

        public static SignInfo Get(string levelName, int index)
        {
            if (file == null) file = DataLoader.Load<SignFile>("signs") ?? new SignFile();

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
