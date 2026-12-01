using UnityEngine;

namespace CakeDog.EditorTools
{
    public enum PlaceholderShape
    {
        Blob,
        Circle,
        Diamond
    }

    /// <summary>One animation strip: frame count, speed and whether it loops.</summary>
    public class AnimSpec
    {
        public string name;
        public int frames;
        public float fps;
        public bool loop;
    }

    /// <summary>
    /// One character or object. The sprite strips are Assets/Art/Sprites/&lt;folder&gt;/&lt;id&gt;_&lt;anim&gt;.png,
    /// each a horizontal strip of square frames (frame width = PNG height = frameSize).
    /// </summary>
    public class SpriteSetSpec
    {
        public string id;
        public string folder;
        public int frameSize = 16;
        public bool isObject;
        public PlaceholderShape shape = PlaceholderShape.Blob;
        public Color32 body;
        public Color32 accent;
        public Color32? topMark;
        public AnimSpec[] anims;
    }

    /// <summary>
    /// The single list of every sprite set the game expects. The placeholder generator draws
    /// from it, and the animator generator reads fps and looping from it. To add real art for a
    /// listed animation, drop a PNG of the same name and frame layout over the placeholder and
    /// re-run Tools > Cake Dog > Build All.
    /// </summary>
    public static class ArtCatalog
    {
        public const string SpritesRoot = "Assets/Art/Sprites";
        public const string AnimationsRoot = "Assets/Art/Animations";
        public const int PixelsPerUnit = 16;
        public const float DefaultFps = 8f;

        static AnimSpec A(string name, int frames, float fps, bool loop = true)
        {
            return new AnimSpec { name = name, frames = frames, fps = fps, loop = loop };
        }

        static Color32 C(int r, int g, int b) => new Color32((byte)r, (byte)g, (byte)b, 255);

        public static readonly SpriteSetSpec[] Sets =
        {
            // --- Characters ---
            new SpriteSetSpec
            {
                id = "brownie", folder = "Brownie", frameSize = 16,
                body = C(107, 62, 38), accent = C(250, 236, 200), topMark = C(214, 40, 60),
                anims = new[]
                {
                    A("idle", 4, 6), A("walk", 4, 10), A("jump", 2, 8, false), A("fall", 2, 8),
                    A("dash", 3, 16, false), A("attack", 4, 16, false), A("attack_down", 4, 16, false),
                    A("shoot", 3, 14, false), A("heal", 4, 8), A("hurt", 2, 10, false),
                    A("die", 5, 8, false), A("climb", 4, 8), A("yay", 4, 8), A("rest", 4, 4),
                }
            },
            new SpriteSetSpec
            {
                id = "mochi", folder = "Mochi", frameSize = 16,
                body = C(240, 200, 215), accent = C(255, 255, 255), topMark = C(250, 220, 90),
                anims = new[] { A("idle", 4, 6), A("run", 4, 10), A("yay", 4, 8) }
            },
            new SpriteSetSpec
            {
                id = "scoop", folder = "UncleScoop", frameSize = 32,
                body = C(130, 200, 235), accent = C(255, 250, 240), topMark = C(255, 140, 170),
                anims = new[] { A("idle", 4, 4), A("talk", 4, 8) }
            },
            new SpriteSetSpec
            {
                id = "ant", folder = "SoldierAnt", frameSize = 16,
                body = C(150, 45, 30), accent = C(255, 210, 90),
                anims = new[] { A("walk", 4, 8), A("hurt", 2, 10, false), A("die", 3, 8, false) }
            },
            new SpriteSetSpec
            {
                id = "bee", folder = "MercenaryBee", frameSize = 16, shape = PlaceholderShape.Circle,
                body = C(245, 200, 40), accent = C(40, 30, 20),
                anims = new[] { A("fly", 4, 12), A("telegraph", 2, 8), A("swoop", 3, 12), A("die", 3, 8, false) }
            },
            new SpriteSetSpec
            {
                id = "beetle", folder = "BitterBeetle", frameSize = 16,
                body = C(70, 45, 30), accent = C(200, 150, 90),
                anims = new[] { A("idle", 2, 4), A("telegraph", 3, 8), A("shoot", 3, 12, false), A("die", 3, 8, false) }
            },
            new SpriteSetSpec
            {
                id = "ratguard", folder = "RatGuard", frameSize = 16,
                body = C(130, 130, 145), accent = C(235, 205, 140),
                anims = new[]
                {
                    A("walk", 4, 8), A("telegraph", 3, 8), A("lunge", 3, 14, false),
                    A("block", 2, 8), A("die", 3, 8, false),
                }
            },
            new SpriteSetSpec
            {
                id = "gummy", folder = "GummyBear", frameSize = 32,
                body = C(235, 60, 70), accent = C(255, 190, 190),
                anims = new[]
                {
                    A("idle", 4, 6), A("telegraph", 3, 8), A("slam", 4, 12, false), A("charge", 4, 12),
                    A("split", 3, 8, false), A("hurt", 2, 10, false), A("die", 4, 8, false),
                }
            },
            new SpriteSetSpec
            {
                id = "cheddar", folder = "KingCheddar", frameSize = 32,
                body = C(150, 140, 160), accent = C(255, 215, 90), topMark = C(255, 215, 90),
                anims = new[]
                {
                    A("idle", 4, 6), A("walk", 4, 8), A("lunge_telegraph", 3, 8), A("lunge", 3, 14, false),
                    A("flurry_telegraph", 3, 8), A("flurry", 4, 14, false), A("leap", 3, 10, false),
                    A("slam", 3, 12, false), A("dizzy", 4, 6), A("throw_telegraph", 3, 8),
                    A("throw", 3, 12, false), A("retreat", 3, 10, false), A("toss", 4, 8, false),
                    A("roar", 4, 8), A("die", 5, 8, false),
                }
            },

            // --- Objects (pickups, projectiles, effects) ---
            new SpriteSetSpec
            {
                id = "crumb", folder = "Objects", isObject = true, shape = PlaceholderShape.Circle,
                body = C(220, 170, 100), accent = C(255, 235, 190), anims = new[] { A("idle", 4, 8) }
            },
            new SpriteSetSpec
            {
                id = "cherry", folder = "Objects", isObject = true, shape = PlaceholderShape.Circle,
                body = C(245, 195, 40), accent = C(255, 245, 160), anims = new[] { A("idle", 4, 8) }
            },
            new SpriteSetSpec
            {
                id = "medicine", folder = "Objects", isObject = true,
                body = C(120, 205, 130), accent = C(255, 255, 255), anims = new[] { A("idle", 4, 8) }
            },
            new SpriteSetSpec
            {
                id = "campfire", folder = "Objects", isObject = true,
                body = C(255, 200, 120), accent = C(255, 120, 40), anims = new[] { A("unlit", 1, 1), A("lit", 4, 8) }
            },
            new SpriteSetSpec
            {
                id = "bark", folder = "Objects", isObject = true, shape = PlaceholderShape.Diamond,
                body = C(250, 250, 255), accent = C(140, 200, 255), anims = new[] { A("fly", 3, 12) }
            },
            new SpriteSetSpec
            {
                id = "bean", folder = "Objects", isObject = true, shape = PlaceholderShape.Circle,
                body = C(80, 50, 30), accent = C(190, 140, 90), anims = new[] { A("fly", 2, 8) }
            },
            new SpriteSetSpec
            {
                id = "wheel", folder = "Objects", isObject = true, shape = PlaceholderShape.Circle,
                body = C(250, 210, 60), accent = C(255, 245, 160), anims = new[] { A("roll", 4, 12) }
            },
            new SpriteSetSpec
            {
                id = "chunk", folder = "Objects", isObject = true, shape = PlaceholderShape.Diamond,
                body = C(250, 220, 80), accent = C(255, 245, 160), anims = new[] { A("fly", 2, 8) }
            },
            new SpriteSetSpec
            {
                id = "shockwave", folder = "Objects", isObject = true, shape = PlaceholderShape.Diamond,
                body = C(255, 255, 255), accent = C(255, 120, 120), anims = new[] { A("move", 3, 12) }
            },
            new SpriteSetSpec
            {
                id = "bomb", folder = "Objects", isObject = true, shape = PlaceholderShape.Circle,
                body = C(170, 90, 200), accent = C(240, 190, 255),
                anims = new[] { A("fly", 2, 8), A("burst", 3, 12, false) }
            },
            new SpriteSetSpec
            {
                id = "meteor", folder = "Objects", isObject = true, shape = PlaceholderShape.Circle,
                body = C(230, 90, 160), accent = C(255, 200, 230),
                anims = new[] { A("fall", 2, 8), A("hit", 4, 12, false) }
            },
            new SpriteSetSpec
            {
                id = "fx", folder = "Objects", isObject = true, shape = PlaceholderShape.Diamond,
                body = C(255, 255, 200), accent = C(255, 200, 80),
                anims = new[]
                {
                    A("sparkle", 4, 10, false), A("dust", 4, 12, false),
                    A("spark", 3, 14, false), A("glint", 3, 12, false),
                }
            },
        };

        public static SpriteSetSpec FindSet(string id)
        {
            foreach (SpriteSetSpec set in Sets)
            {
                if (set.id == id) return set;
            }
            return null;
        }

        /// <summary>Returns the spec for an animation, or null for names that only exist as real art.</summary>
        public static AnimSpec FindAnim(string setId, string animName)
        {
            SpriteSetSpec set = FindSet(setId);
            if (set == null) return null;
            foreach (AnimSpec anim in set.anims)
            {
                if (anim.name == animName) return anim;
            }
            return null;
        }
    }
}
