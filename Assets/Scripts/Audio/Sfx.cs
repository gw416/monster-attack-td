using System.Collections.Generic;
using UnityEngine;

namespace MonsterAttackTD
{
    public enum Sound
    {
        ArrowShot, CannonShot, Hit, Explosion, MonsterDie, CityHit,
        Build, Upgrade, Sell, Denied, Click,
        WaveStart, WaveClear, Win, Lose,
        SniperShot, BoulderThrow, MagicCast, FireCast, Zap, Splash, BossWarning
    }

    /// <summary>
    /// Plays the game's sound effects. All sounds are synthesised in code at startup (see SoundSynth),
    /// so there are no audio files yet. To use real sounds later, assign clips in SoundOverrides.
    /// </summary>
    public class Sfx : MonoBehaviour
    {
        const string MutedKey = "MonsterAttackTD.Muted";
        const int Voices = 16;

        static Sfx instance;
        static Dictionary<Sound, AudioClip> clips;

        /// <summary>Optional real clips that replace the synthesised ones, keyed by Sound.</summary>
        public static readonly Dictionary<Sound, AudioClip> SoundOverrides = new Dictionary<Sound, AudioClip>();

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(MutedKey, 0) == 1;
            set
            {
                PlayerPrefs.SetInt(MutedKey, value ? 1 : 0);
                AudioListener.volume = value ? 0f : 1f;
            }
        }

        /// <summary>How many sounds have been played (for tests).</summary>
        public static int PlayCount { get; private set; }

        AudioSource[] sources;
        int nextSource;
        readonly Dictionary<Sound, float> lastPlayed = new Dictionary<Sound, float>();

        // Per-sound volume and the shortest gap between two plays of the same sound,
        // so a row of archers doesn't turn into a wall of noise.
        static readonly Dictionary<Sound, (float volume, float minGap, float pitchJitter)> Settings =
            new Dictionary<Sound, (float, float, float)>
            {
                { Sound.ArrowShot, (0.35f, 0.05f, 0.12f) },
                { Sound.CannonShot, (0.55f, 0.08f, 0.08f) },
                { Sound.Hit, (0.25f, 0.04f, 0.2f) },
                { Sound.Explosion, (0.5f, 0.07f, 0.1f) },
                { Sound.MonsterDie, (0.45f, 0.04f, 0.15f) },
                { Sound.CityHit, (0.7f, 0.15f, 0.05f) },
                { Sound.Build, (0.6f, 0.05f, 0.05f) },
                { Sound.Upgrade, (0.6f, 0.05f, 0f) },
                { Sound.Sell, (0.6f, 0.05f, 0f) },
                { Sound.Denied, (0.5f, 0.15f, 0f) },
                { Sound.Click, (0.4f, 0.03f, 0f) },
                { Sound.WaveStart, (0.6f, 0.3f, 0f) },
                { Sound.WaveClear, (0.6f, 0.3f, 0f) },
                { Sound.Win, (0.7f, 1f, 0f) },
                { Sound.Lose, (0.7f, 1f, 0f) },
                { Sound.SniperShot, (0.55f, 0.05f, 0.05f) },
                { Sound.BoulderThrow, (0.55f, 0.08f, 0.08f) },
                { Sound.MagicCast, (0.4f, 0.05f, 0.1f) },
                { Sound.FireCast, (0.45f, 0.05f, 0.1f) },
                { Sound.Zap, (0.45f, 0.05f, 0.1f) },
                { Sound.Splash, (0.4f, 0.08f, 0.15f) },
                { Sound.BossWarning, (0.85f, 1f, 0f) },
            };

        /// <summary>Creates the player once per scene; called by the GameManager.</summary>
        public static void Ensure()
        {
            if (instance != null) return;
            if (clips == null) clips = SoundSynth.MakeAll();
            instance = new GameObject("Sfx").AddComponent<Sfx>();
            AudioListener.volume = Muted ? 0f : 1f;

            // The scene camera has no listener by default; sound needs one.
            if (Object.FindAnyObjectByType<AudioListener>() == null)
            {
                var cam = Camera.main;
                (cam != null ? cam.gameObject : instance.gameObject).AddComponent<AudioListener>();
            }
        }

        void Awake()
        {
            sources = new AudioSource[Voices];
            for (int i = 0; i < Voices; i++)
            {
                sources[i] = gameObject.AddComponent<AudioSource>();
                sources[i].playOnAwake = false;
                sources[i].spatialBlend = 0f;
            }
        }

        void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        public static void Play(Sound sound)
        {
            if (instance == null) return;
            instance.PlayInternal(sound);
        }

        void PlayInternal(Sound sound)
        {
            var (volume, minGap, jitter) = Settings[sound];
            float now = Time.unscaledTime;
            if (lastPlayed.TryGetValue(sound, out float last) && now - last < minGap) return;
            lastPlayed[sound] = now;

            if (!SoundOverrides.TryGetValue(sound, out var clip) || clip == null) clip = clips[sound];
            var src = sources[nextSource];
            nextSource = (nextSource + 1) % sources.Length;
            src.pitch = 1f + Random.Range(-jitter, jitter);
            src.PlayOneShot(clip, volume);
            PlayCount++;
        }
    }
}
