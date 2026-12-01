using System.IO;
using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>Small helpers shared by the setup tools.</summary>
    public static class EditorUtil
    {
        /// <summary>Creates an asset folder (and its parents) if it does not exist.</summary>
        public static void EnsureFolder(string assetPath)
        {
            assetPath = assetPath.Replace('\\', '/').TrimEnd('/');
            if (AssetDatabase.IsValidFolder(assetPath)) return;

            string parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            string folderName = Path.GetFileName(assetPath);
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, folderName);
        }

        /// <summary>
        /// Puts an empty .gitkeep file in a folder that has no files yet, so an empty folder
        /// survives in version control. Unity ignores files whose names start with a dot.
        /// </summary>
        public static void KeepFolder(string assetPath)
        {
            EnsureFolder(assetPath);
            string fullPath = Path.GetFullPath(assetPath);
            if (Directory.GetFiles(fullPath).Length == 0 && Directory.GetDirectories(fullPath).Length == 0)
                File.WriteAllText(Path.Combine(fullPath, ".gitkeep"), string.Empty);
        }

        public static string FullPath(string assetPath) => Path.GetFullPath(assetPath);

        /// <summary>Reads width and height straight from the PNG header (no import needed).</summary>
        public static bool TryReadPngSize(string assetPath, out int width, out int height)
        {
            width = 0;
            height = 0;
            try
            {
                using (FileStream stream = File.OpenRead(FullPath(assetPath)))
                {
                    var header = new byte[24];
                    if (stream.Read(header, 0, 24) < 24) return false;
                    if (header[0] != 0x89 || header[1] != 'P' || header[2] != 'N' || header[3] != 'G') return false;
                    width = (header[16] << 24) | (header[17] << 16) | (header[18] << 8) | header[19];
                    height = (header[20] << 24) | (header[21] << 16) | (header[22] << 8) | header[23];
                    return width > 0 && height > 0;
                }
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
