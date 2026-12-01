using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace CakeDog
{
    /// <summary>
    /// Every scene change goes through here. It fades to black on a persistent overlay canvas,
    /// loads the scene, then fades back in. It also tells the single Cutscene scene which
    /// cutscene to play and where to go afterwards.
    /// </summary>
    public class SceneFlow : MonoBehaviour
    {
        public const string CutsceneScene = "Cutscene";

        public static SceneFlow Instance { get; private set; }

        /// <summary>True while a fade or scene load is running.</summary>
        public static bool IsTransitioning { get; private set; }

        /// <summary>Data file id (Resources/Data/cutscenes/&lt;id&gt;.json) the Cutscene scene should play.</summary>
        public string PendingCutscene { get; private set; }

        /// <summary>Scene to load when the pending cutscene ends.</summary>
        public string SceneAfterCutscene { get; private set; }

        [SerializeField] float fadeSeconds = 0.4f;

        Image fadeImage;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => IsTransitioning = false;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            BuildOverlay();
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        void BuildOverlay()
        {
            var root = new GameObject("TransitionOverlay");
            root.transform.SetParent(transform, false);
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 32000;

            var imageObject = new GameObject("Fade");
            imageObject.transform.SetParent(root.transform, false);
            var rect = imageObject.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            fadeImage = imageObject.AddComponent<Image>();
            fadeImage.color = new Color(0f, 0f, 0f, 0f);
            fadeImage.raycastTarget = false;
            fadeImage.enabled = false;
        }

        /// <summary>Fades out, loads <paramref name="sceneName"/>, then fades in.</summary>
        public void LoadScene(string sceneName, Action onLoaded = null)
        {
            if (IsTransitioning) return;
            if (!Application.CanStreamedLevelBeLoaded(sceneName))
            {
                Debug.LogError("SceneFlow: scene '" + sceneName + "' is not in Build Settings. Run Tools > Cake Dog > Build All.");
                return;
            }
            StartCoroutine(LoadRoutine(sceneName, onLoaded));
        }

        /// <summary>Plays a cutscene in the Cutscene scene, then continues to <paramref name="sceneAfter"/>.</summary>
        public void PlayCutscene(string cutsceneId, string sceneAfter)
        {
            PendingCutscene = cutsceneId;
            SceneAfterCutscene = sceneAfter;
            LoadScene(CutsceneScene);
        }

        /// <summary>Fades to black and back without loading anything. Used by the preview scene.</summary>
        public Coroutine FadeBlink()
        {
            return IsTransitioning ? null : StartCoroutine(BlinkRoutine());
        }

        /// <summary>Fades the overlay to <paramref name="targetAlpha"/> (0 = clear, 1 = black).</summary>
        public IEnumerator FadeRoutine(float targetAlpha)
        {
            float start = fadeImage.color.a;
            fadeImage.enabled = true;
            float t = 0f;
            while (t < fadeSeconds)
            {
                t += Time.unscaledDeltaTime;
                SetAlpha(Mathf.Lerp(start, targetAlpha, Mathf.Clamp01(t / fadeSeconds)));
                yield return null;
            }
            SetAlpha(targetAlpha);
            fadeImage.enabled = targetAlpha > 0.001f;
        }

        IEnumerator LoadRoutine(string sceneName, Action onLoaded)
        {
            IsTransitioning = true;
            yield return FadeRoutine(1f);

            AsyncOperation operation = SceneManager.LoadSceneAsync(sceneName);
            while (!operation.isDone) yield return null;

            onLoaded?.Invoke();
            yield return null;
            yield return FadeRoutine(0f);
            IsTransitioning = false;
        }

        IEnumerator BlinkRoutine()
        {
            IsTransitioning = true;
            yield return FadeRoutine(1f);
            yield return new WaitForSecondsRealtime(0.3f);
            yield return FadeRoutine(0f);
            IsTransitioning = false;
        }

        void SetAlpha(float alpha)
        {
            Color c = fadeImage.color;
            c.a = alpha;
            fadeImage.color = c;
        }
    }
}
