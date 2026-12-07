using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Small visual effects built in code (spec §2a):
    /// <see cref="Sparkle"/> plays the one-shot fx_sparkle_strip; <see cref="Burst"/> throws a handful of
    /// tinted particles using the white fx_sparkle sprite.
    /// </summary>
    public static class Fx
    {
        static Material spriteMaterial;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => spriteMaterial = null;

        /// <summary>The pipeline's default sprite material, taken from a throwaway SpriteRenderer.</summary>
        static Material SpriteMaterial
        {
            get
            {
                if (spriteMaterial != null) return spriteMaterial;
                var probe = new GameObject("SpriteMaterialProbe");
                spriteMaterial = probe.AddComponent<SpriteRenderer>().sharedMaterial;
                Object.Destroy(probe);
                return spriteMaterial;
            }
        }

        /// <summary>A one-shot sparkle (12 fps) at a world position.</summary>
        public static void Sparkle(Vector2 position, float scale = 1f)
        {
            AssetCatalog catalog = AssetCatalog.Load();
            Sprite[] frames = catalog != null ? catalog.FindFrames("fx_sparkle_strip") : null;
            if (frames == null || frames.Length == 0) return;

            var go = new GameObject("Sparkle");
            go.transform.position = position;
            go.transform.localScale = new Vector3(scale, scale, 1f);
            var renderer = go.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = SortOrder.Fx;
            go.AddComponent<SpriteStripPlayer>().Play(frames, 12f, false, () => Object.Destroy(go));
        }

        /// <summary>A burst of <paramref name="count"/> sparkle particles tinted <paramref name="color"/>.</summary>
        public static void Burst(Vector2 position, Color color, int count = 10)
        {
            AssetCatalog catalog = AssetCatalog.Load();
            Sprite sparkle = catalog != null ? catalog.FindSprite("fx_sparkle") : null;
            if (sparkle == null) return;

            var go = new GameObject("SparkleBurst");
            go.transform.position = position;
            var particles = go.AddComponent<ParticleSystem>();
            // A new ParticleSystem starts playing at once; stop it before changing its settings.
            particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            ParticleSystem.MainModule main = particles.main;
            main.duration = 0.6f;
            main.loop = false;
            main.playOnAwake = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.4f, 0.75f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.5f, 3.5f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.18f, 0.35f);
            main.startRotation = new ParticleSystem.MinMaxCurve(0f, Mathf.PI * 2f);
            main.startColor = color;
            main.gravityModifier = 0.4f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.stopAction = ParticleSystemStopAction.Destroy;

            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = 0f;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)count) });

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.shapeType = ParticleSystemShapeType.Circle;
            shape.radius = 0.25f;

            ParticleSystem.ColorOverLifetimeModule fade = particles.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.6f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            ParticleSystem.TextureSheetAnimationModule sheet = particles.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Sprites;
            if (sheet.spriteCount > 0) sheet.SetSprite(0, sparkle);
            else sheet.AddSprite(sparkle);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.sharedMaterial = SpriteMaterial;
            renderer.sortingOrder = SortOrder.Fx;

            particles.Play();
        }
    }
}
