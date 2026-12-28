using System;
using Crookedile.Gameplay.Battle;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The hall behind the crowd: a wall, sunburst rays and a glow, drawn in white and grey by
    /// <c>tools/battle_backdrop.py</c>. Their colour is the room's mood (the share of the Opinion Meter, or an echo
    /// chamber), and whatever hits the room pushes them for a moment.
    /// </summary>
    public class BattleBackdropUI : BattlePanel
    {
        [Serializable]
        private struct Mood
        {
            [Tooltip("Colour of the wall at its brightest, along the top.")]
            public Color Wall;

            [Tooltip("Colour of the rays and the glow.")]
            public Color Light;

            [Tooltip("How strongly the rays show.")]
            [Range(0f, 1f)]
            public float Rays;

            [Tooltip("How strongly the glow shows.")]
            [Range(0f, 1f)]
            public float Glow;

            [Tooltip("Degrees a second the rays turn.")]
            public float Spin;

            public static Mood Blend(Mood a, Mood b, float t) =>
                new Mood
                {
                    Wall = Color.Lerp(a.Wall, b.Wall, t),
                    Light = Color.Lerp(a.Light, b.Light, t),
                    Rays = Mathf.Lerp(a.Rays, b.Rays, t),
                    Glow = Mathf.Lerp(a.Glow, b.Glow, t),
                    Spin = Mathf.Lerp(a.Spin, b.Spin, t),
                };
        }

        [Header("Layers")]
        [SerializeField]
        private Image _wall;

        [Tooltip("Turns about its own middle, so keep it square and large enough to cover the screen's corners.")]
        [SerializeField]
        private Image _rays;

        [SerializeField]
        private Image _glow;

        [Header("Mood")]
        [Tooltip("The room once Opinion has fallen to Losing At.")]
        [SerializeField]
        private Mood _losing = new Mood
        {
            Wall = new Color(0.23f, 0.26f, 0.41f),
            Light = new Color(0.59f, 0.67f, 0.92f),
            Rays = 0.025f,
            Glow = 0.05f,
            Spin = 0.5f,
        };

        [Tooltip("The room at the Opinion the battle started with.")]
        [SerializeField]
        private Mood _even = new Mood
        {
            Wall = new Color(0.38f, 0.21f, 0.24f),
            Light = new Color(1f, 0.73f, 0.38f),
            Rays = 0.03f,
            Glow = 0.12f,
            Spin = 1f,
        };

        [Tooltip("The room at Winning At or above.")]
        [SerializeField]
        private Mood _winning = new Mood
        {
            Wall = new Color(0.46f, 0.28f, 0.13f),
            Light = new Color(1f, 0.84f, 0.43f),
            Rays = 0.035f,
            Glow = 0.11f,
            Spin = 2f,
        };

        [Tooltip("The room while it is an echo chamber, whatever the meter says.")]
        [SerializeField]
        private Mood _echoChamber = new Mood
        {
            Wall = new Color(0.42f, 0.09f, 0.11f),
            Light = new Color(1f, 0.38f, 0.19f),
            Rays = 0.07f,
            Glow = 0.12f,
            Spin = 7f,
        };

        [Tooltip("Share of the starting Opinion left at which the room is fully in its losing mood.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _losingAt = 0.4f;

        [Tooltip("Share of the Opinion Meter at which the room is fully in its winning mood.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _winningAt = 0.8f;

        [Tooltip("Seconds the room takes to change its mood.")]
        [SerializeField]
        [Min(0f)]
        private float _moodSeconds = 1.2f;

        [Header("Reactions")]
        [Tooltip("The light a gain of Opinion throws.")]
        [SerializeField]
        private Color _gainColor = new Color(1f, 0.88f, 0.5f);

        [Tooltip("The light a loss of Opinion throws.")]
        [SerializeField]
        private Color _lossColor = new Color(1f, 0.25f, 0.18f);

        [Tooltip("Share of the Opinion Meter one change has to move for the strongest reaction.")]
        [SerializeField]
        [Range(0.01f, 1f)]
        private float _fullReactionShift = 0.15f;

        [Tooltip("Reaction when an enemy turns Hostile or Receptive. 1 = the strongest.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _stanceReaction = 0.45f;

        [Tooltip("Seconds the strongest reaction takes to fade.")]
        [SerializeField]
        [Min(0.1f)]
        private float _reactionSeconds = 0.8f;

        [Tooltip("How much of its light the strongest reaction throws on the wall.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _reactionOnWall = 0.12f;

        [Tooltip("What the strongest reaction adds to the rays and the glow.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _reactionLight = 0.1f;

        [Tooltip("Degrees a second the strongest reaction turns the rays: forward on a gain, back on a loss.")]
        [SerializeField]
        private float _reactionSpin = 45f;

        [Tooltip("How much the glow swells on the strongest reaction.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _reactionSwell = 0.2f;

        private float _share = 0.5f;
        private float _startShare = 0.5f;
        private bool _isEcho;
        private Mood _shown;

        // The reaction being shown: its strength fades to 0.
        private float _push;
        private Color _pushColor;
        private float _pushSpin;

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ => Settle());
            On<OpinionChangedEvent>(evt => _share = Share(evt.NewValue, evt.MaxValue));
            On<EchoChamberChangedEvent>(evt =>
            {
                _isEcho = evt.Active;
                Push(!evt.Active, 1f);
            });
            On<EnemyBecameHostileEvent>(_ => Push(false, _stanceReaction));
            On<EnemyBecameReceptiveEvent>(_ => Push(true, _stanceReaction));
            On<BattleEndedEvent>(evt =>
            {
                bool won = evt.Result != null && evt.Result.isVictory;
                _isEcho = false;
                _share = won ? 1f : 0f;
                Push(won, 1f);
            });
            Settle();
        }

        /// <summary>The room feels a change of Opinion of this size, when the meter shows it.</summary>
        public void React(int change, int maxOpinion)
        {
            if (change != 0 && maxOpinion > 0)
                Push(change > 0, Mathf.Lerp(0.3f, 1f, Mathf.Abs(change) / (maxOpinion * _fullReactionShift)));
        }

        // Hits in quick succession hold the light up instead of flashing it again.
        private void Push(bool good, float strength)
        {
            _push = Mathf.Max(_push, strength);
            _pushColor = good ? _gainColor : _lossColor;
            _pushSpin = good ? _reactionSpin : -_reactionSpin;
        }

        private static float Share(int opinion, int maxOpinion) => maxOpinion > 0 ? (float)opinion / maxOpinion : 0.5f;

        // Shows the battle's mood at once, without easing into it, and takes its Opinion as the start.
        private void Settle()
        {
            var battle = Battle;
            _isEcho = battle != null && battle.IsEchoChamber;
            _share = _startShare = battle != null ? Share(battle.CurrentOpinion, battle.MaxOpinion) : 0.5f;
            _push = 0f;
            _shown = Target();
            Show();
        }

        private Mood Target() =>
            _isEcho ? _echoChamber
            : _share < _startShare
                ? Mood.Blend(_even, _losing, Mathf.InverseLerp(_startShare, _startShare * _losingAt, _share))
            : Mood.Blend(_even, _winning, Mathf.InverseLerp(_startShare, Mathf.Max(_winningAt, _startShare), _share));

        private void Update()
        {
            float step = _moodSeconds > 0f ? 1f - Mathf.Exp(-3f * Time.deltaTime / _moodSeconds) : 1f;
            _shown = Mood.Blend(_shown, Target(), step);
            _push = Mathf.MoveTowards(_push, 0f, Time.deltaTime / _reactionSeconds);
            Show();
            if (_rays != null)
                _rays.rectTransform.Rotate(0f, 0f, -(_shown.Spin + _pushSpin * _push) * Time.deltaTime);
        }

        private void Show()
        {
            Color light = Color.Lerp(_shown.Light, _pushColor, _push);
            if (_wall != null)
                _wall.color = Color.Lerp(_shown.Wall, _pushColor, _push * _reactionOnWall);
            if (_rays != null)
                _rays.color = new Color(light.r, light.g, light.b, _shown.Rays + _push * _reactionLight);
            if (_glow == null)
                return;
            _glow.color = new Color(light.r, light.g, light.b, _shown.Glow + _push * _reactionLight);
            _glow.rectTransform.localScale = Vector3.one * (1f + _push * _reactionSwell);
        }
    }
}
