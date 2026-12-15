using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// UI-based targeting arrow drawn from a card toward the cursor or a snapped enemy slot.
    /// Activated by <c>CardButton</c> when the player drags a card upward past the play threshold.
    /// With a <see cref="TargetingCurve"/> assigned it draws an arc that bows upward and turns the
    /// locked colour when snapped to an enemy; without one it falls back to the straight Line.
    ///
    /// ── Scene Setup ──────────────────────────────────────────────────────────────
    /// 1. Add a GameObject as a child of the root battle Canvas.
    /// 2. Add two child objects: a <b>Line</b> Image (pivot 0, 0.5) and an optional
    ///    <b>ArrowHead</b> Image. Assign them to <c>_line</c> and <c>_arrowHead</c>.
    /// 3. Assign the root Canvas's RectTransform to <c>_canvasRect</c>.
    /// 4. Place this GameObject near the top of the canvas sibling order so it draws
    ///    above cards and enemy slots.
    /// </summary>
    public class CardTargetingArrow : MonoBehaviour
    {
        public static CardTargetingArrow Instance { get; private set; }

        [Tooltip("Stretched Image that forms the line body. Pivot must be (0, 0.5).")]
        [SerializeField]
        private RectTransform _line;

        [Tooltip("Optional arrow sprite placed at the end point. Can be null.")]
        [SerializeField]
        private RectTransform _arrowHead;

        [Tooltip(
            "Root Canvas RectTransform — used to convert world positions to canvas-local space."
        )]
        [SerializeField]
        private RectTransform _canvasRect;

        [Tooltip("The curved line. When set, the straight Line is hidden and this draws instead.")]
        [SerializeField]
        private TargetingCurve _curve;

        [Tooltip("How far the arc bows upward, as a share of the line's length.")]
        [Range(0f, 1f)]
        [SerializeField]
        private float _arcHeight = 0.3f;

        [Tooltip("Line and arrowhead colour while aiming at nothing.")]
        [SerializeField]
        private Color _aimColor = new Color(1f, 0.93f, 0.75f, 0.95f);

        [Tooltip("Line and arrowhead colour while locked onto an enemy.")]
        [SerializeField]
        private Color _lockedColor = new Color(1f, 0.45f, 0.3f, 1f);

        [Tooltip("How much the arrowhead swells when it locks onto an enemy (0.3 = 30%).")]
        [SerializeField]
        private float _lockPunch = 0.3f;

        private RectTransform _startRect;
        private RectTransform _snapTarget;
        private Camera _eventCamera;
        private Vector2 _currentScreenPos;

        #region Lifecycle
        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            SetVisible(false);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        #endregion

        #region Public API
        /// <summary>
        /// Activates the targeting arrow. The line starts at the given card's position.
        /// </summary>
        /// <param name="startRect">Card's RectTransform (line origin).</param>
        /// <param name="eventCamera">Event camera from PointerEventData; null for Overlay canvas.</param>
        public void Show(RectTransform startRect, Camera eventCamera)
        {
            _startRect = startRect;
            _snapTarget = null;
            _eventCamera = eventCamera;
            _currentScreenPos = Vector2.zero;
            DrawUnderCards(startRect);
            SetVisible(true);
        }

        /// <summary>Deactivates the targeting arrow.</summary>
        public void Hide()
        {
            _startRect = null;
            _snapTarget = null;
            SetVisible(false);
        }

        /// <summary>
        /// Updates the free end of the arrow to follow the cursor.
        /// Call from <c>CardButton.OnDrag</c> every frame while targeting.
        /// When a snap target is set, the snap position overrides the cursor.
        /// </summary>
        public void UpdateEndPoint(Vector2 screenPos)
        {
            _currentScreenPos = screenPos;
            RefreshArrow();
        }

        /// <summary>Snaps the arrow end to the given enemy slot RectTransform.</summary>
        public void SnapTo(RectTransform target)
        {
            bool newLock = target != _snapTarget;
            _snapTarget = target;
            RefreshArrow();
            if (newLock && target != null && _arrowHead != null && _lockPunch > 0f)
                UITween.Punch(_arrowHead, _lockPunch, 0.25f);
        }

        /// <summary>Clears the snap target so the arrow follows the cursor again.</summary>
        public void Unsnap()
        {
            _snapTarget = null;
            RefreshArrow();
        }

        #endregion

        #region Private
        private void RefreshArrow()
        {
            if (_line == null || _startRect == null || _canvasRect == null)
                return;

            // From the card's centre: the line draws under the card, so it seems to come out from behind it.
            Vector2 start = CanvasLocalOf(_startRect.position);
            Vector2 end;

            if (_snapTarget != null)
            {
                end = CanvasLocalOf(_snapTarget.position);
            }
            else
            {
                RectTransformUtility.ScreenPointToLocalPointInRectangle(
                    _canvasRect,
                    _currentScreenPos,
                    _eventCamera,
                    out end
                );
            }

            Vector2 dir = end - start;
            float distance = dir.magnitude;
            float angle = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            var tint = _snapTarget != null ? _lockedColor : _aimColor;

            if (_curve != null)
            {
                Vector2 control = (start + end) * 0.5f + Vector2.up * distance * _arcHeight;
                var local = _curve.rectTransform;
                _curve.color = tint;
                _curve.SetCurve(
                    local.InverseTransformPoint(_canvasRect.TransformPoint(start)),
                    local.InverseTransformPoint(_canvasRect.TransformPoint(control)),
                    local.InverseTransformPoint(_canvasRect.TransformPoint(end))
                );
                if (_arrowHead != null)
                {
                    Vector2 tangent = end - control;
                    _arrowHead.localPosition = new Vector3(end.x, end.y, 0f);
                    _arrowHead.localEulerAngles = new Vector3(0f, 0f, Mathf.Atan2(tangent.y, tangent.x) * Mathf.Rad2Deg);
                    if (_arrowHead.TryGetComponent(out UnityEngine.UI.Graphic head))
                        head.color = tint;
                }
                return;
            }

            // Stretch the line from start toward end.
            _line.localPosition = new Vector3(start.x, start.y, 0f);
            _line.sizeDelta = new Vector2(distance, _line.sizeDelta.y);
            _line.localEulerAngles = new Vector3(0f, 0f, angle);

            // Place and rotate the arrowhead at the end point.
            if (_arrowHead != null)
            {
                _arrowHead.localPosition = new Vector3(end.x, end.y, 0f);
                _arrowHead.localEulerAngles = new Vector3(0f, 0f, angle);
            }
        }

        /// <summary>
        /// Moves the arrow just under the layer that holds the aiming card (the hand), so the lifted
        /// card stays on top while the line still draws over the enemies, which sit lower.
        /// </summary>
        private void DrawUnderCards(Transform card)
        {
            var layer = card;
            while (layer != null && layer.parent != transform.parent)
                layer = layer.parent;
            if (layer != null && transform.GetSiblingIndex() > layer.GetSiblingIndex())
                transform.SetSiblingIndex(layer.GetSiblingIndex());
        }

        private Vector2 CanvasLocalOf(Vector3 worldPos)
        {
            return _canvasRect.InverseTransformPoint(worldPos);
        }

        private void SetVisible(bool visible)
        {
            if (_line != null)
                _line.gameObject.SetActive(visible && _curve == null);
            if (_curve != null)
                _curve.gameObject.SetActive(visible);
            if (_arrowHead != null)
                _arrowHead.gameObject.SetActive(visible);
        }
        #endregion
    }
}
