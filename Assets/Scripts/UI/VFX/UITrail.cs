using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI
{
    /// <summary>
    /// A fading ribbon drawn just behind a moving UI element. Each frame it records the target's
    /// position and scale; points older than the lifetime drop off the tail, so the ribbon tapers
    /// and fades behind the target and thins as the target shrinks. <see cref="Stop"/> ends
    /// emission; the ribbon finishes fading, then destroys itself.
    /// </summary>
    [RequireComponent(typeof(CanvasRenderer))]
    public class UITrail : MaskableGraphic
    {
        private struct Point
        {
            public Vector3 World;
            public float Time;
            public float Width;
        }

        private readonly List<Point> _points = new List<Point>();
        private Transform _target;
        private Texture _texture;
        private float _width;
        private float _lifetime;
        private bool _emitting;

        public override Texture mainTexture => _texture != null ? _texture : s_WhiteTexture;

        /// <summary>
        /// Starts a trail behind <paramref name="target"/>: a sibling drawn just before it, so the
        /// target stays on top. <paramref name="width"/> is in the parent's units at a target scale of 1.
        /// </summary>
        // ponytail: one GameObject per flight, destroyed when it fades. Pool them if a turn ever
        // flies dozens of cards at once.
        public static UITrail Follow(Transform target, Color color, float width, float lifetime, Texture texture)
        {
            if (target == null || target.parent == null)
                return null;
            var go = new GameObject("Trail", typeof(RectTransform), typeof(LayoutElement));
            go.layer = target.gameObject.layer;
            go.GetComponent<LayoutElement>().ignoreLayout = true;
            var rt = (RectTransform)go.transform;
            rt.SetParent(target.parent, false);
            rt.SetSiblingIndex(target.GetSiblingIndex());
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.sizeDelta = Vector2.zero;

            var trail = go.AddComponent<UITrail>();
            trail.raycastTarget = false;
            trail.color = color;
            trail._target = target;
            trail._width = width;
            trail._lifetime = Mathf.Max(0.01f, lifetime);
            trail._texture = texture;
            trail._emitting = true;
            return trail;
        }

        /// <summary>Stops recording; the ribbon fades out over its lifetime and removes itself.</summary>
        public void Stop() => _emitting = false;

        private void LateUpdate()
        {
            float now = Time.time;
            if (_emitting && _target != null && _target.gameObject.activeInHierarchy)
                _points.Add(new Point { World = _target.position, Time = now, Width = _width * _target.localScale.x });
            else
                _emitting = false;

            while (_points.Count > 0 && now - _points[0].Time > _lifetime)
                _points.RemoveAt(0);

            if (!_emitting && _points.Count == 0)
            {
                Destroy(gameObject);
                return;
            }
            SetVerticesDirty();
        }

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            int n = _points.Count;
            if (n < 2)
                return;

            float now = Time.time;
            for (int i = 0; i < n; i++)
            {
                Vector3 here = Local(i);
                Vector3 along = Local(Mathf.Min(i + 1, n - 1)) - Local(Mathf.Max(i - 1, 0));
                Vector2 normal = along.sqrMagnitude > 1e-6f ? new Vector2(-along.y, along.x).normalized : Vector2.up;

                // 0 at the tail (oldest point), 1 at the head, which sits under the target.
                float life = 1f - Mathf.Clamp01((now - _points[i].Time) / _lifetime);
                float half = _points[i].Width * 0.5f * life;
                var c = color;
                c.a *= life;
                float u = (float)i / (n - 1);
                vh.AddVert(here + (Vector3)(normal * half), c, new Vector2(u, 1f));
                vh.AddVert(here - (Vector3)(normal * half), c, new Vector2(u, 0f));
                if (i > 0)
                {
                    int v = i * 2;
                    vh.AddTriangle(v - 2, v - 1, v);
                    vh.AddTriangle(v - 1, v + 1, v);
                }
            }
        }

        private Vector3 Local(int i)
        {
            var p = rectTransform.InverseTransformPoint(_points[i].World);
            p.z = 0f;
            return p;
        }
    }
}
