using System.Collections.Generic;
using Crookedile.Data.Hints;
using Crookedile.Data.Save;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Hints
{
    /// <summary>
    /// Shows first-time hints (docs/ftue.md §5), one at a time and queued. Every unseen <see cref="HintData"/> is
    /// armed on enable; when its moment comes it is queued, and shown once the card in play has resolved. It
    /// never blocks input or pauses play: a click dismisses it, and so does carrying on (the next card played or
    /// the end of your turn, once it has been up a moment). A hint counts as seen when it shows, and never shows
    /// again on that profile. Off in Settings (Tips) nothing shows and nothing is marked seen. A hint with a
    /// <see cref="HintData.Highlight"/> darkens the screen around the objects it names and frames them; the
    /// darkening takes no clicks, so play goes on underneath.
    ///
    /// Lives on its own overlay canvas, made once by <c>Bootstrap</c> from Resources/UI/HintPanel, so it works in
    /// every scene.
    /// </summary>
    public sealed class HintPanel : UIPanel, IPointerClickHandler
    {
        public const string ResourcePath = "UI/HintPanel";

        [Tooltip("The hint card: faded in and out, and the only part that takes clicks.")]
        [SerializeField]
        private CanvasGroup _card;

        [SerializeField]
        private TMP_Text _title;

        [SerializeField]
        private TMP_Text _text;

        [Tooltip("Seconds a hint stays up before carrying on (a card played, a turn ended) can dismiss it.")]
        [SerializeField, Min(0f)]
        private float _minSeconds = 2.5f;

        [Tooltip("Seconds the card fades in or out.")]
        [SerializeField, Min(0f)]
        private float _fadeSeconds = 0.2f;

        [Header("Spotlight")]
        [Tooltip("Colour laid over everything outside the highlighted element.")]
        [SerializeField]
        private Color _dimColor = new Color(0f, 0f, 0f, 0.6f);

        [Tooltip("Colour of the frame drawn around the highlighted element.")]
        [SerializeField]
        private Color _frameColor = new Color(0.95f, 0.73f, 0.21f, 1f);

        [Tooltip("Canvas units of clear space between the element and the frame.")]
        [SerializeField, Min(0f)]
        private float _spotlightPadding = 10f;

        [Tooltip("Frame thickness in canvas units.")]
        [SerializeField, Min(1f)]
        private float _frameThickness = 4f;

        [Tooltip("Frame pulses per second; 0 = steady.")]
        [SerializeField, Min(0f)]
        private float _framePulse = 1.5f;

        private readonly Queue<HintData> _queue = new Queue<HintData>();
        private readonly List<RectTransform> _targets = new List<RectTransform>();
        private CanvasGroup _spotlight;
        private RectTransform[] _dims;
        private Image[] _frame;
        private readonly List<HintData> _armed = new List<HintData>();
        private HintData _showing;
        private float _shownAt;

        private void OnEnable()
        {
            On<CardPlayedEvent>(e =>
            {
                if (e.IsPlayer)
                    CarryOn();
            });
            On<TurnEndedEvent>(e =>
            {
                if (e.WasPlayerTurn)
                    CarryOn();
            });
            On<BattleEndedEvent>(_ => Dismiss());
            BuildSpotlight();
            SetVisible(false, instant: true);
            ArmUnseen();
        }

        protected override void OnDisable()
        {
            foreach (var hint in _armed)
                hint.Trigger?.Disarm();
            _armed.Clear();
            base.OnDisable();
        }

        private void ArmUnseen()
        {
            var hints = HintDatabase.Shared;
            if (hints == null)
                return;
            var seen = SaveSystem.ActiveProfile.SeenHints;
            foreach (var hint in hints.Hints)
            {
                if (hint == null || hint.Trigger == null || seen.Contains(hint.Id))
                    continue;
                var armed = hint;
                armed.Trigger.Arm(() => Enqueue(armed));
                _armed.Add(armed);
            }
        }

        private void Enqueue(HintData hint)
        {
            if (!GameSettings.ShowTips)
                return; // stays armed, unseen, for when tips are back on
            hint.Trigger.Disarm();
            _armed.Remove(hint);
            _queue.Enqueue(hint);
        }

        private void Update()
        {
            if (_showing != null || _queue.Count == 0)
                return;
            if (BattleManager.Current != null && BattleManager.Current.IsCardResolving)
                return; // wait for the play in progress to land
            Show(_queue.Dequeue());
        }

        private void Show(HintData hint)
        {
            _showing = hint;
            _shownAt = Time.unscaledTime;
            if (SaveSystem.ActiveProfile.SeenHints.Add(hint.Id))
                SaveSystem.SaveProfile();
            _title.text = hint.Title;
            _title.gameObject.SetActive(!string.IsNullOrEmpty(hint.Title));
            _text.text = hint.Text;
            FindTargets(hint.Highlight);
            SetVisible(true, instant: false);
        }

        // Every active UI object named <paramref name="name"/>; lit together as one area.
        private void FindTargets(string name)
        {
            _targets.Clear();
            if (string.IsNullOrEmpty(name))
                return;
            foreach (var rect in FindObjectsByType<RectTransform>(FindObjectsSortMode.None))
                if (rect.name == name && rect.gameObject.activeInHierarchy && !rect.IsChildOf(transform))
                    _targets.Add(rect);
        }

        private void BuildSpotlight()
        {
            if (_spotlight != null)
                return;
            var root = new GameObject("Spotlight", typeof(RectTransform), typeof(CanvasGroup));
            var rect = (RectTransform)root.transform;
            rect.SetParent(transform, false);
            rect.SetAsFirstSibling(); // under the hint card
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            _spotlight = root.GetComponent<CanvasGroup>();
            _spotlight.blocksRaycasts = false;
            _spotlight.interactable = false;
            _dims = new RectTransform[4];
            for (int i = 0; i < 4; i++)
                _dims[i] = Piece(rect, "Dim", _dimColor).rectTransform;
            _frame = new Image[4];
            for (int i = 0; i < 4; i++)
                _frame[i] = Piece(rect, "Frame", _frameColor);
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

        // Keeps the hole on the targets every frame, so it follows them as they move or shake.
        private void LateUpdate()
        {
            if (_spotlight == null)
                return;
            // Stays up while the card fades out, so the darkening fades with it.
            Vector2 min = default, max = default;
            bool lit = (_showing != null || _spotlight.alpha > 0.01f) && _targets.Count > 0 && TryTargetBounds(out min, out max);
            _spotlight.gameObject.SetActive(lit);
            if (!lit)
                return;
            var area = ((RectTransform)_spotlight.transform).rect;
            // Padded, but kept on screen so the frame never runs off an edge.
            float edge = _frameThickness;
            min = Vector2.Max(min - Vector2.one * _spotlightPadding, new Vector2(area.xMin + edge, area.yMin + edge));
            max = Vector2.Min(max + Vector2.one * _spotlightPadding, new Vector2(area.xMax - edge, area.yMax - edge));
            Place(_dims[0], new Vector2(area.xMin, max.y), new Vector2(area.xMax, area.yMax)); // above
            Place(_dims[1], new Vector2(area.xMin, area.yMin), new Vector2(area.xMax, min.y)); // below
            Place(_dims[2], new Vector2(area.xMin, min.y), new Vector2(min.x, max.y)); // left
            Place(_dims[3], new Vector2(max.x, min.y), new Vector2(area.xMax, max.y)); // right
            float t = _frameThickness;
            Place(_frame[0].rectTransform, new Vector2(min.x - t, max.y), new Vector2(max.x + t, max.y + t));
            Place(_frame[1].rectTransform, new Vector2(min.x - t, min.y - t), new Vector2(max.x + t, min.y));
            Place(_frame[2].rectTransform, new Vector2(min.x - t, min.y), new Vector2(min.x, max.y));
            Place(_frame[3].rectTransform, new Vector2(max.x, min.y), new Vector2(max.x + t, max.y));
            float pulse = _framePulse > 0f ? 0.65f + 0.35f * Mathf.Sin(Time.unscaledTime * _framePulse * Mathf.PI * 2f) : 1f;
            foreach (var bar in _frame)
                bar.color = new Color(_frameColor.r, _frameColor.g, _frameColor.b, _frameColor.a * pulse);
        }

        private static void Place(RectTransform rect, Vector2 min, Vector2 max)
        {
            rect.anchoredPosition = min;
            rect.sizeDelta = Vector2.Max(Vector2.zero, max - min);
        }

        // Where the targets are drawn (their visible graphics, not their layout boxes, which can sit apart from
        // the art), combined, in the spotlight's local space.
        private bool TryTargetBounds(out Vector2 min, out Vector2 max)
        {
            min = new Vector2(float.MaxValue, float.MaxValue);
            max = new Vector2(float.MinValue, float.MinValue);
            var space = (RectTransform)_spotlight.transform;
            var corners = new Vector3[4];
            bool any = false;
            foreach (var target in _targets)
            {
                if (target == null || !target.gameObject.activeInHierarchy)
                    continue;
                var canvas = target.GetComponentInParent<Canvas>()?.rootCanvas;
                var cam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;
                foreach (var graphic in target.GetComponentsInChildren<Graphic>())
                {
                    if (!graphic.enabled || graphic.color.a <= 0f)
                        continue;
                    graphic.rectTransform.GetWorldCorners(corners);
                    foreach (var corner in corners)
                    {
                        var screen = RectTransformUtility.WorldToScreenPoint(cam, corner);
                        RectTransformUtility.ScreenPointToLocalPointInRectangle(space, screen, null, out var local);
                        min = Vector2.Min(min, local);
                        max = Vector2.Max(max, local);
                        any = true;
                    }
                }
            }
            return any;
        }

        private void CarryOn()
        {
            if (_showing != null && Time.unscaledTime - _shownAt >= _minSeconds)
                Dismiss();
        }

        private void Dismiss()
        {
            if (_showing == null)
                return;
            _showing = null;
            SetVisible(false, instant: false);
        }

        public void OnPointerClick(PointerEventData eventData) => Dismiss();

        private void SetVisible(bool visible, bool instant)
        {
            if (_card == null)
                return;
            DOTween.Kill(_card);
            _card.blocksRaycasts = visible;
            float target = visible ? 1f : 0f;
            foreach (var group in new[] { _card, _spotlight })
            {
                if (group == null)
                    continue;
                DOTween.Kill(group);
                if (instant || _fadeSeconds <= 0f)
                    group.alpha = target;
                else
                    group.DOFade(target, _fadeSeconds).SetUpdate(true).SetTarget(group).SetLink(gameObject);
            }
        }
    }
}
