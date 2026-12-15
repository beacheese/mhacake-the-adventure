using UnityEngine;

namespace CakeDog
{
    public enum EnemyKind
    {
        SoldierSnail,
        MercenaryBee,
        BitterBeetle,
        RatGuard
    }

    /// <summary>
    /// Builds an enemy GameObject: sprite, animator, kinematic body, trigger box and its component.
    /// The object comes back <b>inactive</b>. The prefab generator saves it as a prefab, and levels
    /// spawn or place those prefabs, so spawned and placed enemies are identical.
    /// </summary>
    public static class EnemyFactory
    {
        /// <summary>The sprite set (animator controller name) of an enemy kind.</summary>
        public static string SpriteSetId(EnemyKind kind)
        {
            switch (kind)
            {
                case EnemyKind.MercenaryBee: return "bee";
                case EnemyKind.BitterBeetle: return "beetle";
                case EnemyKind.RatGuard: return "ratguard";
                default: return "soldiersnail";
            }
        }

        /// <summary>Builds the enemy with the given animator controller (from Art/Animations).</summary>
        public static GameObject Build(EnemyKind kind, RuntimeAnimatorController controller)
        {
            Vector2 sizePx;
            switch (kind)
            {
                case EnemyKind.MercenaryBee: sizePx = new Vector2(12f, 11f); break;
                case EnemyKind.BitterBeetle: sizePx = new Vector2(14f, 10f); break;
                case EnemyKind.RatGuard: sizePx = new Vector2(12f, 12f); break;
                default: sizePx = new Vector2(13.6f, 10.4f); break; // Soldier Snail: 0.85 x 0.65 tiles, its drawn body without the antennae
            }

            var go = new GameObject(kind.ToString());
            go.SetActive(false);
            int layer = Layers.Enemy;
            if (layer >= 0) go.layer = layer;

            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = SortOrder.Characters;

            var animator = go.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            animator.runtimeAnimatorController = controller;
            if (controller == null)
                Debug.LogWarning("EnemyFactory: no animator controller for " + kind + ". Run Tools > Cake Dog > Build All.");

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
                case EnemyKind.RatGuard: go.AddComponent<RatGuard>(); break;
                default: go.AddComponent<SoldierSnail>(); break;
            }
            return go;
        }
    }
}
