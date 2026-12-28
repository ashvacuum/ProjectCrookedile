using System;
using System.Collections.Generic;
using Crookedile.Data;
using Crookedile.Gameplay.Battle;
using DG.Tweening;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// The packed gallery behind the enemies: rows of audience busts seen from the stage, each row higher, smaller and
    /// darker than the one in front until the back rows are silhouettes, bent into an arc around the stage. Members look
    /// toward the centre, the encounter's crowd size decides how many seats are filled, front first, and each
    /// wears the face the Opinion Meter earns: cheering when it is high, angry when it is low, give or take their own
    /// temper. While the room is an echo chamber they are all angry and heckle in loose comic lettering; nothing else
    /// makes the gallery shout, so lettering there always means that rule. Look only; the crowd changes nothing in the
    /// battle.
    /// </summary>
    public class CrowdStripUI : BattlePanel
    {
        [Serializable]
        private struct CrowdFace
        {
            [Tooltip("The face when Opinion is high.")]
            public Sprite Cheer;

            [Tooltip("The face in between.")]
            public Sprite Neutral;

            [Tooltip("The face when Opinion is low.")]
            public Sprite Angry;
        }

        [Tooltip("Every audience animal, three faces each. Members are drawn from these at random.")]
        [SerializeField]
        private List<CrowdFace> _faces = new List<CrowdFace>();

        [Tooltip("Where the members are spawned. Put anything drawn in front of the crowd (a rail) after it.")]
        [SerializeField]
        private RectTransform _members;

        [Header("Layout")]
        [Tooltip("Rows of audience, front to back.")]
        [SerializeField]
        [Min(1)]
        private int _rows = 5;

        [Tooltip("Height of a front-row member, in canvas units.")]
        [SerializeField]
        [Min(1f)]
        private float _frontHeight = 170f;

        [Tooltip("Each row back is this much the size of the row in front.")]
        [SerializeField]
        [Range(0.5f, 1f)]
        private float _rowScale = 0.86f;

        [Tooltip("Each row back rises this share of its own height, so only its top shows over the row in front.")]
        [SerializeField]
        [Range(0.1f, 1f)]
        private float _rowRise = 0.4f;

        [Tooltip("Members' spacing as a share of their width; under 1 packs them shoulder over shoulder.")]
        [SerializeField]
        [Range(0.3f, 1.5f)]
        private float _spacing = 0.62f;

        [Tooltip("Random nudge of each member, as a share of their size, so rows don't read as a grid.")]
        [SerializeField]
        [Range(0f, 0.5f)]
        private float _jitter = 0.12f;

        [Tooltip("Canvas units the ends of every row rise above its middle, bending the gallery into an arc around the stage. 0 = straight rows.")]
        [SerializeField]
        private float _curve = 140f;

        [Tooltip("Members at the ends of the arc are this much their row's size: over 1, as the sides of the gallery come nearer the stage.")]
        [SerializeField]
        [Range(0.5f, 1.5f)]
        private float _endScale = 1.15f;

        [Tooltip("Where the rail along the front row is built, one piece per front seat so it follows the arc. Draw it after the members.")]
        [SerializeField]
        private RectTransform _rail;

        [Tooltip("Height of the rail in front of the front row, in canvas units at the middle of the arc.")]
        [SerializeField]
        [Min(0f)]
        private float _railHeight = 36f;

        [Tooltip("The rail's colour.")]
        [SerializeField]
        private Color _railColour = new Color(0.36f, 0.22f, 0.14f, 1f);

        [Tooltip("The faces are drawn looking right. Members left of centre keep that; members right of it are mirrored, so the whole gallery looks at the stage.")]
        [SerializeField]
        private bool _artFacesRight = true;

        [Header("Depth")]
        [Tooltip("Front rows drawn in full colour before the fade to silhouette begins.")]
        [SerializeField]
        [Min(0)]
        private int _colourRows = 2;

        [Tooltip("Back rows drawn as pure silhouettes. Rows between these and the colour rows fade from one to the other.")]
        [SerializeField]
        [Min(0)]
        private int _silhouetteRows = 3;

        [Tooltip("The silhouette colour the back rows are tinted to.")]
        [SerializeField]
        private Color _silhouette = new Color(0.17f, 0.11f, 0.1f, 1f);

        [Header("Mood")]
        [Tooltip("Share of the Opinion Meter above which a member cheers.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _cheerAbove = 0.6f;

        [Tooltip("Share of the Opinion Meter below which a member turns angry.")]
        [SerializeField]
        [Range(0f, 1f)]
        private float _angryBelow = 0.35f;

        [Tooltip("How far each member's temper shifts those lines, so the crowd turns a few at a time.")]
        [SerializeField]
        [Range(0f, 0.5f)]
        private float _temper = 0.15f;

        [Tooltip("Pixels a member hops when their face changes. 0 = no hop.")]
        [SerializeField]
        [Min(0f)]
        private float _hop = 10f;

        [Header("Echo chamber")]
        [Tooltip("The lettering a member heckles in while the room is an echo chamber. None = the crowd only looks angry.")]
        [SerializeField]
        private ComicShout _shout;

        [Tooltip("Where the lettering is spawned. Draw it right after the crowd, so the words stay behind the enemies.")]
        [SerializeField]
        private RectTransform _shouts;

        [Tooltip("Knows where the player, the enemies and a boss stand, so only a seat in clear view heckles.")]
        [SerializeField]
        private BattleUI _battleUI;

        [Tooltip("What the audience shouts: sounds and single letters, not sentences.")]
        [SerializeField]
        private List<string> _heckles = new List<string>
        {
            "BOOO!",
            "WEH!",
            "?!",
            "HAAA?!",
            "TSK!",
            "BOOOOO!",
            "HOY!",
            "!!!",
            "UGH!",
            "HMPH!",
            "?",
            "SUS!",
        };

        [Tooltip("The lettering's colours, picked at random.")]
        [SerializeField]
        private List<Color> _shoutColours = new List<Color>
        {
            new Color(1f, 0.82f, 0.25f),
            new Color(0.98f, 0.4f, 0.24f),
            new Color(1f, 0.95f, 0.85f),
        };

        [Tooltip("How many heckle at once when the echo chamber forms. How many hit the meter each turn is a rule (BattleManager).")]
        [SerializeField]
        [Min(1)]
        private int _heckleBurst = 3;

        [Tooltip("Seconds between the heckles of one burst.")]
        [SerializeField]
        [Min(0f)]
        private float _heckleStagger = 0.08f;

        [Tooltip("Seconds between single heckles for as long as the echo chamber lasts. 0 = only the bursts.")]
        [SerializeField]
        [Min(0f)]
        private float _heckleEvery = 1.5f;

        [Tooltip("Seconds a thrown heckle takes to reach the meter.")]
        [SerializeField]
        [Min(0.05f)]
        private float _throwSeconds = 0.45f;

        [Tooltip("Seconds between one thrown heckle and the next, so each hit on the meter is seen by itself.")]
        [SerializeField]
        [Min(0f)]
        private float _throwStagger = 0.2f;

        [Tooltip("Canvas units kept free of lettering at the top of the screen, for the meter and its labels.")]
        [SerializeField]
        [Min(0f)]
        private float _topMargin = 200f;

        // Random seats tried for one in clear view, when the figures hide most of the gallery.
        private const int SeatTries = 60;

        private struct Member
        {
            public Image Image;
            public int Face;
            public float Temper;
        }

        private readonly List<Member> _crowd = new List<Member>();
        private readonly List<ComicShout> _shoutPool = new List<ComicShout>();
        private readonly List<Rect> _covered = new List<Rect>();
        private bool _echoChamber;
        private float _opinion = 0.5f;
        private float _nextHeckle;
        private int _heckleIndex;

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ => Build());
            On<OpinionChangedEvent>(evt => SetMood(evt.MaxValue > 0 ? (float)evt.NewValue / evt.MaxValue : 0.5f));
            On<EchoChamberChangedEvent>(evt => SetEchoChamber(evt.Active));
            On<BattleEndedEvent>(_ => SetEchoChamber(false));
            if (_crowd.Count == 0)
                Build();
        }

        private void Update()
        {
            if (_echoChamber && _heckleEvery > 0f && Time.time >= _nextHeckle)
                Heckle(0f);
        }

        /// <summary>
        /// The audience throws one heckle for each hit at <paramref name="target"/> (world space);
        /// <paramref name="onLand"/> gets each hit as its heckle arrives.
        /// </summary>
        public void ThrowHeckles(Vector3 target, IReadOnlyList<int> hits, Action<int> onLand)
        {
            for (int i = 0; i < hits.Count; i++)
            {
                int hit = hits[i];
                float delay = i * _throwStagger;
                Heckle(delay, target);
                DOVirtual.DelayedCall(delay + _throwSeconds, () => onLand(hit), ignoreTimeScale: false).SetLink(gameObject);
            }
        }

        private void Build()
        {
            if (_members == null || _faces.Count == 0)
                return;
            foreach (Transform child in _members)
                Destroy(child.gameObject);
            if (_rail != null)
                foreach (Transform child in _rail)
                    Destroy(child.gameObject);
            _crowd.Clear();

            // The encounter sets how many turned up; front seats fill first. A battle outside a campaign is packed.
            float crowdSize = RunState.Current?.CurrentEncounter?.CrowdSize ?? 1f;
            float width = _members.rect.width;
            float x0 = _members.rect.xMin;
            float y = _members.rect.yMin;
            Sprite sample = _faces[0].Neutral;
            float aspect = sample != null ? sample.rect.width / sample.rect.height : 1f;

            // Back row first, so each row in front draws over it.
            var rows = new List<(float size, float y, float tint)>();
            float size = _frontHeight;
            for (int r = 0; r < _rows; r++)
            {
                int fade = Mathf.Max(1, _rows - _colourRows - _silhouetteRows + 1);
                rows.Add((size, y, Mathf.Clamp01((r - _colourRows + 1f) / fade)));
                y += size * _rowRise;
                size *= _rowScale;
            }

            for (int r = rows.Count - 1; r >= 0; r--)
            {
                var (h, rowY, tint) = rows[r];
                float w = h * aspect;
                float step = w * _spacing;
                int count = Mathf.CeilToInt(width / step) + 1;
                float offset = (r % 2) * step * 0.5f - step * 0.5f;
                Color colour = Color.Lerp(Color.white, _silhouette, tint);
                float filled = Mathf.Clamp01(crowdSize * _rows - r);
                for (int i = 0; i < count; i++)
                {
                    float seatX = x0 + offset + i * step;
                    float side = width > 0f ? Mathf.Clamp01(Mathf.Abs(seatX - _members.rect.center.x) / (width * 0.5f)) : 0f;
                    float arc = side * side;
                    float scale = Mathf.Lerp(1f, _endScale, arc);
                    float seatY = rowY + _curve * arc;
                    if (r == 0)
                    {
                        float half = width * 0.5f;
                        float slope = half > 0f ? 2f * _curve * (seatX - _members.rect.center.x) / (half * half) : 0f;
                        AddRail(seatX, seatY, step * scale * 1.2f, _railHeight * scale, Mathf.Atan(slope) * Mathf.Rad2Deg);
                    }
                    if (Random.value >= filled)
                        continue;
                    var go = new GameObject("Member", typeof(RectTransform), typeof(Image));
                    var rect = (RectTransform)go.transform;
                    rect.SetParent(_members, false);
                    rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
                    rect.pivot = new Vector2(0.5f, 0f);
                    float x = seatX + Random.Range(-_jitter, _jitter) * w;
                    rect.sizeDelta = new Vector2(w, h) * scale;
                    rect.anchoredPosition = new Vector2(x, seatY + Random.Range(-_jitter, _jitter) * h * 0.5f);
                    bool lookRight = x < _members.rect.center.x;
                    rect.localScale = new Vector3(lookRight == _artFacesRight ? 1f : -1f, 1f, 1f);
                    var image = go.GetComponent<Image>();
                    image.raycastTarget = false;
                    image.color = colour;
                    _crowd.Add(
                        new Member
                        {
                            Image = image,
                            Face = Random.Range(0, _faces.Count),
                            Temper = Random.Range(-_temper, _temper),
                        }
                    );
                }
            }

            var battle = Battle;
            _echoChamber = battle != null && battle.IsEchoChamber;
            _heckleIndex = _heckles.Count > 0 ? Random.Range(0, _heckles.Count) : 0;
            SetMood(battle != null && battle.MaxOpinion > 0 ? (float)battle.CurrentOpinion / battle.MaxOpinion : 0.5f, false);
        }

        private void AddRail(float x, float y, float width, float height, float angle)
        {
            if (_rail == null || height <= 0f)
                return;
            var rect = (RectTransform)new GameObject("Rail", typeof(RectTransform), typeof(Image)).transform;
            rect.SetParent(_rail, false);
            rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = new Vector2(x, y + height * 0.25f);
            rect.localEulerAngles = new Vector3(0f, 0f, angle);
            var image = rect.GetComponent<Image>();
            image.color = _railColour;
            image.raycastTarget = false;
        }

        private void SetEchoChamber(bool active)
        {
            if (active == _echoChamber)
                return;
            _echoChamber = active;
            SetMood(_opinion);
            for (int i = 0; active && i < _heckleBurst; i++)
                Heckle(i * _heckleStagger);
        }

        // One member in clear view shouts the next heckle, or throws it at a world-space target.
        private void Heckle(float delay, Vector3? target = null)
        {
            _nextHeckle = Time.time + delay + _heckleEvery;
            if (_shout == null || _shouts == null || _heckles.Count == 0 || _crowd.Count == 0)
                return;

            var canvas = (RectTransform)_shouts.GetComponentInParent<Canvas>().rootCanvas.transform;
            Rect view = LocalRect(canvas);
            view.yMax -= _topMargin;
            FindCovered(canvas);
            string word = _heckles[_heckleIndex++ % _heckles.Count];
            var shout = TakeShout();
            // A fifth wider than the word, for its tilt and bobbing letters.
            var size = new Vector2(shout.WidthOf(word) * 1.2f, ((RectTransform)shout.transform).sizeDelta.y);
            for (int i = 0; i < SeatTries * 2; i++)
            {
                var member = _crowd[Random.Range(0, _crowd.Count)];
                if (member.Image == null)
                    continue;
                Rect head = LocalRect(member.Image.rectTransform);
                var area = new Rect(head.center.x - size.x * 0.5f, head.center.y, size.x, head.height * 0.5f + size.y);
                if (area.xMin < view.xMin || area.xMax > view.xMax || area.yMax > view.yMax)
                    continue;
                // A throw always goes out: once enough seats were covered, it leaves from one of those.
                if (IsCovered(area) && (!target.HasValue || i < SeatTries))
                    continue;

                var from = new Vector2(head.center.x, head.yMax + size.y * 0.25f);
                Color colour = _shoutColours.Count > 0 ? _shoutColours[Random.Range(0, _shoutColours.Count)] : Color.white;
                if (target.HasValue)
                    shout.Throw(word, colour, from, _shouts.InverseTransformPoint(target.Value), delay, _throwSeconds);
                else
                    shout.Shout(word, colour, from, delay);
                Hop(member.Image, delay);
                return;
            }
        }

        private ComicShout TakeShout()
        {
            foreach (var shout in _shoutPool)
                if (!shout.IsUp)
                    return shout;
            var made = Instantiate(_shout, _shouts, false);
            made.gameObject.SetActive(false);
            _shoutPool.Add(made);
            return made;
        }

        // Everything a heckle must not sit on: the player, each enemy's seat, a boss, every declared move, and the
        // heckles still up. Seats rather than figures, whose frames are mostly empty and far wider than the enemy.
        private void FindCovered(RectTransform canvas)
        {
            _covered.Clear();
            foreach (var intent in canvas.GetComponentsInChildren<EnemyIntentDisplay>())
                Cover((RectTransform)intent.transform);
            foreach (var shout in _shoutPool)
                if (shout.IsUp)
                    _covered.Add(LocalRect((RectTransform)shout.transform));
            if (_battleUI == null)
                return;
            Cover(_battleUI.PlayerSlotTransform);
            Cover(_battleUI.BossTransform);
            for (int i = 0; Battle != null && i < Battle.Enemies.Count; i++)
                Cover(_battleUI.GetEnemySlotTransform(i));
        }

        private void Cover(RectTransform rect)
        {
            if (rect != null && rect.gameObject.activeInHierarchy)
                _covered.Add(LocalRect(rect));
        }

        private bool IsCovered(Rect area)
        {
            foreach (var rect in _covered)
                if (rect.Overlaps(area))
                    return true;
            return false;
        }

        private Rect LocalRect(RectTransform rect)
        {
            Vector2 a = _shouts.InverseTransformPoint(rect.TransformPoint(rect.rect.min));
            Vector2 b = _shouts.InverseTransformPoint(rect.TransformPoint(rect.rect.max));
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }

        private void SetMood(float opinion, bool hop = true)
        {
            _opinion = opinion;
            foreach (var member in _crowd)
            {
                if (member.Image == null)
                    continue;
                var face = _faces[member.Face];
                float feel = opinion + member.Temper;
                Sprite sprite =
                    _echoChamber ? face.Angry
                    : feel >= _cheerAbove ? face.Cheer
                    : feel < _angryBelow ? face.Angry
                    : face.Neutral;
                if (sprite == null || sprite == member.Image.sprite)
                    continue;
                member.Image.sprite = sprite;
                if (hop)
                    Hop(member.Image, Random.Range(0f, 0.25f));
            }
        }

        private void Hop(Image member, float delay)
        {
            if (_hop <= 0f)
                return;
            var rect = member.rectTransform;
            rect.DOComplete();
            rect.DOPunchAnchorPos(Vector2.up * _hop, 0.3f, 4, 0.5f).SetDelay(delay).SetLink(member.gameObject);
        }
    }
}
