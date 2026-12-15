using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    public static partial class PrefabGenerator
    {
        /// <summary>Animations, frames per second and looping for King Cheddar (folder names under KingCheddar(_p2)).</summary>
        static readonly (string name, float fps, bool loop)[] CheddarAnims =
        {
            ("idle", 3f, true), ("walk", 6f, true), ("lunge_tell", 1f, false), ("lunge", 10f, false),
            ("air", 1f, true), ("dizzy", 2f, true), ("throw", 1f, false), ("roar", 6f, true),
            ("defeat", 2f, false), ("flurry", 8f, true),
        };

        /// <summary>
        /// Prefabs/Enemies/KingCheddar: the boss with his hand-made frames (Art/Sprites/KingCheddar/KingCheddar
        /// and KingCheddar_p2; 768x448, PPU 128, bottom-centre pivot), HP 100, a 2 x 2.3 tile body box (narrower
        /// than the 6-tile picture, so a dash passes through), placed by 'K' in boss_room.txt.
        /// </summary>
        static void BuildKingCheddar()
        {
            var anims = new System.Collections.Generic.List<BossAnim>();
            foreach ((string name, float fps, bool loop) in CheddarAnims)
            {
                var anim = new BossAnim
                {
                    name = name, fps = fps, loop = loop,
                    phase1 = LoadFrameFolder(ArtSpecs.BossFramesRoot + "/" + name),
                    phase2 = LoadFrameFolder(ArtSpecs.BossFramesRoot + "_p2/" + name),
                };
                if (anim.phase1.Length > 0 || anim.phase2.Length > 0) anims.Add(anim);
            }
            if (!anims.Any(a => a.name == "idle" && a.phase1.Length > 0))
            {
                Skip("KingCheddar", ArtSpecs.BossFramesRoot + "/idle frames");
                return;
            }

            // Already tuned (current tuning version): only refresh the pictures, keep every Inspector value.
            string path = PrefabsRoot + "/Enemies/KingCheddar.prefab";
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            KingCheddar existingBoss = existing != null ? existing.GetComponent<KingCheddar>() : null;
            if (existingBoss != null && existingBoss.tuningVersion >= KingCheddar.TuningVersion)
            {
                GameObject contents = PrefabUtility.LoadPrefabContents(path);
                contents.GetComponent<KingCheddar>().anims = anims.ToArray();
                var picture = contents.GetComponent<SpriteRenderer>();
                if (picture != null) picture.sprite = anims.First(a => a.name == "idle").phase1[0];
                PrefabUtility.SaveAsPrefabAsset(contents, path);
                PrefabUtility.UnloadPrefabContents(contents);
                built++;
                return;
            }

            var root = new GameObject("KingCheddar");
            int layer = Layers.Enemy;
            if (layer >= 0) root.layer = layer;

            var renderer = root.AddComponent<SpriteRenderer>();
            renderer.sortingOrder = SortOrder.Characters;
            renderer.sprite = anims.First(a => a.name == "idle").phase1[0];

            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;

            var box = root.AddComponent<BoxCollider2D>();
            box.isTrigger = true;
            box.size = new Vector2(2.0f, 2.3f);
            box.offset = new Vector2(0f, 1.15f);

            var boss = root.AddComponent<KingCheddar>();
            boss.anims = anims.ToArray();
            boss.tuningVersion = KingCheddar.TuningVersion;
            var so = new SerializedObject(boss);
            so.FindProperty("maxHealth").intValue = 100;
            so.FindProperty("contactDamage").intValue = 1;
            so.FindProperty("crumbDrop").intValue = 0;
            so.FindProperty("difficultyKey").stringValue = "boss";
            so.FindProperty("punchKnockback").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();

            Save(root, "Enemies");
        }

        static Sprite[] LoadFrameFolder(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return new Sprite[0];
            return Directory.GetFiles(EditorUtil.FullPath(folder), "*.png")
                .Select(full => folder + "/" + Path.GetFileName(full))
                .OrderBy(p => p, System.StringComparer.OrdinalIgnoreCase)
                .Select(p => AssetDatabase.LoadAssetAtPath<Sprite>(p))
                .Where(s => s != null)
                .ToArray();
        }
    }
}
