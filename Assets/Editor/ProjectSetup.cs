using System.IO;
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

            // 1280x720 is the reference window: 320x180 times four.
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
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
