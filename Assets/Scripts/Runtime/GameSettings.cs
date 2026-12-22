using System.Collections.Generic;
using Crookedile.Managers;
using UnityEngine;

namespace Crookedile.Gameplay
{
    /// <summary>
    /// The player's audio and graphics settings. Per-machine, so they live in PlayerPrefs, not the profile save.
    /// Volumes are read by <see cref="AudioManager"/> when it starts and pushed to it on change. Resolution and
    /// window mode are Unity's own <see cref="Screen"/> settings, which the player already remembers between runs.
    /// </summary>
    public static class GameSettings
    {
        private const string MasterKey = "audio.master";
        private const string MusicKey = "audio.music";
        private const string SfxKey = "audio.sfx";
        private const string VSyncKey = "graphics.vsync";
        private const string BackgroundPauseKey = "audio.pause_in_background";
        private const string ShowTipsKey = "game.show_tips";
        private const string FrameRateKey = "graphics.framerate";
        private const string LanguageKey = "game.language";
        private const string IntroSeenKey = "game.intro_seen_by";

        /// <summary>Frame-rate caps the setting cycles through; 0 = unlimited.</summary>
        public static readonly int[] FrameRateCaps = { 30, 60, 120, 144, 0 };

        private const int DefaultFrameRateCap = 60;

        public static float MasterVolume
        {
            get => PlayerPrefs.GetFloat(MasterKey, 1f);
            set => SetVolume(MasterKey, value, a => a.SetMasterVolume(value));
        }

        public static float MusicVolume
        {
            get => PlayerPrefs.GetFloat(MusicKey, 1f);
            set => SetVolume(MusicKey, value, a => a.SetMusicVolume(value));
        }

        public static float SfxVolume
        {
            get => PlayerPrefs.GetFloat(SfxKey, 1f);
            set => SetVolume(SfxKey, value, a => a.SetSfxVolume(value));
        }

        /// <summary>Whether first-time hints show (docs/ftue.md §5). Off hides them without marking them seen.</summary>
        public static bool ShowTips
        {
            get => PlayerPrefs.GetInt(ShowTipsKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(ShowTipsKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        /// <summary>
        /// The language code the player picked, or empty when they never have. Change it through
        /// <see cref="Data.Localization.Loc.SetLanguage"/>, which also loads the text.
        /// </summary>
        public static string Language
        {
            get => PlayerPrefs.GetString(LanguageKey, string.Empty);
            set
            {
                PlayerPrefs.SetString(LanguageKey, value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>The profile that has been through the first-launch screens (language, satire note), by ID.</summary>
        public static string IntroSeenBy
        {
            get => PlayerPrefs.GetString(IntroSeenKey, string.Empty);
            set
            {
                PlayerPrefs.SetString(IntroSeenKey, value);
                PlayerPrefs.Save();
            }
        }

        /// <summary>Whether sound pauses while the game is in the background (window unfocused, Steam overlay up).</summary>
        public static bool PauseSoundInBackground
        {
            get => PlayerPrefs.GetInt(BackgroundPauseKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(BackgroundPauseKey, value ? 1 : 0);
                PlayerPrefs.Save();
            }
        }

        public static bool VSync
        {
            get => PlayerPrefs.GetInt(VSyncKey, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(VSyncKey, value ? 1 : 0);
                PlayerPrefs.Save();
                ApplyGraphics();
            }
        }

        /// <summary>
        /// The frame-rate cap while VSync is off (VSync paces to the monitor instead). 0 = unlimited.
        /// </summary>
        public static int FrameRateCap
        {
            get => PlayerPrefs.GetInt(FrameRateKey, DefaultFrameRateCap);
            set
            {
                PlayerPrefs.SetInt(FrameRateKey, Mathf.Max(0, value));
                PlayerPrefs.Save();
                ApplyGraphics();
            }
        }

        public static bool Fullscreen
        {
            get => Screen.fullScreenMode != FullScreenMode.Windowed;
            set =>
                Screen.SetResolution(
                    Screen.width,
                    Screen.height,
                    value ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed
                );
        }

        /// <summary>The screen's resolutions, one per size (refresh rates folded), smallest first.</summary>
        public static List<Vector2Int> Resolutions()
        {
            var sizes = new List<Vector2Int>();
            foreach (var r in Screen.resolutions)
            {
                var size = new Vector2Int(r.width, r.height);
                if (!sizes.Contains(size))
                    sizes.Add(size);
            }
            return sizes;
        }

        public static Vector2Int Resolution
        {
            get => new Vector2Int(Screen.width, Screen.height);
            set => Screen.SetResolution(value.x, value.y, Screen.fullScreenMode);
        }

        /// <summary>
        /// Puts audio back to full volume (pausing in the background), VSync back on and the frame-rate cap back to 60. Resolution and window
        /// mode are left alone.
        /// </summary>
        public static void ResetAudioAndFrameRate()
        {
            MasterVolume = MusicVolume = SfxVolume = 1f;
            PauseSoundInBackground = true;
            VSync = true;
            FrameRateCap = DefaultFrameRateCap;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        internal static void ApplyGraphics()
        {
            QualitySettings.vSyncCount = VSync ? 1 : 0;
            int cap = FrameRateCap;
            Application.targetFrameRate = VSync || cap <= 0 ? -1 : cap;
        }

        private static void SetVolume(string key, float value, System.Action<AudioManager> apply)
        {
            PlayerPrefs.SetFloat(key, Mathf.Clamp01(value));
            PlayerPrefs.Save();
            var audio = Object.FindFirstObjectByType<AudioManager>();
            if (audio != null)
                apply(audio);
        }
    }
}
