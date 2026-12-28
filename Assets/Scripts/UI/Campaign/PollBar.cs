using Crookedile.Data;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// A Poll Rating as a two-sided bar, read like an enemy's hostility bar: right of the middle the district is for
    /// the player, left of it against. A change shows as its own piece at the end of the bar. A full side is the
    /// rating past which a standard fight starts no better.
    /// </summary>
    public class PollBar : MonoBehaviour
    {
        [Tooltip("The part of the rating that didn't change.")]
        [SerializeField]
        private Image _fill;

        [Tooltip("The part just won or lost.")]
        [SerializeField]
        private Image _change;

        [Tooltip("The unchanged part, right of the middle.")]
        [SerializeField]
        private Color _forColour = new Color(0.33f, 0.62f, 0.3f);

        [Tooltip("The unchanged part, left of the middle.")]
        [SerializeField]
        private Color _againstColour = new Color(0.62f, 0.16f, 0.16f);

        [Tooltip("The part just won.")]
        [SerializeField]
        private Color _wonColour = new Color(0.72f, 0.95f, 0.42f);

        [Tooltip("The part just lost.")]
        [SerializeField]
        private Color _lostColour = new Color(0.96f, 0.36f, 0.28f);

        private static float Full =>
            Mathf.Max(
                1f,
                OutreachConfig.Current.StartingOpinionCap.Standard
                    / Mathf.Max(0.01f, OutreachConfig.Current.OpinionPerPollRating)
            );

        /// <summary>Shows a rating with nothing changed.</summary>
        public void Show(float rating) => Show(rating, rating);

        /// <summary>Shows a rating of <paramref name="now"/> that was <paramref name="before"/>.</summary>
        public void Show(float before, float now)
        {
            // What both ratings have in common is unchanged; ratings on opposite sides have nothing in common.
            float kept =
                before * now <= 0f ? 0f
                : Mathf.Abs(before) < Mathf.Abs(now) ? before
                : now;
            Place(_fill, 0f, kept);
            _fill.color = kept < 0f ? _againstColour : _forColour;
            Place(_change, before, now);
            _change.color = now < before ? _lostColour : _wonColour;
        }

        private static void Place(Image piece, float from, float to)
        {
            float a = Position(from);
            float b = Position(to);
            var rect = piece.rectTransform;
            rect.anchorMin = new Vector2(Mathf.Min(a, b), 0f);
            rect.anchorMax = new Vector2(Mathf.Max(a, b), 1f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
        }

        private static float Position(float rating) => 0.5f + (0.5f * Mathf.Clamp(rating / Full, -1f, 1f));
    }
}
