using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI
{
    /// <summary>
    /// Covers every scene change like an old cartoon: an iris closes to black on the screen's centre, the dark backdrop
    /// with "Loading", a progress bar and a tip comes up while the scene loads (<see cref="SceneLoader"/> waits on
    /// <see cref="Cover"/> before swapping), then the iris opens on the new scene from <see cref="OpenFrom"/>. Built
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

        [Tooltip("Seconds the iris takes to close onto the focus point, and again to open on the new scene.")]
        [SerializeField, Min(0f)]
        private float _circleSeconds = 0.65f;

        /// <summary>
        /// Screen point the next reveal's iris opens from, such as the player's face; set by the new scene before it
        /// is revealed. Used once, then cleared; null opens from the screen's centre.
        /// </summary>
        public static Vector2? OpenFrom { get; set; }

        private static LoadingScreen _instance;

        /// <summary>Seconds the iris takes to close, so a scene leaving can time its own moves to it.</summary>
        public static float CloseSeconds => _instance != null ? _instance._circleSeconds : 0f;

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
        private CanvasGroup _circleGroup;
        private Image _fill;
        private RectTransform _overlay;
        private RectTransform _iris;
        private TMP_Text _tip;
        private float _shownAt;
        private static Sprite _holeSprite;

        /// <summary>Builds the screen under <paramref name="parent"/> and hooks it into the scene loader.</summary>
        public static LoadingScreen Create(Transform parent)
        {
            var go = new GameObject("[Loading Screen]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            go.transform.SetParent(parent, false);
            var screen = go.AddComponent<LoadingScreen>();
            _instance = screen;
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

            BuildCircleTransition(transform);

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

        // The iris closes onto the screen's centre (the scene leaving brings its focus there), then the loading screen comes up from under the black.
        private async UniTask Cover()
        {
            _fill.fillAmount = 0f;
            _tip.text = _tips.Length > 0 ? _tips[Random.Range(0, _tips.Length)] : "";
            _group.blocksRaycasts = true; // nothing underneath takes a click mid-load
            _shownAt = Time.unscaledTime;
            await Iris(Vector2.zero, OpenSize(Vector2.zero), 0f, Ease.InQuad);
            _group.alpha = 1f;
            await FadeIris(0f);
        }

        // The black comes back over the loading screen, then the iris opens on the new scene from OpenFrom.
        private async UniTask Uncover()
        {
            _fill.fillAmount = 1f;
            float wait = _minSeconds - (Time.unscaledTime - _shownAt);
            if (wait > 0f)
                await UniTask.Delay(System.TimeSpan.FromSeconds(wait), ignoreTimeScale: true);
            Vector2 centre = Vector2.zero;
            if (OpenFrom.HasValue)
                RectTransformUtility.ScreenPointToLocalPointInRectangle(_overlay, OpenFrom.Value, null, out centre);
            OpenFrom = null;
            _iris.anchoredPosition = centre;
            _iris.sizeDelta = Vector2.zero;
            await FadeIris(1f);
            _group.alpha = 0f;
            await Iris(centre, 0f, OpenSize(centre), Ease.OutQuad);
            _circleGroup.alpha = 0f;
            _circleGroup.blocksRaycasts = false;
            _group.blocksRaycasts = false;
        }

        private async UniTask Iris(Vector2 centre, float from, float to, Ease ease)
        {
            _circleGroup.alpha = 1f;
            _circleGroup.blocksRaycasts = true;
            _iris.anchoredPosition = centre;
            _iris.sizeDelta = Vector2.one * from;
            _iris.DOKill();
            if (_circleSeconds <= 0f)
            {
                _iris.sizeDelta = Vector2.one * to;
                return;
            }
            await _iris.DOSizeDelta(Vector2.one * to, _circleSeconds).SetEase(ease).SetUpdate(true).SetLink(gameObject).AsyncWaitForCompletion();
        }

        private async UniTask FadeIris(float alpha)
        {
            _circleGroup.blocksRaycasts = true;
            DOTween.Kill(_circleGroup);
            if (_fadeSeconds <= 0f)
                _circleGroup.alpha = alpha;
            else
                await _circleGroup.DOFade(alpha, _fadeSeconds).SetUpdate(true).SetTarget(_circleGroup).SetLink(gameObject).AsyncWaitForCompletion();
        }

        // The iris diameter that clears the whole screen from this centre.
        private float OpenSize(Vector2 centre)
        {
            Rect r = _overlay.rect;
            float x = Mathf.Max(Mathf.Abs(r.xMin - centre.x), Mathf.Abs(r.xMax - centre.x));
            float y = Mathf.Max(Mathf.Abs(r.yMin - centre.y), Mathf.Abs(r.yMax - centre.y));
            return 2f * Mathf.Sqrt(x * x + y * y) + 8f;
        }

        // An iris: a square with a round hole, and four black panels round it so the rest of the screen stays black at
        // any hole size.
        private void BuildCircleTransition(Transform parent)
        {
            var overlay = new GameObject("[Iris Transition]", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(CanvasGroup));
            overlay.transform.SetParent(parent, false);
            Canvas canvas = overlay.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1001;
            CanvasScaler scaler = overlay.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = 1f;
            _overlay = (RectTransform)overlay.transform;
            _circleGroup = overlay.GetComponent<CanvasGroup>();
            _circleGroup.alpha = 0f;
            _circleGroup.blocksRaycasts = false;

            var black = new Color(0.07f, 0.09f, 0.14f, 1f);
            _iris = Rect("Iris", overlay.transform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
            var hole = _iris.gameObject.AddComponent<Image>();
            hole.sprite = GetHoleSprite();
            hole.color = black;
            hole.raycastTarget = false;
            const float far = 20000f;
            Panel(new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(1f, 0.5f), new Vector2(far, far * 2f));
            Panel(new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(0f, 0.5f), new Vector2(far, far * 2f));
            Panel(new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 0f), new Vector2(0f, far));
            Panel(new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 1f), new Vector2(0f, far));

            void Panel(Vector2 min, Vector2 max, Vector2 pivot, Vector2 size)
            {
                var rect = Rect("Edge", _iris, min, max, Vector2.zero, size);
                rect.pivot = pivot;
                var image = rect.gameObject.AddComponent<Image>();
                image.color = black;
                image.raycastTarget = false;
            }
        }

        // White everywhere but a round hole touching the edges, so the hole's size is the iris rect's size.
        private static Sprite GetHoleSprite()
        {
            if (_holeSprite != null)
                return _holeSprite;
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false);
            var pixels = new Color[size * size];
            Vector2 centre = new Vector2((size - 1) * 0.5f, (size - 1) * 0.5f);
            float radius = size * 0.5f - 1f;
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float alpha = Mathf.Clamp01(Vector2.Distance(new Vector2(x, y), centre) - radius + 1f);
                    pixels[y * size + x] = new Color(1f, 1f, 1f, alpha);
                }
            texture.SetPixels(pixels);
            texture.wrapMode = TextureWrapMode.Clamp;
            texture.Apply();
            _holeSprite = Sprite.Create(texture, new Rect(0, 0, size, size), Vector2.one * 0.5f, size);
            return _holeSprite;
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
