using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Where Creampup appears when a level starts (its position is his feet). In the editor it shows
    /// Creampup standing there (an "EditorOnly" child sprite) plus an orange box and label in the Scene
    /// view. When Play starts, that picture is deleted before anything is drawn, so the only Creampup in
    /// the game is the real one LevelBootstrap creates. (EditorOnly objects are also left out of builds.)
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public class PlayerStart : MonoBehaviour
    {
        void Awake()
        {
            foreach (SpriteRenderer picture in GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (picture.gameObject == gameObject) continue;
                picture.enabled = false;
                Destroy(picture.gameObject);
            }
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.6f, 0.2f, 0.9f);
            Gizmos.DrawWireCube(transform.position + new Vector3(0f, 0.5f, 0f), new Vector3(0.8f, 1f, 0f));
#if UNITY_EDITOR
            UnityEditor.Handles.Label(transform.position + new Vector3(-0.4f, 1.4f, 0f), "Creampup start");
#endif
        }
    }
}
