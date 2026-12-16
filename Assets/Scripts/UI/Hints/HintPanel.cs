using System.Collections.Generic;
using Crookedile.Data.Hints;
using Crookedile.Data.Save;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Crookedile.UI.Hints
{
    /// <summary>
    /// Shows first-time hints (docs/ftue.md §5), one at a time and queued. Every unseen <see cref="HintData"/> is
    /// armed on enable; when its moment comes it is queued, and shown once the card in play has resolved. It
    /// never blocks input or pauses play: a click dismisses it, and so does carrying on (the next card played or
    /// the end of your turn, once it has been up a moment). A hint counts as seen when it shows, and never shows
    /// again on that profile. Off in Settings (Tips) nothing shows and nothing is marked seen.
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

        private readonly Queue<HintData> _queue = new Queue<HintData>();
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
            SetVisible(true, instant: false);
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
            if (instant || _fadeSeconds <= 0f)
                _card.alpha = target;
            else
                _card.DOFade(target, _fadeSeconds).SetUpdate(true).SetTarget(_card).SetLink(gameObject);
        }
    }
}
