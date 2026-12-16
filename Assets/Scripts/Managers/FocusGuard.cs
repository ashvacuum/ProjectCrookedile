#if !(UNITY_STANDALONE_WIN || UNITY_STANDALONE_LINUX || UNITY_STANDALONE_OSX || STEAMWORKS_WIN || STEAMWORKS_LIN_OSX)
#define DISABLESTEAMWORKS
#endif

using Crookedile.Core;
using Crookedile.Gameplay;
using Crookedile.Utilities;
using UnityEngine;
using UnityEngine.InputSystem;
#if !DISABLESTEAMWORKS
using Steamworks;
#endif

namespace Crookedile.Managers
{
    /// <summary>
    /// While the game is not in front (the window lost focus, or the Steam overlay / Steam Deck menu is up) no
    /// input reaches it and it draws at a low frame rate to save battery. Coming back restores the devices and
    /// the player's Graphics settings. Sound pauses too unless the player turned that off
    /// (<see cref="GameSettings.PauseSoundInBackground"/>). The editor's own Game-view focus rules are left alone:
    /// only the Steam overlay applies there.
    /// </summary>
    [Debuggable("Focus")]
    public sealed class FocusGuard : MonoBehaviour
    {
        [Tooltip("Frames per second while the game is in the background.")]
        [SerializeField, Min(1)]
        private int _backgroundFrameRate = 10; // ponytail: code-added component, so this default is the value; expose in Settings if players ask

        private bool _windowAway;
        private bool _overlayAway;
        private bool _away;

#if !DISABLESTEAMWORKS
        private Callback<GameOverlayActivated_t> _overlay;

        private void Start()
        {
            // SteamManager.RunCallbacks dispatches this; it is created after Steam initialised (Bootstrap order).
            if (SteamManager.Initialized)
                _overlay = Callback<GameOverlayActivated_t>.Create(e =>
                {
                    _overlayAway = e.m_bActive != 0;
                    Apply();
                });
        }
#endif

        private void OnApplicationFocus(bool focused)
        {
            if (Application.isEditor)
                return;
            _windowAway = !focused;
            Apply();
        }

        private void Apply()
        {
            bool away = _windowAway || _overlayAway;
            if (away == _away)
                return;
            _away = away;

            foreach (var device in InputSystem.devices)
            {
                if (away)
                {
                    InputSystem.ResetDevice(device); // releases anything held, so nothing stays pressed
                    InputSystem.DisableDevice(device);
                }
                else
                    InputSystem.EnableDevice(device);
            }

            AudioListener.pause = away && GameSettings.PauseSoundInBackground;
            if (away)
            {
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = _backgroundFrameRate;
            }
            else
                GameSettings.ApplyGraphics();

            GameLogger.LogInfo<FocusGuard>(away ? "In the background: input off, frame rate lowered." : "Back in front.");
        }
    }
}
