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
    /// temper. Look only; the crowd changes nothing in the battle.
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

        private struct Member
        {
            public Image Image;
            public int Face;
            public float Temper;
        }

        private readonly List<Member> _crowd = new List<Member>();

        private void OnEnable()
        {
            On<BattleStartedEvent>(_ => Build());
            On<OpinionChangedEvent>(evt => SetMood(evt.MaxValue > 0 ? (float)evt.NewValue / evt.MaxValue : 0.5f));
            if (_crowd.Count == 0)
                Build();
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

        private void SetMood(float opinion, bool hop = true)
        {
            foreach (var member in _crowd)
            {
                if (member.Image == null)
                    continue;
                var face = _faces[member.Face];
                float feel = opinion + member.Temper;
                Sprite sprite =
                    feel >= _cheerAbove ? face.Cheer
                    : feel < _angryBelow ? face.Angry
                    : face.Neutral;
                if (sprite == null || sprite == member.Image.sprite)
                    continue;
                member.Image.sprite = sprite;
                if (!hop || _hop <= 0f)
                    continue;
                var rect = member.Image.rectTransform;
                rect.DOComplete();
                rect.DOPunchAnchorPos(Vector2.up * _hop, 0.3f, 4, 0.5f).SetDelay(Random.Range(0f, 0.25f)).SetLink(member.Image.gameObject);
            }
        }
    }
}
