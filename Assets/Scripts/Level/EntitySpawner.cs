using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>Turns the entity characters of a level map into game objects.</summary>
    public static class EntitySpawner
    {
        public class Result
        {
            public readonly List<Campfire> campfires = new List<Campfire>();
        }

        public static Result Spawn(LevelLoader.Result level, string levelName, string difficultyKey, AssetCatalog catalog)
        {
            var result = new Result();
            var parent = new GameObject("Entities").transform;
            parent.SetParent(level.root.transform, false);

            GameState state = GameState.Instance;

            // Campfires are named in order of appearance from the left, so sort them first.
            var fireSpawns = new List<LevelLoader.Spawn>();
            foreach (LevelLoader.Spawn spawn in level.spawns)
            {
                if (spawn.symbol == 'C') fireSpawns.Add(spawn);
            }
            fireSpawns.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : b.y.CompareTo(a.y));
            for (int i = 0; i < fireSpawns.Count; i++)
            {
                LevelLoader.Spawn spawn = fireSpawns[i];
                CampfireInfo info = CampfireDirectory.Get(levelName, i);
                result.campfires.Add(Campfire.Spawn(TileCenter(spawn), info, catalog, parent));
            }

            foreach (LevelLoader.Spawn spawn in level.spawns)
            {
                string id = spawn.Id(levelName);
                switch (spawn.symbol)
                {
                    case 'a':
                        EnemyFactory.Spawn(EnemyKind.SoldierAnt, FeetOf(spawn), difficultyKey, catalog, parent);
                        break;
                    case 'b':
                        // Bees hover around the middle of their tile.
                        EnemyFactory.Spawn(EnemyKind.MercenaryBee, FeetOf(spawn) + new Vector2(0f, 0.3f), difficultyKey, catalog, parent);
                        break;
                    case 't':
                        EnemyFactory.Spawn(EnemyKind.BitterBeetle, FeetOf(spawn), difficultyKey, catalog, parent);
                        break;
                    case 'd':
                    case 'z':
                        TrainingDummy.Spawn(spawn.symbol == 'z', FeetOf(spawn), parent);
                        break;
                    case '$':
                        SpawnPickup(PickupKind.Crumb, id, spawn, state, catalog, parent);
                        break;
                    case '*':
                        SpawnPickup(PickupKind.GoldenCherry, id, spawn, state, catalog, parent);
                        break;
                    case 'm':
                        SpawnPickup(PickupKind.Medicine, id, spawn, state, catalog, parent);
                        break;
                }
            }

            return result;
        }

        static void SpawnPickup(PickupKind kind, string id, LevelLoader.Spawn spawn, GameState state,
                                AssetCatalog catalog, Transform parent)
        {
            if (state != null && state.IsCollected(id)) return; // collected before the last rest
            Pickup.Spawn(kind, id, TileCenter(spawn), catalog, parent);
        }

        static Vector2 TileCenter(LevelLoader.Spawn spawn) => new Vector2(spawn.x + 0.5f, spawn.y + 0.5f);

        static Vector2 FeetOf(LevelLoader.Spawn spawn) => new Vector2(spawn.x + 0.5f, spawn.y);
    }
}
