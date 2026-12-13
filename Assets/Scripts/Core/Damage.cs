using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    public enum HitKind
    {
        Punch,
        Pogo,
        Bark,
        Bomb,
        Meteor
    }

    /// <summary>What a hit carries. <see cref="origin"/> is where it came from (for knockback and shield side checks).</summary>
    public struct HitInfo
    {
        public int damage;
        public HitKind kind;
        public Vector2 origin;
        public Vector2 direction;
    }

    public enum HitResult
    {
        /// <summary>Not hittable right now (dead, invulnerable).</summary>
        Ignored,
        Hit,
        /// <summary>Stopped by a shield: no damage, no sugar.</summary>
        Blocked
    }

    /// <summary>Anything Creampup's punches, shots and bombs can hit. Enemies, bosses and the training dummy implement it.</summary>
    public interface IDamageable
    {
        HitResult ReceiveHit(HitInfo hit);
    }

    /// <summary>Something that comes back when Creampup rests at a campfire (regular enemies, the dummy).</summary>
    public interface IRespawnable
    {
        void Respawn();

        /// <summary>True if this thing stops Creampup from resting when it is near or aggroed.</summary>
        bool BlocksRest { get; }

        bool IsAlive { get; }

        bool IsAggroed { get; }

        Vector2 Position { get; }
    }

    /// <summary>Every living regular enemy registers here, so campfires can respawn them and block resting.</summary>
    public static class EnemyRegistry
    {
        static readonly List<IRespawnable> all = new List<IRespawnable>();

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => all.Clear();

        public static void Register(IRespawnable enemy)
        {
            if (!all.Contains(enemy)) all.Add(enemy);
        }

        public static void Unregister(IRespawnable enemy) => all.Remove(enemy);

        public static void RespawnAll()
        {
            for (int i = all.Count - 1; i >= 0; i--) all[i].Respawn();
        }

        /// <summary>True if a living enemy that blocks resting is aggroed, or within <paramref name="radius"/> world units.</summary>
        public static bool AnyBlockingRest(Vector2 from, float radius)
        {
            foreach (IRespawnable enemy in all)
            {
                if (!enemy.BlocksRest || !enemy.IsAlive) continue;
                if (enemy.IsAggroed || Vector2.Distance(from, enemy.Position) <= radius) return true;
            }
            return false;
        }

        /// <summary>Number of living enemies that are aggroed (the fight-music layer starts at two).</summary>
        public static int AggroedCount()
        {
            int count = 0;
            foreach (IRespawnable enemy in all)
            {
                if (enemy.IsAlive && enemy.IsAggroed) count++;
            }
            return count;
        }
    }
}
