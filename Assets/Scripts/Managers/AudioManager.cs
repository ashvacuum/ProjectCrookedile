using System.Threading;
using Crookedile.Core;
using Crookedile.Data.Audio;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;

namespace Crookedile.Managers
{
    [Debuggable("Audio", LogLevel.Warning)]
    public class AudioManager : Singleton<AudioManager>
    {
        [Header("Audio Sources")]
        [SerializeField]
        private AudioSource _musicSource;

        [SerializeField]
        private AudioSource _sfxSource;

        [Header("Settings")]
        [SerializeField]
        private float _masterVolume = 1f;

        [SerializeField]
        private float _musicVolume = 1f;

        [SerializeField]
        private float _sfxVolume = 1f;

        [Header("Sound Library")]
        [Tooltip(
            "ScriptableObject database of named clips. Use 'Refresh Database' on the asset to auto-populate."
        )]
        [SerializeField]
        private SoundLibrary _soundLibrary;

        protected override void OnAwake()
        {
            if (_musicSource == null)
            {
                _musicSource = gameObject.AddComponent<AudioSource>();
                _musicSource.loop = true;
                _musicSource.playOnAwake = false;
            }

            if (_sfxSource == null)
            {
                _sfxSource = gameObject.AddComponent<AudioSource>();
                _sfxSource.playOnAwake = false;
            }

            // The player's saved volumes replace the inspector defaults.
            _masterVolume = Gameplay.GameSettings.MasterVolume;
            _musicVolume = Gameplay.GameSettings.MusicVolume;
            _sfxVolume = Gameplay.GameSettings.SfxVolume;

            ApplyVolume();
        }

        public void PlayMusic(AudioClip clip, bool loop = true, float fadeDuration = 0f)
        {
            if (clip == null)
            {
                GameLogger.LogWarning("Audio", "Trying to play null music clip");
                return;
            }

            if (fadeDuration > 0f)
            {
                CrossfadeTo(clip, loop, fadeDuration).Forget();
            }
            else
            {
                _musicSource.clip = clip;
                _musicSource.loop = loop;
                _musicSource.Play();
            }

            GameLogger.LogInfo("Audio", $"Playing music: {clip.name}");
        }

        /// <summary>
        /// Cancellation source for the active music fade. Each new fade cancels the previous
        /// one so overlapping PlayMusic calls can't fight over the volume.
        /// </summary>
        private CancellationTokenSource _musicFadeCts;

        private CancellationToken NextMusicFadeToken()
        {
            _musicFadeCts?.Cancel();
            _musicFadeCts?.Dispose();
            _musicFadeCts = CancellationTokenSource.CreateLinkedTokenSource(
                this.GetCancellationTokenOnDestroy()
            );
            return _musicFadeCts.Token;
        }

        private async UniTaskVoid CrossfadeTo(AudioClip clip, bool loop, float fadeDuration)
        {
            var ct = NextMusicFadeToken();
            await FadeMusicVolume(_musicSource.volume, 0f, fadeDuration / 2f, ct);
            _musicSource.clip = clip;
            _musicSource.loop = loop;
            _musicSource.Play();
            await FadeMusicVolume(0f, _musicVolume * _masterVolume, fadeDuration / 2f, ct);
        }

        private async UniTask FadeMusicVolume(
            float from,
            float to,
            float duration,
            CancellationToken ct
        )
        {
            float elapsed = 0f;
            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                _musicSource.volume = Mathf.Lerp(from, to, elapsed / duration);
                await UniTask.Yield(ct);
            }
            _musicSource.volume = to;
        }

        /// <param name="pitch">Pitch multiplier (1 = normal speed). Applies to the shared _sfxSource before the one-shot.</param>
        public void PlaySfxOneShot(AudioClip clip, float volumeScale = 1f, float pitch = 1f)
        {
            if (clip == null)
                return;
            _sfxSource.pitch = pitch;
            _sfxSource.PlayOneShot(clip, _sfxVolume * _masterVolume * volumeScale);
        }

        /// <summary>
        /// Plays a clip from the SoundLibrary. Tries GUID first, then ClipName as fallback.
        /// Used by VFXAnimatedImage AnimationEvents where either format may be supplied.
        /// </summary>
        public void PlaySound(string value)
        {
            if (string.IsNullOrEmpty(value))
                return;
            if (_soundLibrary == null)
            {
                GameLogger.LogWarning(
                    "Audio",
                    "PlaySound: no SoundLibrary assigned on AudioManager."
                );
                return;
            }
            var data = _soundLibrary.GetByIDOrName(value);
            if (data == null)
            {
                GameLogger.LogWarning(
                    "Audio",
                    $"PlaySound: '{value}' not found in SoundLibrary by ID or name."
                );
                return;
            }
            PlaySfxOneShot(data.Clip, data.Volume, data.Pitch);
        }

        public void SetMasterVolume(float volume)
        {
            _masterVolume = Mathf.Clamp01(volume);
            ApplyVolume();
        }

        public void SetMusicVolume(float volume)
        {
            _musicVolume = Mathf.Clamp01(volume);
            ApplyVolume();
        }

        public void SetSfxVolume(float volume)
        {
            _sfxVolume = Mathf.Clamp01(volume);
            ApplyVolume();
        }

        private void ApplyVolume()
        {
            if (_musicSource != null)
            {
                _musicSource.volume = _musicVolume * _masterVolume;
            }
        }
    }
}
