using System;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Points per item and per defeated enemy (course requirement), from Resources/Data/score.json.
    /// The defaults below are used for any value the file leaves out.
    ///
    /// The score only goes up: it is kept in <see cref="GameState.score"/>, outside the campfire
    /// snapshot, so a retry never takes points away, and enemies or pickups that come back after a
    /// rest or a retry give their points again. Crumbs dropped by defeated enemies give no extra points
    /// (the kill already did); crumbs lying in the level do.
    /// </summary>
    [Serializable]
    public class ScoreTable
    {
        public int crumb = 10;
        public int medicine = 50;
        public int goldenCherry = 500;

        public int soldierSnail = 100;
        public int mercenaryBee = 100;
        public int bitterBeetle = 150;
        public int ratGuard = 200;
        public int gummyBear = 1000;
        public int smallBear = 200;
        public int kingCheddar = 3000;

        static ScoreTable loaded;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => loaded = null;

        public static ScoreTable Get()
        {
            if (loaded == null) loaded = DataLoader.Load<ScoreTable>("score") ?? new ScoreTable();
            return loaded;
        }

        /// <summary>
        /// Adds <paramref name="points"/> to the score and floats a small "+N" up from
        /// <paramref name="worldPosition"/>. Does nothing for 0 or less.
        /// </summary>
        public static void Award(int points, Vector2 worldPosition)
        {
            GameState state = GameState.Instance;
            if (points <= 0 || state == null) return;
            state.AddScore(points);
            HUD.ScorePopup(worldPosition, points);
        }
    }
}
