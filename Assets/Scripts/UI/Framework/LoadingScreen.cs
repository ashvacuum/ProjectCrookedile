using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI
{
    /// <summary>
    /// Covers every scene change: fades to the dark backdrop with "Loading", a progress bar and a tip, holds while the
    /// scene loads (<see cref="SceneLoader"/> waits on <see cref="Cover"/> before swapping), then fades back out. Built
    /// once in code by <c>Bootstrap</c> on its own overlay canvas above everything, so no scene carries one.
    /// </summary>
    public sealed class LoadingScreen : MonoBehaviour
    {
        [Tooltip("Seconds the cover takes to fade in, and again to fade out.")]
        [SerializeField, Min(0f)]
        private float _fadeSeconds = 0.25f;

        [Tooltip("Shortest time the cover stays up, so a fast load reads as a beat rather than a flicker.")]
        [SerializeField, Min(0f)]
        private float _minSeconds = 0.4f;

        // ponytail: tips live here until there are enough to want a data asset (and localisation).
        [Tooltip("One of these shows under the bar, picked at random per load.")]
        [SerializeField]
        private string[] _tips =
        {
            "Fill the meter to win outright, or hold the win line when Judgment comes.",
            "Hostile enemies push harder, but riling one up draws you a card next turn.",
            "Turning an enemy receptive pays Support. Convert the whole room and the Echo Chamber halves your gains.",
            "Support shields the meter from enemy pushes. It fades at the end of your turn.",
            "Each day has only so many hours. Choosing what to skip is the campaign.",
        };

        private CanvasGroup _group;
        private Image _fill;
        private TMP_Text _tip;
        private float _shownAt;

        /// <summary>Builds the screen under <paramref name="parent"/> and hooks it into the scene loader.</summary>
        public static LoadingScreen Create(Transform parent)
        {
            var go = new GameObject("[Loading Screen]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var screen = go.AddComponent<LoadingScreen>();
            screen.Build();
            return screen;
        }

        private void Build()
        {
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000; // above the hint panel and every scene canvas
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            _group = GetComponent<CanvasGroup>();
            _group.alpha = 0f;
            _group.blocksRaycasts = false;

            var font = Resources.Load<TMP_FontAsset>("Fonts & Materials/LilitaOne SDF");
            var backdrop = Rect("Backdrop", transform, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            backdrop.gameObject.AddComponent<Image>().color = new Color(0.07f, 0.09f, 0.14f, 1f);

            var title = Text("Title", transform, font, "Loading", 64, new Color(0.95f, 0.73f, 0.21f));
            Place(title.rectTransform, new Vector2(0f, 60f), new Vector2(900f, 90f));

            var track = Rect("Bar", transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -20f), new Vector2(560f, 14f));
            track.gameObject.AddComponent<Image>().color = new Color(1f, 1f, 1f, 0.12f);
            var fill = Rect("Fill", track, Vector2.zero, Vector2.one, Vector2.zero, Vector2.zero);
            _fill = fill.gameObject.AddComponent<Image>();
            _fill.color = new Color(0.95f, 0.73f, 0.21f);
            _fill.type = Image.Type.Filled;
            _fill.fillMethod = Image.FillMethod.Horizontal;
            _fill.sprite = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 4, 4), Vector2.one * 0.5f);
            _fill.fillAmount = 0f;

            _tip = Text("Tip", transform, font, "", 30, new Color(0.85f, 0.85f, 0.9f));
            _tip.textWrappingMode = TextWrappingModes.Normal;
            Place(_tip.rectTransform, new Vector2(0f, -110f), new Vector2(1100f, 120f));

            var loader = SceneLoader.Instance;
            if (loader == null)
                return;
            loader.Cover = Cover;
            loader.Uncover = Uncover;
            loader.OnSceneLoadProgress += (_, progress) =>
            {
                if (_fill != null)
                    _fill.fillAmount = Mathf.Max(_fill.fillAmount, progress);
            };
        }

        private async UniTask Cover()
        {
            _fill.fillAmount = 0f;
            _tip.text = _tips.Length > 0 ? _tips[Random.Range(0, _tips.Length)] : "";
            _group.blocksRaycasts = true; // nothing underneath takes a click mid-load
            _shownAt = Time.unscaledTime;
            await Fade(1f);
        }

        private async UniTask Uncover()
        {
            _fill.fillAmount = 1f;
            float wait = _minSeconds - (Time.unscaledTime - _shownAt);
            if (wait > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(wait), ignoreTimeScale: true);
            await Fade(0f);
            _group.blocksRaycasts = false;
        }

        private async UniTask Fade(float alpha)
        {
            DOTween.Kill(_group);
            if (_fadeSeconds <= 0f)
            {
                _group.alpha = alpha;
                return;
            }
            await _group.DOFade(alpha, _fadeSeconds).SetUpdate(true).SetTarget(_group).SetLink(gameObject).AsyncWaitForCompletion();
        }

        private static RectTransform Rect(string name, Transform parent, Vector2 anchorMin, Vector2 anchorMax, Vector2 position, Vector2 size)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
            return rect;
        }

        private static TMP_Text Text(string name, Transform parent, TMP_FontAsset font, string text, float size, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(TextMeshProUGUI));
            go.transform.SetParent(parent, false);
            var t = go.GetComponent<TextMeshProUGUI>();
            if (font != null)
                t.font = font;
            t.text = text;
            t.fontSize = size;
            t.color = color;
            t.alignment = TextAlignmentOptions.Center;
            t.raycastTarget = false;
            return t;
        }

        private static void Place(RectTransform rect, Vector2 position, Vector2 size)
        {
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = size;
        }
    }
}
