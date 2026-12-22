using UnityEngine;

namespace MonsterAttackTD
{
    /// <summary>
    /// Loops the theme while the title screen (or New Game screen) is up and fades it out when a game starts.
    /// It lives across scene loads, because starting a game on a new map reloads the scene mid-fade.
    /// The tune is made by the editor tool ThemeComposer. Muting (Sfx.Muted) silences it too.
    /// Browsers keep a page silent until the first click or key press, so on the web it is first heard then.
    /// </summary>
    public class TitleMusic : MonoBehaviour
    {
        const string ClipPath = "Music/TitleTheme";
        const float Volume = 0.55f, FadeInSeconds = 0.6f, FadeOutSeconds = 1.5f;

        static TitleMusic instance;
        AudioSource source;

        public static bool IsPlaying => instance != null && instance.source.isPlaying;

        /// <summary>Called by the title screen; does nothing if the music is already going.</summary>
        public static void Ensure()
        {
            if (instance != null) return;
            instance = new GameObject("Title Music").AddComponent<TitleMusic>();
            DontDestroyOnLoad(instance.gameObject);
        }

        void Awake()
        {
            source = gameObject.AddComponent<AudioSource>();
            source.clip = Resources.Load<AudioClip>(ClipPath);
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
        }

        void Update()
        {
            if (source.clip == null) return;
            var gm = GameManager.Instance;
            bool wanted = gm != null && gm.AtTitle;
            if (wanted && !source.isPlaying) source.Play();
            float seconds = wanted ? FadeInSeconds : FadeOutSeconds;
            // Loading a scene makes one very long frame; cap it so the fade doesn't jump. The cap is loose
            // enough that slow phones still fade in the right time.
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.25f) * Volume / seconds;
            source.volume = Mathf.MoveTowards(source.volume, wanted ? Volume : 0f, step);
            if (!wanted && source.isPlaying && source.volume <= 0f) source.Stop(); // starts from the top next time
        }
    }
}
