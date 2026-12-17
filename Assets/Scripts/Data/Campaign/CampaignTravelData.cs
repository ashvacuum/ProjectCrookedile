using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    [CreateAssetMenu(menuName = "Crookedile/Campaign/Travel Network", fileName = "Campaign Travel")]
    public class CampaignTravelData : ScriptableObject
    {
        public const int MINUTES_PER_HOUR = 60;
        public const int MINUTES_PER_DAY = 1440;
        public const int DEFAULT_START_MINUTE = 480;

        [Tooltip(
            "District where each day begins. Returning to HQ overnight costs no daytime minutes."
        )]
        [Required]
        [InlineEditor]
        [SerializeField]
        private DistrictData _headquarters;

        [Tooltip(
            "Clock minute at the start of each day: 480 = 08:00. The Hours budget still sets day length."
        )]
        [Range(0, MINUTES_PER_DAY - 1)]
        [SerializeField]
        private int _dayStartMinute = DEFAULT_START_MINUTE;

        [Tooltip(
            "Chance each day is rainy (0-1). Rolled from the run seed and day, so a run replays its weather."
        )]
        [Range(0f, 1f)]
        [SerializeField]
        private float _rainyDayChance = 0.25f;

        [Tooltip("Fewest districts a rainy day covers.")]
        [MinValue(1)]
        [SerializeField]
        private int _rainyDistrictsMin = 1;

        [Tooltip("Most districts a rainy day covers (capped at the network's district count).")]
        [MinValue(1)]
        [SerializeField]
        private int _rainyDistrictsMax = 3;

        [Tooltip(
            "Travel multiplier all day on a road with either end in a rainy district. The larger of this and the road's traffic wins."
        )]
        [Range(1f, 5f)]
        [SerializeField]
        private float _rainMultiplier = 1.5f;

        [Tooltip(
            "Extra multiplier applied to road travel after traffic and weather. Raise this to make every trip use more of the day."
        )]
        [Min(1f)]
        [SerializeField]
        private float _travelCostMultiplier = 2f;

        [Tooltip("Road connections between districts. Unconnected districts cannot be visited.")]
        [SerializeField]
        private List<Road> _roads = new List<Road>();

        public IReadOnlyList<Road> Roads
        {
            get { return _roads; }
        }

        public DistrictData Headquarters
        {
            get { return _headquarters; }
        }

        public int DayStartMinute
        {
            get { return Mathf.Clamp(_dayStartMinute, 0, MINUTES_PER_DAY - 1); }
        }

        public float TravelCostMultiplier => Mathf.Max(1f, _travelCostMultiplier);

        /// <summary>
        /// The districts it rains on all day: a pure function of the run seed and day on a stream of its own, so it
        /// never shifts encounter draws and needs no save field. Empty on a dry day.
        /// </summary>
        public HashSet<DistrictData> RainyDistricts(int runSeed, int day)
        {
            var rainy = new HashSet<DistrictData>();
            var rng = new Save.RunRng(unchecked(runSeed * 486187739 + day * 16777619 + 0x5241494E));
            if (rng.NextDouble() >= _rainyDayChance)
            {
                return rainy;
            }

            List<DistrictData> districts = Districts();
            int max = Mathf.Min(Mathf.Max(_rainyDistrictsMin, _rainyDistrictsMax), districts.Count);
            int count = rng.Next(Mathf.Min(_rainyDistrictsMin, max), max + 1);
            while (rainy.Count < count)
            {
                rainy.Add(districts[rng.Next(districts.Count)]);
            }

            return rainy;
        }

        // Every district on the network, once each: HQ first, then road endpoints in road order. The order is stable, so
        // a seeded placement of these districts replays.
        public List<DistrictData> Districts()
        {
            var districts = new List<DistrictData>();
            void Add(DistrictData district)
            {
                if (district != null && !districts.Contains(district))
                {
                    districts.Add(district);
                }
            }

            Add(_headquarters);
            foreach (Road road in _roads)
            {
                Add(road.From);
                Add(road.To);
            }

            return districts;
        }

        [Serializable]
        public class Road
        {
            [Tooltip("Road origin district.")]
            [Required]
            [InlineEditor]
            [SerializeField]
            private DistrictData _from;

            [Tooltip("Road destination district.")]
            [Required]
            [InlineEditor]
            [SerializeField]
            private DistrictData _to;

            [Tooltip(
                "Allow travel in both directions using the same duration and traffic schedule."
            )]
            [SerializeField]
            private bool _bidirectional = true;

            [Tooltip("Travel minutes with clear traffic.")]
            [Range(1, MINUTES_PER_DAY)]
            [SerializeField]
            private int _baseMinutes = 15;

            [Tooltip("Daily traffic windows. Overlapping windows use the highest multiplier.")]
            [SerializeField]
            private List<TrafficWindow> _traffic = new List<TrafficWindow>();

            public DistrictData From
            {
                get { return _from; }
            }
            public DistrictData To
            {
                get { return _to; }
            }
            public bool Bidirectional
            {
                get { return _bidirectional; }
            }

            public DistrictData DestinationFrom(DistrictData district)
            {
                if (district == _from)
                {
                    return _to;
                }

                return _bidirectional && district == _to ? _from : null;
            }

            public int BaseMinutes
            {
                get { return Mathf.Clamp(_baseMinutes, 1, MINUTES_PER_DAY); }
            }

            /// <summary>
            /// Travel minutes leaving at <paramref name="departureMinute"/>. A road touching a district in
            /// <paramref name="rainy"/> takes <paramref name="rainMultiplier"/> if it beats the traffic.
            /// </summary>
            public int MinutesAt(
                int departureMinute,
                ICollection<DistrictData> rainy = null,
                float rainMultiplier = 1f,
                float travelCostMultiplier = 1f
            )
            {
                float multiplier =
                    rainy != null && (rainy.Contains(_from) || rainy.Contains(_to))
                        ? Mathf.Clamp(rainMultiplier, 1f, 5f)
                        : 1f;
                foreach (var window in _traffic)
                {
                    if (window != null)
                    {
                        multiplier = Mathf.Max(multiplier, window.MultiplierAt(departureMinute));
                    }
                }

                return Mathf.CeilToInt(
                    BaseMinutes * multiplier * Mathf.Max(1f, travelCostMultiplier)
                );
            }
        }

        [Serializable]
        public class TrafficWindow
        {
            [Tooltip("Inclusive start minute, e.g. 420 = 07:00.")]
            [Range(0, MINUTES_PER_DAY - 1)]
            [SerializeField]
            private int _startMinute = 420;

            [Tooltip(
                "Exclusive end minute, e.g. 540 = 09:00. Must be later than start; split overnight windows."
            )]
            [Range(1, MINUTES_PER_DAY)]
            [ValidateInput(
                "@_endMinute > _startMinute",
                "Traffic window must end after it starts."
            )]
            [SerializeField]
            private int _endMinute = 540;

            [Tooltip(
                "Travel duration multiplier during this window: 1 = clear, 2 = twice as long."
            )]
            [Range(1f, 5f)]
            [SerializeField]
            private float _multiplier = 2f;

            internal float MultiplierAt(int minute)
            {
                return minute >= _startMinute && minute < _endMinute
                    ? Mathf.Clamp(_multiplier, 1f, 5f)
                    : 1f;
            }
        }

        public static string FormatTime(int minute)
        {
            return $"{minute / MINUTES_PER_HOUR:00}:{minute % MINUTES_PER_HOUR:00}";
        }

        /// <summary>The player-facing clock: "2:00 PM", with midnight as "12:00 AM".</summary>
        public static string FormatClock(int minute)
        {
            int hour = minute / MINUTES_PER_HOUR % 24;
            int twelve = hour % 12 == 0 ? 12 : hour % 12;
            return $"{twelve}:{minute % MINUTES_PER_HOUR:00} {(hour < 12 ? "AM" : "PM")}";
        }

        public bool TryGetTravel(
            DistrictData from,
            DistrictData to,
            int departureMinute,
            out int travelMinutes,
            out int clearMinutes,
            List<Road> route = null,
            ICollection<DistrictData> rainy = null
        )
        {
            travelMinutes = 0;
            clearMinutes = 0;
            route?.Clear();
            if (from == null || to == null)
            {
                return false;
            }

            var distances = new Dictionary<DistrictData, int> { { from, 0 } };
            var clearDistances = new Dictionary<DistrictData, int> { { from, 0 } };
            var visited = new HashSet<DistrictData>();
            var predecessors = route != null ? new Dictionary<DistrictData, Road>() : null;

            // ponytail: district-scale Dijkstra with a departure-time traffic snapshot; use indexed adjacency for large networks.
            while (true)
            {
                DistrictData nearest = null;
                int shortest = int.MaxValue;
                foreach (var pair in distances)
                {
                    if (!visited.Contains(pair.Key) && pair.Value < shortest)
                    {
                        nearest = pair.Key;
                        shortest = pair.Value;
                    }
                }

                if (nearest == null)
                {
                    return false;
                }

                if (nearest == to)
                {
                    travelMinutes = shortest;
                    clearMinutes = clearDistances[nearest];
                    if (route != null)
                    {
                        var cursor = to;
                        while (cursor != from)
                        {
                            var road = predecessors[cursor];
                            route.Add(road);
                            cursor = road.To == cursor ? road.From : road.To;
                        }

                        route.Reverse();
                    }

                    return true;
                }

                visited.Add(nearest);
                foreach (var road in _roads)
                {
                    if (road == null)
                    {
                        continue;
                    }

                    var next = road.DestinationFrom(nearest);
                    if (next == null || visited.Contains(next))
                    {
                        continue;
                    }

                    int candidate =
                        shortest
                        + road.MinutesAt(
                            departureMinute,
                            rainy,
                            _rainMultiplier,
                            _travelCostMultiplier
                        );
                    if (!distances.TryGetValue(next, out int previous) || candidate < previous)
                    {
                        distances[next] = candidate;
                        clearDistances[next] = clearDistances[nearest] + road.BaseMinutes;
                        if (predecessors != null)
                        {
                            predecessors[next] = road;
                        }
                    }
                }
            }
        }
    }
}
