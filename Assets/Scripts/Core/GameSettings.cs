using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Player options (Options screen: Audio and Video), kept in settings.json in
    /// Application.persistentDataPath. Separate from the game save, so New Game never resets them.
    /// Loaded and applied by <see cref="GameBootstrap"/> before the first scene.
    /// First launch: full screen (borderless) at the monitor's native resolution, volumes as below.
    /// </summary>
    [Serializable]
    public class GameSettings
    {
        public const string FileName = "settings.json";
        public const int VolumeSteps = 10;

        public int version = 1;

        // Volumes 0..1, changed in steps of 1/VolumeSteps on the Options screen.
        public float master = 1f;
        public float music = 0.7f;
        public float sfx = 1f;
        public float ambient = 0.7f;

        /// <summary>True = full screen (borderless window), false = windowed.</summary>
        public bool fullScreen = true;
        /// <summary>0 = the monitor's native resolution (first launch).</summary>
        public int width;
        public int height;

        public static GameSettings Current { get; private set; }

        static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        /// <summary>Reads settings.json (defaults if it's missing or broken) and applies everything.</summary>
        public static void LoadAndApply()
        {
            Current = Read() ?? new GameSettings();
            Current.Sanitize();
            Current.ApplyAudio();
            Current.ApplyDisplay();
        }

        static GameSettings Read()
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                return JsonUtility.FromJson<GameSettings>(File.ReadAllText(FilePath));
            }
            catch (Exception exception)
            {
                Debug.LogWarning("GameSettings: could not read " + FilePath + " (" + exception.Message + "); using defaults.");
                return null;
            }
        }

        void Sanitize()
        {
            master = Snap(master);
            music = Snap(music);
            sfx = Snap(sfx);
            ambient = Snap(ambient);
            if (width <= 0 || height <= 0)
            {
                Vector2Int native = NativeResolution();
                width = native.x;
                height = native.y;
            }
        }

        static float Snap(float volume) => Mathf.Round(Mathf.Clamp01(volume) * VolumeSteps) / VolumeSteps;

        /// <summary>Writes settings.json (temporary file first, then replace).</summary>
        public void Save()
        {
            try
            {
                string temp = FilePath + ".tmp";
                File.WriteAllText(temp, JsonUtility.ToJson(this, true));
                if (File.Exists(FilePath)) File.Delete(FilePath);
                File.Move(temp, FilePath);
            }
            catch (Exception exception)
            {
                Debug.LogWarning("GameSettings: could not save " + FilePath + ": " + exception.Message);
            }
        }

        /// <summary>Pushes the four volumes into the AudioManager (heard at once).</summary>
        public void ApplyAudio()
        {
            AudioManager audio = AudioManager.Instance;
            if (audio == null) return;
            audio.masterVolume = master;
            audio.musicVolume = music;
            audio.sfxVolume = sfx;
            audio.ambientVolume = ambient;
        }

        /// <summary>Sets the window mode and size. Does nothing in the editor (the Game view decides there).</summary>
        public void ApplyDisplay()
        {
            if (Application.isEditor) return;
            Screen.SetResolution(width, height, fullScreen ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed);
        }

        /// <summary>The main monitor's own resolution.</summary>
        public static Vector2Int NativeResolution()
        {
            Display main = Display.main;
            if (main != null && main.systemWidth > 0 && main.systemHeight > 0)
                return new Vector2Int(main.systemWidth, main.systemHeight);
            Resolution current = Screen.currentResolution;
            return new Vector2Int(Mathf.Max(640, current.width), Mathf.Max(360, current.height));
        }

        static readonly Vector2Int[] FallbackSizes =
        {
            new Vector2Int(1280, 720), new Vector2Int(1600, 900), new Vector2Int(1920, 1080), new Vector2Int(2560, 1440)
        };

        /// <summary>
        /// The resolutions offered on the Video tab, smallest first: the monitor's 16:9 sizes (no larger
        /// than the monitor), plus its native size, plus the current setting so it can always be shown.
        /// </summary>
        public List<Vector2Int> ResolutionChoices()
        {
            Vector2Int native = NativeResolution();
            var sizes = new List<Vector2Int>();

            foreach (Resolution resolution in Screen.resolutions)
            {
                var size = new Vector2Int(resolution.width, resolution.height);
                if (IsWide(size) && Fits(size, native) && !sizes.Contains(size)) sizes.Add(size);
            }
            if (sizes.Count == 0)
            {
                foreach (Vector2Int size in FallbackSizes)
                {
                    if (Fits(size, native)) sizes.Add(size);
                }
            }
            if (!sizes.Contains(native)) sizes.Add(native);

            var current = new Vector2Int(width, height);
            if (!sizes.Contains(current)) sizes.Add(current);

            sizes.Sort((a, b) => a.x != b.x ? a.x.CompareTo(b.x) : a.y.CompareTo(b.y));
            return sizes;
        }

        static bool IsWide(Vector2Int size) => size.y > 0 && Mathf.Abs((float)size.x / size.y - 16f / 9f) < 0.02f;

        static bool Fits(Vector2Int size, Vector2Int native) => size.x <= native.x && size.y <= native.y;
    }
}
