using System.Collections.Generic;
using UnityEngine;

namespace CakeDog
{
    /// <summary>
    /// Singleton for all sound: one looping ambient source, two music sources for crossfades,
    /// and a small pool of SFX sources. Clips are found by file name through the AssetCatalog;
    /// a missing clip is skipped silently.
    ///
    /// Naming convention for files in Assets/Audio (the file name is the key):
    ///   ambient_menu, ambient_meadow (Dessert Forest), ambient_town, ambient_cave, ambient_approach,
    ///   ambient_castle_hall, ambient_boss
    ///   music_menu, music_level1, music_level2, music_level3, music_fight, music_boss, music_win, music_defeat
    ///   sfx names such as punch, jump, hurt (see the spec section 11 hook list)
    /// </summary>
    public class AudioManager : MonoBehaviour
    {
        public const string FightTrack = "music_fight";
        public const string BossTrack = "music_boss";

        public static AudioManager Instance { get; private set; }

        [Range(0f, 1f)] public float masterVolume = 1f;
        [Range(0f, 1f)] public float sfxVolume = 1f;
        [Range(0f, 1f)] public float musicVolume = 0.7f;
        [Range(0f, 1f)] public float ambientVolume = 0.7f;

        [SerializeField] int sfxPoolSize = 8;

        AssetCatalog catalog;
        AudioSource ambientSource;
        readonly AudioSource[] musicSources = new AudioSource[2];
        readonly float[] musicTargets = new float[2];
        readonly string[] musicNames = new string[2];
        readonly List<AudioSource> sfxPool = new List<AudioSource>();
        int sfxNext;
        int activeMusic = -1;

        string desiredAmbient;
        string baseMusic;
        bool baseMusicLoops = true;
        bool fightMode;
        bool bossMode;
        float ambientFade = 1f;
        float musicFade = 1f;

        void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(this);
                return;
            }
            Instance = this;
            catalog = Resources.Load<AssetCatalog>("AssetCatalog");
            if (catalog == null)
                Debug.LogWarning("AudioManager: no AssetCatalog found. Run Tools > Cake Dog > Build All. Audio stays silent.");

            ambientSource = CreateSource("Ambient", true);
            for (int i = 0; i < musicSources.Length; i++)
                musicSources[i] = CreateSource("Music" + i, true);
            for (int i = 0; i < sfxPoolSize; i++)
                sfxPool.Add(CreateSource("Sfx" + i, false));
        }

        void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        AudioSource CreateSource(string sourceName, bool loop)
        {
            var child = new GameObject(sourceName);
            child.transform.SetParent(transform, false);
            var source = child.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.loop = loop;
            source.spatialBlend = 0f;
            return source;
        }

        AudioClip GetClip(string clipName) => catalog != null ? catalog.FindAudio(clipName) : null;

        // --- SFX ---

        /// <summary>Plays a one-shot sound effect by file name.</summary>
        public void PlaySfx(string clipName, float volume = 1f, float pitchVariance = 0f)
        {
            AudioClip clip = GetClip(clipName);
            if (clip == null || sfxPool.Count == 0) return;

            AudioSource source = sfxPool[sfxNext];
            sfxNext = (sfxNext + 1) % sfxPool.Count;
            source.pitch = pitchVariance > 0f ? 1f + Random.Range(-pitchVariance, pitchVariance) : 1f;
            source.PlayOneShot(clip, volume * sfxVolume * masterVolume);
        }

        // --- Ambient ---

        /// <summary>Crossfades the looping ambient bed. Pass null or an empty name to stop it.</summary>
        public void SetAmbient(string clipName, float fadeSeconds = 1f)
        {
            desiredAmbient = clipName;
            ambientFade = Mathf.Max(0.01f, fadeSeconds);
        }

        // --- Music ---

        /// <summary>Sets the normal level or menu music. Fight and boss music, when active, still win.</summary>
        public void PlayMusic(string clipName, float fadeSeconds = 1f, bool loop = true)
        {
            baseMusic = clipName;
            baseMusicLoops = loop;
            musicFade = Mathf.Max(0.01f, fadeSeconds);
            ApplyMusic();
        }

        /// <summary>Crossfades to the fight layer while true (arena locked or 2+ enemies aggroed).</summary>
        public void SetFightMode(bool on)
        {
            if (fightMode == on) return;
            fightMode = on;
            ApplyMusic();
        }

        /// <summary>Switches to the boss theme while true.</summary>
        public void SetBossMusic(bool on)
        {
            if (bossMode == on) return;
            bossMode = on;
            ApplyMusic();
        }

        string ResolveMusicName()
        {
            if (bossMode && GetClip(BossTrack) != null) return BossTrack;
            if ((fightMode || bossMode) && GetClip(FightTrack) != null) return FightTrack;
            return baseMusic;
        }

        void ApplyMusic()
        {
            string target = ResolveMusicName();
            AudioClip clip = GetClip(target);

            if (activeMusic >= 0 && musicNames[activeMusic] == target && clip != null) return;

            if (activeMusic >= 0) musicTargets[activeMusic] = 0f;
            if (clip == null)
            {
                activeMusic = -1;
                return;
            }

            int next = activeMusic == 0 ? 1 : 0;
            AudioSource source = musicSources[next];
            source.Stop();
            source.clip = clip;
            source.loop = target == baseMusic ? baseMusicLoops : true;
            source.volume = 0f;
            source.Play();
            musicNames[next] = target;
            musicTargets[next] = 1f;
            activeMusic = next;
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            UpdateAmbient(dt);

            for (int i = 0; i < musicSources.Length; i++)
            {
                AudioSource source = musicSources[i];
                if (!source.isPlaying) continue;

                float wanted = musicTargets[i] * musicVolume * masterVolume;
                source.volume = Mathf.MoveTowards(source.volume, wanted, dt / musicFade);
                if (musicTargets[i] <= 0f && source.volume <= 0.0001f)
                {
                    source.Stop();
                    musicNames[i] = null;
                }
            }
        }

        void UpdateAmbient(float dt)
        {
            AudioClip wanted = GetClip(desiredAmbient);
            if (ambientSource.clip != wanted)
            {
                // Fade the old bed out first, then swap.
                if (ambientSource.isPlaying && ambientSource.volume > 0.0001f)
                {
                    ambientSource.volume = Mathf.MoveTowards(ambientSource.volume, 0f, dt / ambientFade);
                    return;
                }
                ambientSource.Stop();
                ambientSource.clip = wanted;
                if (wanted != null)
                {
                    ambientSource.volume = 0f;
                    ambientSource.Play();
                }
            }

            if (wanted != null)
            {
                float target = ambientVolume * masterVolume;
                ambientSource.volume = Mathf.MoveTowards(ambientSource.volume, target, dt / ambientFade);
            }
        }
    }
}
