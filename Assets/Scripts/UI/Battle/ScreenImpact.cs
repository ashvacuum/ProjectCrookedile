using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The courtroom-drama beat for a big moment: the whole screen shakes, easing off, under a white flash. The shake
    /// shifts the main camera's view, so everything it draws (the battle canvas included) moves together without
    /// touching any panel's own tweens; overlay canvases (popups) stay still. Look only. Created on first use.
    /// </summary>
    public class ScreenImpact : MonoBehaviour
    {
        private static ScreenImpact _instance;

        private Image _flash;
        private float _until;
        private float _seconds;
        private float _pixels;
        private Camera _shaken;

        /// <param name="pixels">Shake strength at the start, in pixels of a 1080-high screen.</param>
        /// <param name="seconds">How long the shake takes to settle.</param>
        /// <param name="flash">Opacity the white flash starts at; 0 = no flash.</param>
        public static void Play(float pixels, float seconds, float flash)
        {
            if (_instance == null)
                _instance = Create();
            _instance.Begin(pixels, seconds, flash);
        }

        private static ScreenImpact Create()
        {
            var go = new GameObject("Screen Impact", typeof(Canvas));
            var canvas = go.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;
            var rect = (RectTransform)new GameObject("Flash", typeof(RectTransform), typeof(Image)).transform;
            rect.SetParent(go.transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            var impact = go.AddComponent<ScreenImpact>();
            impact._flash = rect.GetComponent<Image>();
            impact._flash.raycastTarget = false;
            impact._flash.color = new Color(1f, 1f, 1f, 0f);
            return impact;
        }

        private void Begin(float pixels, float seconds, float flash)
        {
            _pixels = pixels;
            _seconds = Mathf.Max(0.01f, seconds);
            _until = Time.unscaledTime + _seconds;
            if (flash <= 0f)
                return;
            _flash.DOKill();
            _flash.color = new Color(1f, 1f, 1f, flash);
            _flash.DOFade(0f, _seconds * 0.6f).SetEase(Ease.OutQuad).SetUpdate(true).SetLink(gameObject);
        }

        private void LateUpdate()
        {
            float left = _until - Time.unscaledTime;
            if (left <= 0f)
            {
                Settle();
                return;
            }
            var cam = Camera.main;
            if (cam == null)
                return;
            if (_shaken != null && _shaken != cam)
                Settle();
            _shaken = cam;
            // The view matrix, never the projection: under any custom projection a Screen Space - Camera canvas resizes
            // itself by its plane distance (100x here) and one element fills the screen.
            // ponytail: assumes an orthographic main camera; a perspective one needs the view's height at the canvas.
            float unitsPerPixel = 2f * cam.orthographicSize / 1080f;
            Vector2 offset = Random.insideUnitCircle * (_pixels * unitsPerPixel * (left / _seconds));
            cam.ResetWorldToCameraMatrix();
            cam.worldToCameraMatrix = Matrix4x4.Translate(offset) * cam.worldToCameraMatrix;
        }

        private void Settle()
        {
            if (_shaken != null)
                _shaken.ResetWorldToCameraMatrix();
            _shaken = null;
        }

        private void OnDestroy() => Settle();
    }
}
