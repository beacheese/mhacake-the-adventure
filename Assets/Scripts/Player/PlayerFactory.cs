using UnityEngine;

namespace CakeDog
{
    /// <summary>Builds Creampup from code: sprite, animator, rigidbody, collider and controller.</summary>
    public static class PlayerFactory
    {
        /// <summary>Creates Creampup standing with his feet at <paramref name="feetPosition"/>.</summary>
        public static PlayerController Create(Vector2 feetPosition, AssetCatalog catalog)
        {
            var go = new GameObject("Creampup");
            go.transform.position = feetPosition;

            int layer = Layers.Player;
            if (layer >= 0) go.layer = layer;
            else Debug.LogWarning("PlayerFactory: layer 'Player' is missing. Run Tools > Cake Dog > Build All.");

            // The picture lives on a child, so it can be lowered onto slopes without moving the body.
            // The animator sits next to the sprite renderer, so the clips' "" path still finds it.
            var visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            if (layer >= 0) visual.layer = layer;

            var spriteRenderer = visual.AddComponent<SpriteRenderer>();
            spriteRenderer.sortingOrder = SortOrder.Characters;

            var animator = visual.AddComponent<Animator>();
            animator.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            SpriteSetEntry set = catalog != null ? catalog.FindSpriteSet("creampup") : null;
            if (set != null) animator.runtimeAnimatorController = set.controller;
            else Debug.LogWarning("PlayerFactory: no Creampup animator in the catalog. Run Tools > Cake Dog > Build All.");

            var body = go.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var collider = go.AddComponent<BoxCollider2D>();
            collider.sharedMaterial = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };

            var controller = go.AddComponent<PlayerController>();
            go.AddComponent<PlayerCombat>().Init(catalog);
            go.AddComponent<PlayerHealth>();
            return controller;
        }
    }
}
