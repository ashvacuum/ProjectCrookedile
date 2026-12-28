using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    [CreateAssetMenu(menuName = "Crookedile/Campaign/District", fileName = "New District")]
    public class DistrictData : ScriptableObject
    {
        [Tooltip("District name shown in travel previews. Blank uses the asset name.")]
        [SerializeField]
        private string _displayName;

        [Tooltip("The district's icon on the map and in the Poll Ratings list.")]
        [SerializeField, PreviewField]
        private Sprite _icon;

        [Tooltip(
            "Position in the Encounter Designer district diagram. Negative coordinates use automatic placement."
        )]
        [SerializeField]
        private Vector2 _mapPosition = new Vector2(-1f, -1f);

        [Tooltip(
            "What the district looks like on each run's city and where it sits: its buildings, streets and placement rule. Several districts can share a type."
        )]
        [SerializeField, InlineEditor]
        private CityNeighbourhoodData _neighbourhood;

        [Tooltip(
            "A hero building model (such as a Tripo FBX) drawn in place of the building the district's marker stands on, fitted to its lot. Empty keeps the generated building."
        )]
        [SerializeField]
        private GameObject _heroBuilding;

        [Tooltip("Quarter turns about the vertical axis, to face the hero building's front toward the camera.")]
        [SerializeField, Range(0, 3)]
        private int _heroQuarterTurns;

        [Tooltip(
            "The local machine's grip: the Poll Rating it takes back each night in this district when you didn't visit that day. 0 = no machine here."
        )]
        [SerializeField, MinValue(0)]
        private int _machinePresence;

        public int MachinePresence => _machinePresence;

        public Sprite Icon => _icon;

        public GameObject HeroBuilding => _heroBuilding;
        public int HeroQuarterTurns => _heroQuarterTurns;

        public Vector2 MapPosition
        {
            get { return _mapPosition; }
        }

        // Null for a district with no look of its own: it still gets a marker, on the town around it.
        public CityNeighbourhoodData Neighbourhood => _neighbourhood;

        public string DisplayName
        {
            get { return string.IsNullOrWhiteSpace(_displayName) ? name : _displayName; }
        }
    }
}
