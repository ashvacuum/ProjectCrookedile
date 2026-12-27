using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Sits on the frame of a popup that lists cards (the card picker, the pile viewer) and sizes it to the cards it
    /// shows: centred and just wide and tall enough for a few, up to its authored size for a full page, which scrolls.
    /// </summary>
    [RequireComponent(typeof(RectTransform))]
    public class CardWindow : MonoBehaviour
    {
        [Tooltip("The grid the cards are spawned into, inside this frame's scroll list.")]
        [SerializeField]
        private GridLayoutGroup _grid;

        [Tooltip("Narrowest the frame gets, in canvas units: room for the title and the buttons.")]
        [SerializeField]
        [Min(0f)]
        private float _minWidth = 760f;

        private Vector2 _authoredSize;
        private bool _hasAuthoredSize;

        /// <summary>Sizes the frame for <paramref name="cards"/> cards. Call while the popup is active, or nothing is laid out yet.</summary>
        public void Fit(int cards)
        {
            if (_grid == null)
                return;
            var frame = (RectTransform)transform;
            if (!_hasAuthoredSize)
            {
                _authoredSize = frame.sizeDelta;
                _hasAuthoredSize = true;
            }
            // Measured at full size, so everything around the grid (title, buttons, margins) keeps its room.
            frame.sizeDelta = _authoredSize;
            Canvas.ForceUpdateCanvases();
            Vector2 full = frame.rect.size;
            Vector2 around = full - ((RectTransform)_grid.transform.parent).rect.size;
            Vector2 size = SizeFor(cards, full, around, _grid);
            size.x = Mathf.Min(full.x, Mathf.Max(size.x, _minWidth));
            frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, size.x);
            frame.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, size.y);
            Canvas.ForceUpdateCanvases();
        }

        /// <summary>
        /// The frame size that holds <paramref name="cards"/> cards: as many to a row as fit in <paramref name="full"/>,
        /// then as many rows, never larger than <paramref name="full"/>. <paramref name="around"/> is what the frame
        /// needs beyond the grid's viewport.
        /// </summary>
        public static Vector2 SizeFor(int cards, Vector2 full, Vector2 around, GridLayoutGroup grid)
        {
            Vector2 cell = grid.cellSize;
            Vector2 gap = grid.spacing;
            Vector2 edge = around + new Vector2(grid.padding.horizontal, grid.padding.vertical);
            int perRow = Mathf.Max(1, Mathf.FloorToInt((full.x - edge.x + gap.x) / (cell.x + gap.x)));
            int columns = Mathf.Clamp(cards, 1, perRow);
            int rows = Mathf.Max(1, Mathf.CeilToInt(cards / (float)perRow));
            return Vector2.Min(
                full,
                new Vector2(
                    edge.x + columns * cell.x + (columns - 1) * gap.x + 1f, // the 1 keeps rounding from wrapping a card
                    edge.y + rows * cell.y + (rows - 1) * gap.y
                )
            );
        }
    }
}
