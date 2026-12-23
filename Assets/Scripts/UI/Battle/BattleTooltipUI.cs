using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Shared battle tooltip: one name + description box per entry.
    ///
    /// <see cref="Show"/> opens a single box that follows the cursor (status icons, enemy intents).
    /// <see cref="ShowBeside"/> stacks one box per entry beside an anchor (a hovered card lists
    /// every keyword it uses; a figure read on a gamepad, every status), in as many columns as the screen's height
    /// calls for, flipping to the anchor's left when the right side runs out of room.
    ///
    /// Extra boxes are clones of this panel; the first instance is the singleton and lays the
    /// clones out, the clones only hold text.
    /// </summary>
    public class BattleTooltipUI : MonoBehaviour
    {
        public static BattleTooltipUI Instance { get; private set; }

        [Tooltip("Root canvas — used for screen-to-local cursor conversion.")]
        [SerializeField]
        private Canvas _canvas;

        [Tooltip("Panel RectTransform that is shown/hidden and repositioned each frame.")]
        [SerializeField]
        private RectTransform _panel;

        [Tooltip("Title / name line.")]
        [SerializeField]
        private TMP_Text _titleTxt;

        [Tooltip("Description / body text.")]
        [SerializeField]
        private TMP_Text _descTxt;

        [Tooltip("Pixel offset from the cursor position to the top-left corner of the panel.")]
        [SerializeField]
        private Vector2 _cursorOffset = new Vector2(12f, -12f);

        [Tooltip("Horizontal gap between an anchor (e.g. a hovered card) and its tooltip stack.")]
        [SerializeField]
        private float _anchorGap = 12f;

        [Tooltip("Vertical gap between stacked tooltip boxes.")]
        [SerializeField]
        private float _stackSpacing = 8f;

        // Row 0 is this panel; further rows are clones. Only populated on the singleton.
        private readonly List<BattleTooltipUI> _rows = new List<BattleTooltipUI>();
        private readonly Vector3[] _corners = new Vector3[4];
        private RectTransform _anchor;
        private bool _anchored;
        private int _shown;

        #region Lifecycle
        private void Awake()
        {
            // A clone wakes as SetRows shows it, so only the first box starts hidden.
            if (Instance != null)
                return;
            Instance = this;
            _rows.Add(this);
            if (_panel != null)
                _panel.gameObject.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        private void Update()
        {
            if (Instance != this || _panel == null || !_panel.gameObject.activeSelf)
                return;

            if (_anchored)
            {
                if (_anchor == null || !_anchor.gameObject.activeInHierarchy)
                    Hide();
                else
                    LayOutBesideAnchor();
                return;
            }

            Vector2 mousePos =
                Mouse.current != null ? Mouse.current.position.ReadValue() : Vector2.zero;

            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                (RectTransform)_canvas.transform,
                mousePos,
                _canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : _canvas.worldCamera,
                out var localPoint
            );

            _panel.anchoredPosition = localPoint + _cursorOffset;
        }

        #endregion

        #region Public API
        /// <summary>Show one box near the cursor.</summary>
        public void Show(string title, string description)
        {
            _anchored = false;
            _anchor = null;
            SetRows(new[] { (title, description) });
        }

        /// <summary>
        /// Show one box per entry, stacked top-down beside <paramref name="anchor"/>, then in further columns. Hides when
        /// <paramref name="entries"/> is empty or the anchor goes away.
        /// </summary>
        public void ShowBeside(
            RectTransform anchor,
            IReadOnlyList<(string title, string description)> entries
        )
        {
            if (anchor == null || entries.Count == 0)
            {
                Hide();
                return;
            }
            _anchored = true;
            _anchor = anchor;
            SetRows(entries);
            LayOutBesideAnchor();
        }

        /// <summary>Pins a box shown at the cursor beside <paramref name="anchor"/> instead (gamepad focus has no cursor).</summary>
        public void PinBeside(RectTransform anchor)
        {
            if (_anchored || anchor == null || _shown == 0)
                return;
            _anchored = true;
            _anchor = anchor;
            LayOutBesideAnchor();
        }

        /// <summary>Hides every tooltip box immediately.</summary>
        public void Hide()
        {
            _anchored = false;
            _anchor = null;
            _shown = 0;
            foreach (var row in _rows)
                row._panel.gameObject.SetActive(false);
        }
        #endregion

        private void SetRows(IReadOnlyList<(string title, string description)> entries)
        {
            while (_rows.Count < entries.Count)
                _rows.Add(Instantiate(this, _panel.parent));

            _shown = entries.Count;
            for (int i = 0; i < _rows.Count; i++)
            {
                var row = _rows[i];
                bool on = i < _shown;
                row._panel.gameObject.SetActive(on);
                if (!on)
                    continue;
                if (row._titleTxt != null)
                    row._titleTxt.text = entries[i].title;
                if (row._descTxt != null)
                    row._descTxt.text = entries[i].description;
            }
        }

        // ponytail: boxes are the prefab's fixed size; add a ContentSizeFitter to the panel and a
        // LayoutRebuilder pass here if long descriptions start overflowing.
        private void LayOutBesideAnchor()
        {
            var parent = (RectTransform)_panel.parent;
            _anchor.GetWorldCorners(_corners); // 0 bottom-left, 1 top-left, 2 top-right
            Vector2 topLeft = parent.InverseTransformPoint(_corners[1]);
            Vector2 topRight = parent.InverseTransformPoint(_corners[2]);

            float width = _panel.rect.width;
            float right = topRight.x + _anchorGap;
            float left = topLeft.x - _anchorGap - width;
            for (int i = 0; i < _shown; )
            {
                // A column takes as many boxes as the screen is tall; the rest go in the next one out.
                float height = _rows[i]._panel.rect.height;
                int end = i + 1;
                for (; end < _shown; end++)
                {
                    float taller = height + _stackSpacing + _rows[end]._panel.rect.height;
                    if (taller > parent.rect.height)
                        break;
                    height = taller;
                }

                bool fitsRight = right + width <= parent.rect.xMax;
                float x = fitsRight ? right : left;
                if (fitsRight)
                    right += width + _stackSpacing;
                else
                    left -= width + _stackSpacing;

                // Start level with the anchor's top, pushed up if the column would leave the screen.
                float y = Mathf.Max(topRight.y, parent.rect.yMin + height);
                for (; i < end; i++)
                {
                    var rt = _rows[i]._panel;
                    rt.localPosition = new Vector3(x, y, 0f); // pivot is top-left
                    y -= rt.rect.height + _stackSpacing;
                }
            }
        }
    }
}
