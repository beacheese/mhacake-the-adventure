using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.PackageManager;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>Player settings, the project folders and TextMeshPro essentials.</summary>
    public static class ProjectSetup
    {
        public const string GameTitle = "MhaCake The Adventure";

        public static void Run()
        {
            // Product Name is the window title in a build.
            PlayerSettings.productName = GameTitle;

            // First launch: full screen (borderless) at the monitor's native resolution. The Options screen
            // (GameSettings, settings.json) can switch to a window; 1280x720 is the window size it starts from.
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.resizableWindow = true;

            EditorUtil.EnsureFolder("Assets/Art/Sprites");
            EditorUtil.EnsureFolder("Assets/Art/Animations");
            EditorUtil.EnsureFolder("Assets/Resources/Data");
            EditorUtil.EnsureFolder("Assets/Prefabs");
            EditorUtil.KeepFolder("Assets/Art/Tiles");
            EditorUtil.KeepFolder("Assets/Art/UI");
            EditorUtil.KeepFolder("Assets/Art/Panels");
            EditorUtil.KeepFolder("Assets/Audio/Ambient");
            EditorUtil.KeepFolder("Assets/Audio/Music");
            EditorUtil.KeepFolder("Assets/Audio/SFX");

            ImportTextMeshProEssentials();
            Debug.Log("ProjectSetup: product name, window size and folders are set.");
        }

        /// <summary>
        /// Fonts imported from older packages (the TextMeshPro essentials include one) have a .meta
        /// written at an old importer version, which makes Unity warn on every import. Re-saving
        /// the metadata upgrades it. Only fonts below the supported version are touched, so
        /// running this again does nothing.
        /// </summary>
        public static void FixLegacyFontMetas()
        {
            var oldFonts = new List<string>();
            foreach (string guid in AssetDatabase.FindAssets("t:Font", new[] { "Assets" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                string metaPath = path + ".meta";
                if (!File.Exists(metaPath)) continue;

                Match match = Regex.Match(File.ReadAllText(metaPath), @"TrueTypeFontImporter:\s*\r?\n\s*serializedVersion:\s*(\d+)");
                if (match.Success && int.Parse(match.Groups[1].Value) < 4) oldFonts.Add(path);
            }

            if (oldFonts.Count == 0) return;

            AssetDatabase.ForceReserializeAssets(oldFonts, ForceReserializeAssetsOptions.ReserializeMetadata);
            Debug.Log("ProjectSetup: upgraded the importer metadata of " + oldFonts.Count + " font(s).");
        }

        static void ImportTextMeshProEssentials()
        {
            if (AssetDatabase.IsValidFolder("Assets/TextMesh Pro")) return;

            var package = UnityEditor.PackageManager.PackageInfo.FindForPackageName("com.unity.ugui");
            if (package == null)
            {
                Debug.LogWarning("ProjectSetup: com.unity.ugui not found; import TMP Essentials from Window > TextMeshPro.");
                return;
            }

            string unityPackage = Path.Combine(package.resolvedPath, "Package Resources", "TMP Essential Resources.unitypackage");
            if (!File.Exists(unityPackage))
            {
                Debug.LogWarning("ProjectSetup: TMP Essential Resources.unitypackage not found at " + unityPackage);
                return;
            }

            UnityEditor.AssetPackage.Package.Import(unityPackage, false);
            Debug.Log("ProjectSetup: importing TextMeshPro essential resources.");
        }
    }
}
