using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Builds Assets/Resources/AssetCatalog.asset: every audio clip under Assets/Audio (found by
    /// file name) and every generated animator controller (found by character id).
    /// </summary>
    public static class CatalogGenerator
    {
        const string CatalogPath = "Assets/Resources/AssetCatalog.asset";
        const string FlashShaderPath = "Assets/Shaders/SpriteFlash.shader";

        public static void Run()
        {
            EditorUtil.EnsureFolder("Assets/Resources");

            var catalog = AssetDatabase.LoadAssetAtPath<AssetCatalog>(CatalogPath);
            if (catalog == null)
            {
                catalog = ScriptableObject.CreateInstance<AssetCatalog>();
                AssetDatabase.CreateAsset(catalog, CatalogPath);
            }

            catalog.audio.Clear();
            if (AssetDatabase.IsValidFolder("Assets/Audio"))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:AudioClip", new[] { "Assets/Audio" }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string clipName = Path.GetFileNameWithoutExtension(path);
                    if (catalog.audio.Any(e => e.name == clipName))
                    {
                        Debug.LogWarning("CatalogGenerator: two audio files are named '" + clipName + "'. The first one wins.");
                        continue;
                    }

                    catalog.audio.Add(new AudioEntry
                    {
                        name = clipName,
                        category = Path.GetFileName(Path.GetDirectoryName(path)),
                        clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path),
                    });
                }
            }
            catalog.audio = catalog.audio.OrderBy(e => e.name).ToList();

            catalog.spriteSets.Clear();
            if (AssetDatabase.IsValidFolder(ArtCatalog.AnimationsRoot))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:AnimatorController", new[] { ArtCatalog.AnimationsRoot }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    string folder = Path.GetFileName(Path.GetDirectoryName(path));
                    catalog.spriteSets.Add(new SpriteSetEntry
                    {
                        id = Path.GetFileNameWithoutExtension(path),
                        folder = folder,
                        isObject = folder == "Objects",
                        controller = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path),
                    });
                }
            }
            catalog.spriteSets = catalog.spriteSets.OrderBy(e => e.isObject).ThenBy(e => e.id).ToList();

            catalog.tiles.Clear();
            if (AssetDatabase.IsValidFolder(TileGenerator.TilesRoot))
            {
                foreach (string guid in AssetDatabase.FindAssets("t:TileBase", new[] { TileGenerator.TilesRoot }))
                {
                    string path = AssetDatabase.GUIDToAssetPath(guid);
                    catalog.tiles.Add(new TileEntry
                    {
                        name = Path.GetFileNameWithoutExtension(path),
                        tile = AssetDatabase.LoadAssetAtPath<UnityEngine.Tilemaps.TileBase>(path),
                    });
                }
            }
            catalog.tiles = catalog.tiles.OrderBy(e => e.name).ToList();

            catalog.flashShader = AssetDatabase.LoadAssetAtPath<Shader>(FlashShaderPath);
            if (catalog.flashShader == null)
                Debug.LogWarning("CatalogGenerator: " + FlashShaderPath + " is missing; enemies will not flash when hit.");

            EditorUtility.SetDirty(catalog);
            AssetDatabase.SaveAssets();
            Debug.Log("CatalogGenerator: " + catalog.audio.Count + " audio clip(s), " + catalog.spriteSets.Count + " sprite set(s) and " + catalog.tiles.Count + " tile(s) in the catalog.");
        }
    }
}
