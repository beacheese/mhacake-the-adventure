using UnityEngine;

namespace CakeDog
{
    public enum EnemyKind
    {
        SoldierAnt,
        MercenaryBee,
        BitterBeetle
    }

    /// <summary>
    /// Builds an enemy GameObject: sprite, animator, kinematic body, trigger box and its component.
    /// The object comes back <b>inactive</b>, so callers can position it and set fields before its
    /// Awake runs; call SetActive(true) when done. The prefab generator (Milestone 3b) uses the same
    /// method, so spawned and placed enemies are identical.
    /// </summary>
    public static class EnemyFactory
    {
        public static GameObject Build(EnemyKind kind, AssetCatalog catalog)
        {
            string setId;
            Vector2 sizePx;
            switch (kind)
            {
                case EnemyKind.MercenaryBee: setId = "bee"; sizePx = new Vector2(12f, 11f); break;
                case EnemyKind.BitterBeetle: setId = "beetle"; sizePx = new Vector2(14f, 10f); break;
                default: setId = "ant"; sizePx = new Vector2(12f, 9f); break;
            }

            var go = new GameObject(kind.ToString());
            go.SetActive(false);
            int layer = Layers.Enemy;
            if (layer >= 0) go.layer = layer;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = 5;

            SpriteSetEntry set = catalog != null ? catalog.FindSpriteSet(setId) : null;
            if (set != null && set.controller != null)
            {
                var animator = go.AddComponent<Animator>();
                animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                animator.runtimeAnimatorController = set.controller;
            }
            else
            {
                Debug.LogWarning("EnemyFactory: no sprite set '" + setId + "' in the catalog. Run Tools > Cake Dog > Build All.");
                renderer.sprite = SpriteFactory.Box();
            }

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;

            // Characters have a bottom-centre pivot, so the box sits on the feet.
            var box = go.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = sizePx / Tuning.PixelsPerUnit;
            box.offset = new Vector2(0f, box.size.y / 2f);

            switch (kind)
            {
                case EnemyKind.MercenaryBee: go.AddComponent<MercenaryBee>(); break;
                case EnemyKind.BitterBeetle: go.AddComponent<BitterBeetle>(); break;
                default: go.AddComponent<SoldierAnt>(); break;
            }
            return go;
        }

        /// <summary>Builds, places and activates an enemy. <paramref name="feet"/> is where its feet go.</summary>
        public static EnemyBase Spawn(EnemyKind kind, Vector2 feet, string difficultyKey, AssetCatalog catalog, Transform parent)
        {
            GameObject go = Build(kind, catalog);
            go.transform.SetParent(parent, false);
            go.transform.position = feet;

            var enemy = go.GetComponent<EnemyBase>();
            enemy.DifficultyKey = difficultyKey;
            go.SetActive(true);
            return enemy;
        }
    }
}
