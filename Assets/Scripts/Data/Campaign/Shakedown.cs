using System;
using System.Collections.Generic;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    /// <summary>
    /// Someone who takes advantage of a candidate with Scandals. When the player arrives at one of its places, its
    /// event may open first, and the visit they came for waits behind it (<c>RunState.RollShakedown</c>). The odds
    /// are shared by every shakedown and rise with each Scandal carried (<c>OutreachConfig.ShakedownChance</c>).
    /// </summary>
    [Serializable]
    public class Shakedown
    {
        [Tooltip("Opens before the visit. Give it an option that costs no Funds, so a broke player can always answer.")]
        [SerializeField]
        private EventEncounterData _event;

        [Tooltip("The exact stops it waits at. These come before any shakedown that covers a whole district.")]
        [SerializeField]
        private List<EncounterData> _stops = new List<EncounterData>();

        [Tooltip("Districts where it can wait at any stop.")]
        [SerializeField]
        private List<DistrictData> _districts = new List<DistrictData>();

        [Tooltip("The blackmailer is one of the player's own recruited allies. Never happens to a player without one.")]
        [SerializeField]
        private bool _byAlly;

        [Tooltip("Happens at most once a run.")]
        [SerializeField]
        private bool _oncePerRun;

        public EventEncounterData Event => _event;
        public bool ByAlly => _byAlly;
        public bool OncePerRun => _oncePerRun;

        public bool WaitsAt(EncounterData stop) => stop != null && _stops.Contains(stop);

        public bool WaitsIn(DistrictData district) => district != null && _districts.Contains(district);
    }
}
