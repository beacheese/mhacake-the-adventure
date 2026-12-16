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
    /// A temporary animation made from another animation's drawn frames, used until the real one is
    /// drawn. The animator generator builds it as the state <see cref="state"/> only while
    /// Assets/ArtSource/&lt;Character&gt;/&lt;replaces&gt;/ does not exist; then the <see cref="replaces"/> state is
    /// left out of the controller. Once that folder appears, the real strip is imported and used and the
    /// stand-in state is removed. Runtime code plays "&lt;anim&gt;_standin" instead of "&lt;anim&gt;" when it exists.
    /// </summary>
    public class StandInSpec
    {
        public string setId;
        /// <summary>The animation this stands in for ("attack_down").</summary>
        public string replaces;
        /// <summary>Animator state and clip name ("attack_down_standin", "rest_standin_loop").</summary>
        public string state;
        /// <summary>The animation whose frames are borrowed ("attack").</summary>
        public string from;
        /// <summary>First and last borrowed frame, 0-based and inclusive; -1 = the strip's last frame.</summary>
        public int firstFrame;
        public int lastFrame = -1;
        public float fps;
        public bool loop;
    }

    /// <summary>
    /// One character or object. The sprite strips are Assets/Art/Sprites/&lt;folder&gt;/&lt;id&gt;_&lt;anim&gt;.png,
    /// each a horizontal strip of square frames (frame width = PNG height, PPU 128). frameSize is the
    /// placeholder frame size; drawn strips from CharacterFrameImporter may use a bigger frame per animation.
    /// </summary>
    public class SpriteSetSpec
    {
        public string id;
        public string folder;
        public int frameSize = 128;

        /// <summary>Placeholders are drawn at this low resolution, then scaled up to frameSize.</summary>
        public int DrawSize => frameSize / ArtCatalog.PlaceholderScale;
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
        public const int PixelsPerUnit = 128;

        /// <summary>Placeholder strips are drawn at 16 (or 32) px per frame and scaled up by this.</summary>
        public const int PlaceholderScale = 8;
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
                id = "creampup", folder = "Creampup", frameSize = 128,
                body = C(107, 62, 38), accent = C(250, 236, 200), topMark = C(214, 40, 60),
                anims = new[]
                {
                    A("idle", 4, 6), A("walk", 4, 10), A("jump", 2, 8, false), A("fall", 2, 8),
                    A("dash", 3, 16, false), A("attack", 6, 30, false), A("attack_down", 4, 16, false),
                    A("shoot", 3, 14, false), A("heal", 4, 8), A("hurt", 2, 10, false),
                    A("die", 5, 8, false), A("climb", 4, 8), A("yay", 4, 8), A("rest", 4, 4),
                }
            },
            new SpriteSetSpec
            {
                id = "mochi", folder = "Mochi", frameSize = 128,
                body = C(240, 200, 215), accent = C(255, 255, 255), topMark = C(250, 220, 90),
                anims = new[] { A("idle", 4, 6), A("run", 4, 10), A("yay", 4, 8) }
            },
            new SpriteSetSpec
            {
                // Drawn frames (ArtSource/Maneki, 768 px canvases -> 192 px): the lucky-cat NPC before the boss door.
                id = "maneki", folder = "MrManeki", frameSize = 192,
                body = C(250, 245, 235), accent = C(200, 50, 50), topMark = C(240, 200, 90),
                anims = new[] { A("idle", 4, 6), A("interact", 12, 12, false) }
            },
            new SpriteSetSpec
            {
                // Drawn frame (ArtSource/Cudding, 512 px -> 128 px): Princess Cudding on the Win screen.
                id = "cudding", folder = "PrincessCudding", frameSize = 128,
                body = C(240, 200, 150), accent = C(255, 255, 255), topMark = C(200, 50, 50),
                anims = new[] { A("idle", 1, 1) }
            },
            new SpriteSetSpec
            {
                id = "scoop", folder = "UncleScoop", frameSize = 256,
                body = C(130, 200, 235), accent = C(255, 250, 240), topMark = C(255, 140, 170),
                anims = new[] { A("idle", 4, 4), A("talk", 4, 8) }
            },
            new SpriteSetSpec
            {
                // Drawn frames (CharacterFrameImporter): walk and die on 512 px canvases, attack on 768 px.
                // SoldierSnail drives the attack frames itself (1-2 wind-up, 3-4 headbutt), so its fps is unused.
                id = "soldiersnail", folder = "SoldierSnail", frameSize = 128,
                body = C(90, 130, 50), accent = C(210, 225, 110),
                anims = new[] { A("walk", 4, 8), A("attack", 4, 8, false), A("die", 11, 12, false) }
            },
            new SpriteSetSpec
            {
                id = "bee", folder = "MercenaryBee", frameSize = 128, shape = PlaceholderShape.Circle,
                body = C(245, 200, 40), accent = C(40, 30, 20),
                anims = new[] { A("fly", 4, 12), A("telegraph", 2, 8), A("swoop", 2, 12), A("die", 6, 12, false) }
            },
            new SpriteSetSpec
            {
                id = "beetle", folder = "BitterBeetle", frameSize = 128,
                body = C(70, 45, 30), accent = C(200, 150, 90),
                anims = new[] { A("idle", 2, 4), A("telegraph", 3, 8), A("shoot", 3, 12, false), A("die", 3, 8, false) }
            },
            new SpriteSetSpec
            {
                id = "ratguard", folder = "RatGuard", frameSize = 128,
                body = C(130, 130, 145), accent = C(235, 205, 140),
                anims = new[]
                {
                    A("walk", 3, 8), A("telegraph", 2, 6), A("lunge", 2, 12, false),
                    A("block", 8, 16, false), A("die", 8, 12, false),
                }
            },
            new SpriteSetSpec
            {
                id = "gummy", folder = "GummyBear", frameSize = 256,
                body = C(235, 60, 70), accent = C(255, 190, 190),
                anims = new[]
                {
                    A("idle", 4, 6), A("telegraph", 3, 8), A("slam", 4, 12, false), A("charge", 4, 12),
                    A("split", 3, 8, false), A("hurt", 2, 10, false), A("die", 4, 8, false),
                }
            },
            new SpriteSetSpec
            {
                id = "cheddar", folder = "KingCheddar", frameSize = 256,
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

            // --- Objects (projectiles, effects). Pickups and the campfire use the real art in Art/Items and Art/Objects. ---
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
                    A("dust", 4, 12, false),
                    A("spark", 3, 14, false), A("glint", 3, 12, false),
                }
            },
        };

        /// <summary>
        /// Stand-ins until the art is drawn (see <see cref="StandInSpec"/>). Runtime rules in PlayerController:
        /// "attack_down_standin" is drawn rotated 45° down toward the facing side; a "&lt;state&gt;_loop" state is
        /// played after "&lt;state&gt;" has run once.
        /// </summary>
        public static readonly StandInSpec[] StandIns =
        {
            // Pogo: the punch's reach and follow-through (frames 3-6), fast, tilted down at runtime.
            new StandInSpec { setId = "creampup", replaces = "attack_down", state = "attack_down_standin", from = "attack", firstFrame = 2, lastFrame = 5, fps = 16f, loop = false },
            // Rest: the whole drink once when he sits, then frames 4-5 slowly until he gets up.
            new StandInSpec { setId = "creampup", replaces = "rest", state = "rest_standin", from = "heal", firstFrame = 0, lastFrame = -1, fps = 8f, loop = false },
            new StandInSpec { setId = "creampup", replaces = "rest", state = "rest_standin_loop", from = "heal", firstFrame = 3, lastFrame = 4, fps = 2f, loop = true },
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
