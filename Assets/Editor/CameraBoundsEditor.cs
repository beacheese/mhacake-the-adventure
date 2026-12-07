using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>Drag handles on the edges of the selected CameraBounds in the Scene view.</summary>
    [CustomEditor(typeof(CameraBounds))]
    public class CameraBoundsEditor : Editor
    {
        readonly BoxBoundsHandle handle = new BoxBoundsHandle
        {
            axes = PrimitiveBoundsHandle.Axes.X | PrimitiveBoundsHandle.Axes.Y
        };

        void OnSceneGUI()
        {
            var cameraBounds = (CameraBounds)target;
            Rect rect = cameraBounds.Bounds;
            handle.center = rect.center;
            handle.size = rect.size;
            handle.SetColor(new Color(0.3f, 0.8f, 1f, 1f));

            EditorGUI.BeginChangeCheck();
            handle.DrawHandle();
            if (!EditorGUI.EndChangeCheck()) return;

            Undo.RecordObjects(new Object[] { cameraBounds, cameraBounds.transform }, "Resize Camera Bounds");
            var size = new Vector2(Mathf.Max(1f, handle.size.x), Mathf.Max(1f, handle.size.y));
            cameraBounds.Bounds = new Rect((Vector2)handle.center - size / 2f, size);
            PrefabUtility.RecordPrefabInstancePropertyModifications(cameraBounds);
            PrefabUtility.RecordPrefabInstancePropertyModifications(cameraBounds.transform);
        }
    }
}
