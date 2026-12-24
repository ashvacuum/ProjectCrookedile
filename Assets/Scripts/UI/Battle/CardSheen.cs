using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Turns the Image it sits on into a slanted band of light in the shape of that Image's sprite. The sprite is a plain
    /// white silhouette of a metal part; only the band of it is drawn, fading out to both sides. No shader or mask, so it
    /// batches with the rest of the card.
    /// </summary>
    [RequireComponent(typeof(Image))]
    public sealed class CardSheen : BaseMeshEffect
    {
        // Distance from the middle of the band, and how bright it is there.
        private static readonly (float offset, float alpha)[] Profile =
        {
            (-50f, 0f),
            (-12f, 0.25f),
            (0f, 0.95f),
            (12f, 0.25f),
            (50f, 0f),
        };

        // The band leans: it moves this far left for each unit down.
        internal const float Lean = 0.26f;
        private const float RowHeight = 20f;

        private float _x;

        /// <summary>The band of light itself.</summary>
        public Image Image => (Image)graphic;

        /// <summary>Puts the middle of the band <paramref name="x"/> units from the part's left edge, at its top.</summary>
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

            Vector2 size = high.position - low.position;
            int rows = Mathf.Max(1, Mathf.CeilToInt(size.y / RowHeight));
            for (int row = 0; row <= rows; row++)
            {
                float down = size.y * row / rows;
                float middle = _x - down * Lean;
                for (int i = 0; i < Profile.Length; i++)
                {
                    float x = Mathf.Clamp(middle + Profile[i].offset, 0f, size.x);
                    UIVertex v = low;
                    v.position = new Vector3(low.position.x + x, high.position.y - down, low.position.z);
                    v.uv0 = new Vector4(
                        Mathf.Lerp(low.uv0.x, high.uv0.x, x / size.x),
                        Mathf.Lerp(high.uv0.y, low.uv0.y, down / size.y)
                    );
                    v.color.a = (byte)(low.color.a * Brightness(x - middle));
                    vh.AddVert(v);
                }
                if (row == 0)
                    continue;
                int below = row * Profile.Length,
                    above = below - Profile.Length;
                for (int i = 0; i < Profile.Length - 1; i++)
                {
                    vh.AddTriangle(below + i, above + i, above + i + 1);
                    vh.AddTriangle(above + i + 1, below + i + 1, below + i);
                }
            }
        }

        private static float Brightness(float offset)
        {
            for (int i = 1; i < Profile.Length; i++)
                if (offset <= Profile[i].offset)
                    return Mathf.Lerp(
                        Profile[i - 1].alpha,
                        Profile[i].alpha,
                        Mathf.InverseLerp(Profile[i - 1].offset, Profile[i].offset, offset)
                    );
            return 0f;
        }
    }
}
