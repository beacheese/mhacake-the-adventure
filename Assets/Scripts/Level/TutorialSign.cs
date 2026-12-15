using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// A wooden tutorial sign (spec §6). When Creampup stands next to it, its text shows in a box near
    /// the bottom of the screen. The board art has no text on it (OBJECTS.md); the text is set per
    /// instance in the Inspector, or by the spawner from signs.json.
    /// The root sits at the sign's feet.
    /// </summary>
    public class TutorialSign : MonoBehaviour
    {
        [SerializeField] string signId = "";
        [SerializeField, TextArea(2, 5)] string text = "";

        [Tooltip("Creampup reads the sign within this many tiles of its centre.")]
        [SerializeField] float readRange = 1.2f;

        public string Id => signId;
        public string Text => text;

        void Awake()
        {
            // Placed by hand with only its id typed in: the text comes from signs.json.
            if (string.IsNullOrEmpty(text))
            {
                SignInfo info = SignDirectory.FindById(signId);
                if (info != null) text = info.text;
            }
        }

        /// <summary>Sets id and text before the first frame (used when spawned from a level map).</summary>
        public void Init(SignInfo info)
        {
            signId = info.id;
            text = info.text;
        }

        void Update()
        {
            PlayerController player = PlayerController.Current;
            if (player == null || string.IsNullOrEmpty(text)) return;

            Vector2 offset = player.FeetPosition - (Vector2)transform.position;
            if (Mathf.Abs(offset.x) <= readRange && Mathf.Abs(offset.y) <= 1.5f)
                HUD.Sign(text);
        }
    }
}
