using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>
    /// Removes what the old "Preview Test Room" menu left behind. That tool (since removed) built the
    /// test room under a hidden, never-saved "Preview" object; deleting the tool also deleted the code
    /// that cleared it, so a preview built before the change lived on in the editor session: it is in
    /// no scene file, survives Play and scene loads, and showed a second (frozen) camera, Creampup and
    /// pickups. This runs after every script reload and before entering Play mode.
    /// </summary>
    [InitializeOnLoad]
    static class StrayPreviewCleanup
    {
        const string RootName = "Preview";

        static StrayPreviewCleanup()
        {
            EditorApplication.delayCall += () => RemoveStrays("after a script reload");
            EditorApplication.playModeStateChanged += state =>
            {
                if (state == PlayModeStateChange.ExitingEditMode) RemoveStrays("before Play");
            };
        }

        static void RemoveStrays(string when)
        {
            int removed = 0;
            foreach (GameObject go in Resources.FindObjectsOfTypeAll<GameObject>())
            {
                if (go == null || go.transform.parent != null || go.name != RootName) continue;
                if (EditorUtility.IsPersistent(go)) continue;                     // an asset, not a scene object
                if ((go.hideFlags & HideFlags.DontSaveInEditor) == 0) continue;   // a real, saved object named "Preview"
                Object.DestroyImmediate(go);
                removed++;
            }
            if (removed > 0)
                Debug.Log("StrayPreviewCleanup: removed " + removed + " leftover test room preview(s) " + when + ".");
        }
    }
}
