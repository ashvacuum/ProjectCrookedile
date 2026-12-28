using DG.Tweening;
using TMPro;
using UnityEngine;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Comic-book sound lettering drawn straight onto the scene, no bubble: a word pops up tilted, each letter bobs and
    /// twists on its own, and it either drifts off and fades (<see cref="Shout"/>) or flies at something and vanishes as
    /// it hits (<see cref="Throw"/>). Look only; the caller pools it and decides when there is something to shout.
    /// </summary>
    [RequireComponent(typeof(TMP_Text))]
    public class ComicShout : MonoBehaviour
    {
        [Tooltip("Seconds the word takes to pop up.")]
        [SerializeField]
        [Min(0.01f)]
        private float _popSeconds = 0.15f;

        [Tooltip("Seconds a shouted word stays before it fades.")]
        [SerializeField]
        [Min(0f)]
        private float _holdSeconds = 1.3f;

        [Tooltip("Seconds a shouted word takes to fade.")]
        [SerializeField]
        [Min(0f)]
        private float _fadeSeconds = 0.35f;

        [Tooltip("Canvas units a shouted word drifts: at most this far to either side, and this far up.")]
        [SerializeField]
        private Vector2 _drift = new Vector2(40f, 70f);

        [Tooltip("The word leans up to this many degrees either way.")]
        [SerializeField]
        [Range(0f, 45f)]
        private float _wordTilt = 14f;

        [Header("Letters")]
        [Tooltip("Canvas units each letter bobs up and down.")]
        [SerializeField]
        [Min(0f)]
        private float _letterBob = 7f;

        [Tooltip("Degrees each letter twists either way.")]
        [SerializeField]
        [Range(0f, 45f)]
        private float _letterTwist = 12f;

        [Tooltip("How fast the letters move, in radians a second.")]
        [SerializeField]
        private float _letterSpeed = 11f;

        [Tooltip("Drawings a second the letters move in, so they jump like hand-drawn animation. 0 = smooth.")]
        [SerializeField]
        [Min(0f)]
        private float _drawingsPerSecond = 12f;

        [Header("Throw")]
        [Tooltip("Size a thrown word pops up to, before it shrinks into the distance on its way.")]
        [SerializeField]
        [Min(0.1f)]
        private float _throwScale = 1.4f;

        // Text meshed at zero scale draws solid quads, so the pop starts above it.
        private const float StartScale = 0.3f;

        private TMP_Text _text;
        private float _phase;

        /// <summary>True from the call until the word is gone, its delay included.</summary>
        public bool IsUp => gameObject.activeSelf;

        private void Awake() => _text = GetComponent<TMP_Text>();

        /// <summary>Canvas units the word takes up at its normal size.</summary>
        public float WidthOf(string word) => _text.GetPreferredValues(word).x;

        /// <summary>The word pops up at <paramref name="from"/> (local to the parent), drifts upward and fades.</summary>
        public void Shout(string word, Color colour, Vector2 from, float delay)
        {
            Vector2 to = from + new Vector2(Random.Range(-_drift.x, _drift.x), _drift.y);
            float life = _popSeconds + _holdSeconds + _fadeSeconds;
            Begin(word, colour, from, delay, 1f)
                .Insert(delay, transform.DOLocalMove(to, life).SetEase(Ease.OutCubic))
                .Insert(delay + life - _fadeSeconds, DOTween.To(() => _text.alpha, a => _text.alpha = a, 0f, _fadeSeconds));
        }

        /// <summary>
        /// The word pops up at <paramref name="from"/> and hits <paramref name="target"/> (both local to the parent)
        /// <paramref name="seconds"/> after <paramref name="delay"/>.
        /// </summary>
        public void Throw(string word, Color colour, Vector2 from, Vector2 target, float delay, float seconds)
        {
            float flight = Mathf.Max(0.01f, seconds - _popSeconds);
            Begin(word, colour, from, delay, _throwScale)
                .Insert(delay + _popSeconds, transform.DOLocalMove(target, flight).SetEase(Ease.InQuad))
                .Insert(delay + _popSeconds, transform.DOScale(0.6f, flight).SetEase(Ease.InQuad));
        }

        private Sequence Begin(string word, Color colour, Vector2 from, float delay, float scale)
        {
            gameObject.SetActive(true);
            DOTween.Kill(gameObject);
            _phase = Random.Range(0f, 10f);
            _text.text = word;
            _text.color = new Color(colour.r, colour.g, colour.b, 0f);
            transform.localPosition = from;
            transform.localScale = Vector3.one * StartScale;
            transform.localEulerAngles = new Vector3(0f, 0f, Random.Range(-_wordTilt, _wordTilt));
            return DOTween
                .Sequence()
                .SetTarget(gameObject)
                .SetLink(gameObject)
                .InsertCallback(delay, () => _text.alpha = 1f)
                .Insert(delay, transform.DOScale(scale, _popSeconds).SetEase(Ease.OutBack))
                .OnComplete(() => gameObject.SetActive(false));
        }

        // Moves each letter's quad about its own middle.
        // ponytail: rebuilds the word's mesh every frame. Fine for a handful of short words; keep the unmoved vertices
        // and reuse them if many ever show at once.
        private void LateUpdate()
        {
            if (_text.alpha <= 0f)
                return;
            float time = _drawingsPerSecond > 0f ? Mathf.Floor(Time.time * _drawingsPerSecond) / _drawingsPerSecond : Time.time;
            _text.ForceMeshUpdate();
            var info = _text.textInfo;
            for (int i = 0; i < info.characterCount; i++)
            {
                var letter = info.characterInfo[i];
                if (!letter.isVisible)
                    continue;
                var vertices = info.meshInfo[letter.materialReferenceIndex].vertices;
                int first = letter.vertexIndex;
                Vector3 middle = (vertices[first] + vertices[first + 2]) * 0.5f;
                float phase = _phase + time * _letterSpeed + i * 1.7f;
                var bob = new Vector3(0f, Mathf.Sin(phase) * _letterBob, 0f);
                var twist = Quaternion.Euler(0f, 0f, Mathf.Cos(phase * 0.8f) * _letterTwist);
                for (int v = first; v < first + 4; v++)
                    vertices[v] = middle + bob + twist * (vertices[v] - middle);
            }
            _text.UpdateVertexData(TMP_VertexDataUpdateFlags.Vertices);
        }
    }
}
