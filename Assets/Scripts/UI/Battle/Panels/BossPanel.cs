using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Gameplay.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The rival in a boss fight: a close-up figure against the right edge, facing the player's figure across the
    /// enemy row, with his moves beside his head. Hidden in every other fight, which is the player against the crowd.
    /// </summary>
    public sealed class BossPanel : BattlePanel, IReadableFigure
    {
        [Tooltip(
            "Everything shown for the rival, hidden in ordinary fights. Keep the subscribing component outside this root."
        )]
        [SerializeField]
        private GameObject _content;

        [Tooltip("Rival's name and current bundle.")]
        [SerializeField]
        private TMP_Text _name;

        [Tooltip("Rival's portrait, with no health or hostility controls.")]
        [SerializeField]
        private Image _portrait;

        [Tooltip("Three ordered intent displays. Unused slots are hidden.")]
        [SerializeField]
        private EnemyIntentDisplay[] _intents;

        [Tooltip("Execution order and locked audience targets for each move.")]
        [SerializeField]
        private TMP_Text[] _orderLabels;

        /// <summary>The rival's figure: where his attack VFX start, and what lunges.</summary>
        public RectTransform Anchor => _portrait != null ? _portrait.rectTransform : null;

        private Image _outline;

        #region Reading
        public bool CanRead => Battle?.Boss != null && _portrait != null && _portrait.isActiveAndEnabled;

        public string ReadName => Battle?.Boss != null ? Battle.Boss.Data.DisplayName : string.Empty;

        public RectTransform ReadAnchor => Anchor;

        public List<(string title, string description)> ReadOut() => FigureReading.Statuses(Battle?.Boss?.StatusEffects);

        public void SetRead(bool read) { } // no chip row to unfold: this read-out is the only place his statuses show

        protected override void LateUpdate()
        {
            base.LateUpdate();
            FigureFx.ShowOutline(ref _outline, _portrait, ReferenceEquals(FigureReading.Current, this));
        }
        #endregion

        private void OnEnable()
        {
            On<BattleStartedEvent>(OnBattleStarted);
            On<BossIntentsDeclaredEvent>(OnDeclared);
            On<BossActingEvent>(OnActing);
            OnLatchMoved(RefreshIntents);
        }

        // Re-reads the numbers of the moves still to come.
        private void RefreshIntents()
        {
            if (Battle?.Boss == null)
                return;
            foreach (var intent in _intents)
                if (intent.CurrentMove != null)
                    intent.ShowIntent(
                        intent.CurrentMove,
                        Battle.Boss.StatusEffects,
                        Battle.PlayerStatusEffects,
                        Battle.EnemyLatch
                    );
        }

        private void OnBattleStarted(BattleStartedEvent evt)
        {
            if (_content == null)
                return;

            _content.SetActive(evt.Setup.boss != null);
            if (evt.Setup.boss == null)
                return;

            _name.text = $"BOSS DEBATE — {evt.Setup.boss.DisplayName}";
            _portrait.sprite = evt.Setup.boss.Portrait;
            _portrait.enabled = _portrait.sprite != null;
            foreach (var intent in _intents)
                intent.ShowIntent(null);
        }

        private void OnDeclared(BossIntentsDeclaredEvent evt)
        {
            if (Battle == null || evt.Boss != Battle.Boss)
                return;

            _name.text = $"{evt.Boss.Data.DisplayName} — {evt.Boss.BundleName}";
            for (int i = 0; i < _intents.Length; i++)
            {
                bool visible = i < evt.Boss.Intents.Count;
                _intents[i].gameObject.SetActive(visible);
                _orderLabels[i].gameObject.SetActive(visible);
                if (!visible)
                    continue;

                _intents[i]
                    .ShowIntent(
                        evt.Boss.Intents[i],
                        evt.Boss.StatusEffects,
                        Battle.PlayerStatusEffects,
                        Battle.EnemyLatch
                    );
                UITween.PopIn(_intents[i], i * 0.08f); // in execution order, top first
                string label = $"{i + 1}.";
                var targets = evt.Boss.GetAudienceTargets(i);
                if (targets != null)
                    foreach (var target in targets.Values)
                        label +=
                            target >= 0 && target < Battle.Enemies.Count
                                ? $" → {Battle.Enemies[target].EnemyData.EnemyName}"
                                : " → no eligible audience";
                _orderLabels[i].text = label;
            }
        }

        private void OnActing(BossActingEvent evt)
        {
            if (Battle == null || evt.Boss != Battle.Boss || evt.IntentIndex >= _intents.Length)
                return;

            _orderLabels[evt.IntentIndex].text += " — acting";
            _intents[evt.IntentIndex].ShowIntent(null);
        }
    }
}
