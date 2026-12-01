using UnityEditor;
using UnityEngine;

namespace CakeDog.EditorTools
{
    /// <summary>Creates the physics layers listed in <see cref="Layers.AllNames"/> if they are missing.</summary>
    public static class LayerSetup
    {
        const int FirstUserLayer = 8;

        public static void Run()
        {
            Object[] tagAssets = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset");
            if (tagAssets == null || tagAssets.Length == 0)
            {
                Debug.LogError("LayerSetup: could not open ProjectSettings/TagManager.asset.");
                return;
            }

            var tagManager = new SerializedObject(tagAssets[0]);
            SerializedProperty layers = tagManager.FindProperty("layers");
            int added = 0;

            foreach (string layerName in Layers.AllNames)
            {
                if (LayerExists(layers, layerName)) continue;

                bool placed = false;
                for (int i = FirstUserLayer; i < layers.arraySize; i++)
                {
                    SerializedProperty slot = layers.GetArrayElementAtIndex(i);
                    if (!string.IsNullOrEmpty(slot.stringValue)) continue;
                    slot.stringValue = layerName;
                    placed = true;
                    added++;
                    break;
                }

                if (!placed) Debug.LogError("LayerSetup: no free layer slot for '" + layerName + "'.");
            }

            tagManager.ApplyModifiedProperties();
            Debug.Log("LayerSetup: " + added + " layer(s) added, " + (Layers.AllNames.Length - added) + " already present.");
        }

        static bool LayerExists(SerializedProperty layers, string layerName)
        {
            for (int i = 0; i < layers.arraySize; i++)
            {
                if (layers.GetArrayElementAtIndex(i).stringValue == layerName) return true;
            }
            return false;
        }
    }
}
