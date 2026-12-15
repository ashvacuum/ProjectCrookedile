using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The targeting line: a thick quadratic Bézier drawn as a UI mesh, tapering from the card to
    /// the target, with its colour shifting along the way. Points are in this RectTransform's local
    /// space; <see cref="CardTargetingArrow"/> sets them every frame while a card is aimed.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class TargetingCurve : MaskableGraphic
    {
        [Tooltip("Segments along the curve. More is smoother.")]
        [Range(4, 64)]
        [SerializeField]
        private int _segments = 28;

        [Tooltip("Line width at the card, in pixels.")]
        [SerializeField]
        private float _startWidth = 6f;

        [Tooltip("Line width at the target end, in pixels.")]
        [SerializeField]
        private float _endWidth = 16f;

        [Tooltip("Arrowhead length in pixels, drawn at the target end. 0 = no head.")]
        [SerializeField]
        private float _headLength = 30f;

        [Tooltip("Arrowhead width at its base, in pixels.")]
        [SerializeField]
        private float _headWidth = 36f;

        [Tooltip("Colour at the card; it blends to the graphic's Color at the target end.")]
        [SerializeField]
        private Color _startColor = new Color(1f, 1f, 1f, 0.35f);

        private Vector2 _start;
        private Vector2 _control;
        private Vector2 _end;
        private bool _hasCurve;

        /// <summary>Sets the curve's three points (local space) and redraws it.</summary>
        public void SetCurve(Vector2 start, Vector2 control, Vector2 end)
        {
            _start = start;
            _control = control;
            _end = end;
            _hasCurve = true;
            SetVerticesDirty();
        }

        /// <summary>The curve's direction at its end, for aiming the arrowhead.</summary>
        public Vector2 EndTangent => (_end - _control).normalized;

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            if (!_hasCurve || (_end - _start).sqrMagnitude < 1f)
                return;

            int n = Mathf.Max(4, _segments);
            // The shaft stops where the head begins, so the tip lands exactly on the target.
            float length = (_end - _start).magnitude;
            float shaftEnd = _headLength > 0f && length > 0f ? Mathf.Clamp01(1f - _headLength / length) : 1f;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n * shaftEnd;
                Vector2 p = Point(t);
                Vector2 tangent = Tangent(t);
                if (tangent.sqrMagnitude < 1e-6f)
                    tangent = (_end - _start).normalized;
                Vector2 normal = new Vector2(-tangent.y, tangent.x);
                float half = Mathf.Lerp(_startWidth, _endWidth, t) * 0.5f;
                var c = Color.Lerp(_startColor * color, color, t);
                vh.AddVert(p + normal * half, c, new Vector4(t, 0f));
                vh.AddVert(p - normal * half, c, new Vector4(t, 1f));
                if (i > 0)
                {
                    int v = i * 2;
                    vh.AddTriangle(v - 2, v - 1, v);
                    vh.AddTriangle(v - 1, v + 1, v);
                }
            }

            if (_headLength <= 0f)
                return;
            Vector2 dir = Tangent(1f);
            if (dir.sqrMagnitude < 1e-6f)
                dir = (_end - _start).normalized;
            Vector2 side = new Vector2(-dir.y, dir.x) * (_headWidth * 0.5f);
            Vector2 baseCentre = _end - dir * _headLength;
            int h = vh.currentVertCount;
            vh.AddVert(baseCentre + side, color, Vector4.zero);
            vh.AddVert(baseCentre - side, color, Vector4.zero);
            vh.AddVert(_end, color, Vector4.zero);
            vh.AddTriangle(h, h + 1, h + 2);
        }

        private Vector2 Point(float t)
        {
            float u = 1f - t;
            return u * u * _start + 2f * u * t * _control + t * t * _end;
        }

        private Vector2 Tangent(float t) =>
            (2f * (1f - t) * (_control - _start) + 2f * t * (_end - _control)).normalized;
    }
}
