using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Draws the Image it sits on as a few small sparks spread over the card, each lit only while the card's band of
    /// light (<see cref="CardSheen"/>) passes it. The Image covers the whole card.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class CardGlints : BaseMeshEffect
    {
        [Tooltip("Where the sparks sit, in units from the card's top left corner (x right, y down).")]
        [SerializeField]
        private Vector2[] _spots = { };

        [Tooltip("Width of a spark. Every other one is a third smaller.")]
        [SerializeField]
        private float _size = 32f;

        private const float Reach = 38f; // how near the light must be

        private float _x;

        /// <summary>The sparks themselves.</summary>
        public Image Image => (Image)graphic;

        /// <summary>The band of light's middle, in units from the card's left edge at its top.</summary>
        public void Slide(float x)
        {
            if (Mathf.Approximately(x, _x))
                return;
            _x = x;
            if (graphic != null && graphic.enabled)
                graphic.SetVerticesDirty();
        }

        public override void ModifyMesh(VertexHelper vh)
        {
            if (!IsActive() || vh.currentVertCount < 4)
                return;
            // A simple Image's corners: 0 is the bottom left, 2 the top right.
            UIVertex low = default,
                high = default;
            vh.PopulateUIVertex(ref low, 0);
            vh.PopulateUIVertex(ref high, 2);
            vh.Clear();

            for (int i = 0; i < _spots.Length; i++)
            {
                float lit = 1.3f * (1f - Mathf.Abs(_x - _spots[i].x - _spots[i].y * CardSheen.Lean) / Reach);
                if (lit <= 0f)
                    continue;
                Color32 color = low.color;
                color.a = (byte)(color.a * Mathf.Min(1f, lit));
                Vector2 at = new Vector2(low.position.x + _spots[i].x, high.position.y - _spots[i].y);
                Vector2 half = Vector2.one * (_size * (i % 2 == 0 ? 0.5f : 0.34f));
                int first = vh.currentVertCount;
                vh.AddVert(at - half, color, new Vector4(low.uv0.x, low.uv0.y));
                vh.AddVert(at + new Vector2(-half.x, half.y), color, new Vector4(low.uv0.x, high.uv0.y));
                vh.AddVert(at + half, color, new Vector4(high.uv0.x, high.uv0.y));
                vh.AddVert(at + new Vector2(half.x, -half.y), color, new Vector4(high.uv0.x, low.uv0.y));
                vh.AddTriangle(first, first + 1, first + 2);
                vh.AddTriangle(first + 2, first + 3, first);
            }
        }
    }
}
