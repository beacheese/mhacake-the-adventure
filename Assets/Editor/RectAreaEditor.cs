using UnityEditor;
using UnityEditor.IMGUI.Controls;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>Drag handles on the edges of a selected CameraBounds or zone in the Scene view.</summary>
    [CustomEditor(typeof(RectArea), true)]
    public class RectAreaEditor : Editor
    {
        readonly BoxBoundsHandle handle = new BoxBoundsHandle
        {
            axes = PrimitiveBoundsHandle.Axes.X | PrimitiveBoundsHandle.Axes.Y
        };

        void OnSceneGUI()
        {
            var area = (RectArea)target;
            Rect rect = area.Bounds;
            handle.center = rect.center;
            handle.size = rect.size;
            handle.SetColor(area.GizmoColor);

            EditorGUI.BeginChangeCheck();
            handle.DrawHandle();
            if (!EditorGUI.EndChangeCheck()) return;

            Undo.RecordObjects(new Object[] { area, area.transform }, "Resize Area");
            var size = new Vector2(Mathf.Max(1f, handle.size.x), Mathf.Max(1f, handle.size.y));
            area.Bounds = new Rect((Vector2)handle.center - size / 2f, size);
            PrefabUtility.RecordPrefabInstancePropertyModifications(area);
            PrefabUtility.RecordPrefabInstancePropertyModifications(area.transform);
        }
    }
}
