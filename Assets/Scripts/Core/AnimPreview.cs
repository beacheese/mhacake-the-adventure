using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace CakeDog
{
    /// <summary>
    /// Test scene behaviour for Milestone 1a. Steps through every generated animation,
    /// and lets you check the managers: the gameplay timer, F3 overlay and scene fade.
    ///
    /// Left/Right (or A/D): previous/next animation     Up/Down (or W/S): previous/next sprite set
    /// Z: toggle 1x / 4x zoom     T: toggle "player has control" (timer)     B: fade out and in
    /// </summary>
    public class AnimPreview : MonoBehaviour
    {
        readonly List<SpriteSetEntry> sets = new List<SpriteSetEntry>();
        readonly List<string> animNames = new List<string>();

        AssetCatalog catalog;
        Animator animator;
        SpriteRenderer spriteRenderer;
        int setIndex;
        int animIndex;
        bool zoomed = true;
        GUIStyle style;
        string status = "";

        void Start()
        {
            GameCamera.Create(new Color(0.86f, 0.93f, 1f));

            var spriteObject = new GameObject("Preview Sprite");
            spriteRenderer = spriteObject.AddComponent<SpriteRenderer>();
            animator = spriteObject.AddComponent<Animator>();
            spriteObject.transform.position = new Vector3(0f, -2f, 0f);
            ApplyZoom();

            catalog = Resources.Load<AssetCatalog>("AssetCatalog");
            if (catalog != null)
            {
                foreach (SpriteSetEntry entry in catalog.spriteSets)
                {
                    if (entry != null && entry.controller != null) sets.Add(entry);
                }
            }

            if (sets.Count == 0)
            {
                status = "No sprite sets found. Run Tools > Cake Dog > Build All.";
                return;
            }

            // Start on Creampup if present.
            int creampup = sets.FindIndex(s => s.id == "creampup");
            setIndex = creampup >= 0 ? creampup : 0;
            SelectSet(setIndex);
        }

        void OnDestroy()
        {
            GameTimer.ControlActive = false;
        }

        void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;

            if (sets.Count > 0)
            {
                if (keyboard.rightArrowKey.wasPressedThisFrame || keyboard.dKey.wasPressedThisFrame) StepAnim(1);
                if (keyboard.leftArrowKey.wasPressedThisFrame || keyboard.aKey.wasPressedThisFrame) StepAnim(-1);
                if (keyboard.upArrowKey.wasPressedThisFrame || keyboard.wKey.wasPressedThisFrame) StepSet(1);
                if (keyboard.downArrowKey.wasPressedThisFrame || keyboard.sKey.wasPressedThisFrame) StepSet(-1);
            }

            if (keyboard.zKey.wasPressedThisFrame)
            {
                zoomed = !zoomed;
                ApplyZoom();
            }

            if (keyboard.tKey.wasPressedThisFrame) GameTimer.ControlActive = !GameTimer.ControlActive;

            if (keyboard.bKey.wasPressedThisFrame && SceneFlow.Instance != null) SceneFlow.Instance.FadeBlink();
        }

        void ApplyZoom()
        {
            spriteRenderer.transform.localScale = Vector3.one * (zoomed ? 4f : 1f);
        }

        void StepSet(int direction)
        {
            setIndex = (setIndex + direction + sets.Count) % sets.Count;
            SelectSet(setIndex);
        }

        void StepAnim(int direction)
        {
            if (animNames.Count == 0) return;
            animIndex = (animIndex + direction + animNames.Count) % animNames.Count;
            PlayCurrent();
        }

        void SelectSet(int index)
        {
            SpriteSetEntry entry = sets[index];
            animator.runtimeAnimatorController = entry.controller;

            animNames.Clear();
            string prefix = entry.id + "_";
            foreach (AnimationClip clip in entry.controller.animationClips)
            {
                string clipName = clip.name.StartsWith(prefix) ? clip.name.Substring(prefix.Length) : clip.name;
                if (!animNames.Contains(clipName)) animNames.Add(clipName);
            }

            animIndex = 0;
            // The sprite renderer sits at the bottom pivot for characters, centre for objects.
            spriteRenderer.transform.position = new Vector3(0f, entry.isObject ? 0f : -2f, 0f);
            PlayCurrent();
        }

        void PlayCurrent()
        {
            if (animNames.Count == 0) return;
            animator.Play(animNames[animIndex], 0, 0f);
        }

        void OnGUI()
        {
            if (style == null)
            {
                style = new GUIStyle(GUI.skin.label) { fontSize = Mathf.Max(12, Screen.height / 38) };
            }

            string title = status;
            if (sets.Count > 0 && animNames.Count > 0)
            {
                title = sets[setIndex].id + " / " + animNames[animIndex]
                        + "   (" + (animIndex + 1) + " of " + animNames.Count + ")";
            }

            string control = GameTimer.ControlActive ? "ON (timer runs)" : "OFF (timer stopped)";
            string help = "Left/Right: animation    Up/Down: sprite set    Z: zoom    T: player control " + control
                          + "    B: fade    F3: debug overlay";

            float y = Screen.height - style.fontSize * 4.2f;
            DrawLabel(new Rect(10f, y, Screen.width - 20f, style.fontSize * 2f), title);
            DrawLabel(new Rect(10f, y + style.fontSize * 1.6f, Screen.width - 20f, style.fontSize * 2f), help);
        }

        void DrawLabel(Rect rect, string text)
        {
            Color previous = GUI.color;
            GUI.color = Color.white;
            GUI.Label(new Rect(rect.x + 2f, rect.y + 2f, rect.width, rect.height), text, style);
            GUI.color = new Color(0.1f, 0.1f, 0.1f, 1f);
            GUI.Label(rect, text, style);
            GUI.color = previous;
        }
    }
}
