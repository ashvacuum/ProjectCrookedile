using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI
{
    /// <summary>
    /// Darkens the screen around a set of UI objects and frames each with a pulsing border, so a hint or lesson
    /// shows what it is about. Follows the targets every frame (they may move or shake), measures what they draw
    /// rather than their layout boxes, keeps the frame on screen, and takes no clicks. Fade it through
    /// <see cref="Group"/>. Lives on the overlay canvas of whoever creates it.
    /// </summary>
    public sealed class UISpotlight : MonoBehaviour
    {
        private Color _dimColor = new Color(0f, 0f, 0f, 0.6f);
        private Color _frameColor = new Color(0.95f, 0.73f, 0.21f, 1f);
        private float _padding = 10f;
        private float _thickness = 4f;
        private float _pulse = 1.5f;

        private readonly List<RectTransform> _targets = new List<RectTransform>();
        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform[] _dims;
        private readonly List<Image[]> _frames = new List<Image[]>(); // one border per target, grown on demand

        public CanvasGroup Group { get; private set; }

        /// <summary>Builds the spotlight as the first child of <paramref name="parent"/>, under anything drawn after it.</summary>
        public static UISpotlight Create(Transform parent, Color dim, Color frame, float padding, float thickness, float pulse)
        {
            var go = new GameObject("Spotlight", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.SetAsFirstSibling();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            var spot = go.AddComponent<UISpotlight>();
            spot._dimColor = dim;
            spot._frameColor = frame;
            spot._padding = padding;
            spot._thickness = thickness;
            spot._pulse = pulse;
            spot.Group = go.GetComponent<CanvasGroup>();
            spot.Group.blocksRaycasts = false;
            spot.Group.interactable = false;
            spot._dims = new RectTransform[4];
            for (int i = 0; i < 4; i++)
                spot._dims[i] = Piece(rect, "Dim", dim).rectTransform;
            spot.SetPiecesActive(false, 0);
            return spot;
        }

        /// <summary>Lights <paramref name="targets"/> together as one area; empty or null lights nothing.</summary>
        public void Show(IEnumerable<RectTransform> targets)
        {
            _targets.Clear();
            if (targets != null)
                foreach (var t in targets)
                    if (t != null)
                        _targets.Add(t);
        }

        /// <summary>Every active UI object named <paramref name="name"/> (outside <paramref name="except"/>).</summary>
        public static List<RectTransform> FindByName(string name, Transform except)
        {
            var found = new List<RectTransform>();
            if (string.IsNullOrEmpty(name))
                return found;
            foreach (var rect in FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (rect.name == name && rect.gameObject.activeInHierarchy && (except == null || !rect.IsChildOf(except)))
                    found.Add(rect);
            return found;
        }

        private void LateUpdate()
        {
            var area = ((RectTransform)transform).rect;
            float t = _thickness;
            var boxes = new List<(Vector2 min, Vector2 max)>();
            if (Group.alpha > 0.01f)
                foreach (var target in _targets)
                    if (TryBounds(target, out var lo, out var hi))
                        boxes.Add((
                            Vector2.Max(lo - Vector2.one * _padding, new Vector2(area.xMin + t, area.yMin + t)),
                            Vector2.Min(hi + Vector2.one * _padding, new Vector2(area.xMax - t, area.yMax - t))
                        ));
            SetPiecesActive(boxes.Count > 0, boxes.Count);
            if (boxes.Count == 0)
                return;

            // One clear hole around all of them, darkness outside it.
            Vector2 min = boxes[0].min, max = boxes[0].max;
            foreach (var (lo, hi) in boxes)
            {
                min = Vector2.Min(min, lo);
                max = Vector2.Max(max, hi);
            }
            Place(_dims[0], new Vector2(area.xMin, max.y), new Vector2(area.xMax, area.yMax));
            Place(_dims[1], new Vector2(area.xMin, area.yMin), new Vector2(area.xMax, min.y));
            Place(_dims[2], new Vector2(area.xMin, min.y), new Vector2(min.x, max.y));
            Place(_dims[3], new Vector2(max.x, min.y), new Vector2(area.xMax, max.y));

            // A frame around each target, so it is clear which ones the hint means.
            float pulse = _pulse > 0f ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * _pulse * Mathf.PI * 2f) : 1f;
            var color = new Color(_frameColor.r, _frameColor.g, _frameColor.b, _frameColor.a * pulse);
            for (int i = 0; i < boxes.Count; i++)
            {
                var (lo, hi) = boxes[i];
                var bars = _frames[i];
                Place(bars[0].rectTransform, new Vector2(lo.x - t, hi.y), new Vector2(hi.x + t, hi.y + t));
                Place(bars[1].rectTransform, new Vector2(lo.x - t, lo.y - t), new Vector2(hi.x + t, lo.y));
                Place(bars[2].rectTransform, new Vector2(lo.x - t, lo.y), new Vector2(lo.x, hi.y));
                Place(bars[3].rectTransform, new Vector2(hi.x, lo.y), new Vector2(hi.x + t, hi.y));
                foreach (var bar in bars)
                    bar.color = color;
            }
        }

        private void SetPiecesActive(bool on, int frames)
        {
            foreach (var d in _dims)
                if (d.gameObject.activeSelf != on)
                    d.gameObject.SetActive(on);
            while (_frames.Count < frames)
            {
                var bars = new Image[4];
                for (int i = 0; i < 4; i++)
                    bars[i] = Piece(transform, "Frame", _frameColor);
                _frames.Add(bars);
            }
            for (int i = 0; i < _frames.Count; i++)
                foreach (var bar in _frames[i])
                    if (bar.gameObject.activeSelf != (i < frames))
                        bar.gameObject.SetActive(i < frames);
        }

        // Where one target is drawn (its visible graphics, not its layout box), in this spotlight's local space.
        private bool TryBounds(RectTransform target, out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            if (target == null || !target.gameObject.activeInHierarchy)
                return false;
            var space = (RectTransform)transform;
            var canvas = target.GetComponentInParent<Canvas>()?.rootCanvas;
            var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
            bool any = false;
            foreach (var graphic in target.GetComponentsInChildren<Graphic>())
            {
                if (!graphic.enabled || graphic.color.a <= 0f)
                    continue;
                var drawn = DrawnRect(graphic);
                _corners[0] = drawn.min;
                _corners[1] = new Vector2(drawn.xMin, drawn.yMax);
                _corners[2] = drawn.max;
                _corners[3] = new Vector2(drawn.xMax, drawn.yMin);
                foreach (var corner in _corners)
                {
                    var screen = RectTransformUtility.WorldToScreenPoint(cam, graphic.rectTransform.TransformPoint(corner));
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, null, out var local);
                    min = Vector2.Min(min, local);
                    max = Vector2.Max(max, local);
                    any = true;
                }
            }
            return any;
        }

        private static readonly Dictionary<Sprite, Rect> _drawnShares = new Dictionary<Sprite, Rect>();

        // The part of a graphic's rect it draws in. A plain sprite's mesh leaves out the art's transparent margins, which
        // on an enemy's pose canvas are wide enough to take in the neighbours.
        private static Rect DrawnRect(Graphic graphic)
        {
            var rect = graphic.rectTransform.rect;
            if (!(graphic is Image image) || image.sprite == null || image.type != Image.Type.Simple)
                return rect;
            var sprite = image.sprite;
            Vector2 size = sprite.rect.size;
            if (image.preserveAspect)
            {
                Vector2 fitted = size * Mathf.Min(rect.width / size.x, rect.height / size.y);
                rect = new Rect(rect.min + Vector2.Scale(rect.size - fitted, graphic.rectTransform.pivot), fitted);
            }
            if (!_drawnShares.TryGetValue(sprite, out var share))
            {
                Vector2 min = Vector2.one, max = Vector2.zero;
                foreach (var vertex in sprite.vertices)
                {
                    Vector2 at = (vertex * sprite.pixelsPerUnit + sprite.pivot) / size;
                    min = Vector2.Min(min, at);
                    max = Vector2.Max(max, at);
                }
                _drawnShares[sprite] = share = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
            }
            return new Rect(rect.min + Vector2.Scale(rect.size, share.min), Vector2.Scale(rect.size, share.size));
        }

        private static Image Piece(Transform parent, string name, Color color)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            var rect = (RectTransform)go.transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.pivot = Vector2.zero;
            var image = go.GetComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            return image;
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchoredPosition = min;
            rect.sizeDelta = Vector2.Max(Vector2.zero, max - min);
        }
    }
}
