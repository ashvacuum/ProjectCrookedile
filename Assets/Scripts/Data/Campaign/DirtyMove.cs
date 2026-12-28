using System;
using System.Collections.Generic;
using Sirenix.OdinInspector;
using UnityEngine;

namespace Crookedile.Data.Campaign
{
    /// <summary>
    /// Something crooked the player can do from the map in the district they are in: it may cost Funds, and everything
    /// it does, the Scandal it leaves in the deck included, is in its outcomes. Each works once a day.
    /// </summary>
    [Serializable]
    public class DirtyMove
    {
        [Tooltip("What the button says. Also how a save remembers the move was done today, so keep names different.")]
        [SerializeField]
        private string _name;

        [Tooltip("What the player reads once it's done.")]
        [TextArea(1, 3)]
        [SerializeField]
        private string _result;

        [Tooltip("Funds it costs. 0 = free.")]
        [MinValue(0)]
        [SerializeField]
        private int _price;

        [Tooltip("What it does, in order. Add a Gain Card with a Scandal: that is what makes it dirty.")]
        [SerializeReference]
        [SerializeField]
        private List<RunOutcome> _outcomes = new List<RunOutcome>();

        public DirtyMove() { }

        public DirtyMove(string name, int price, params RunOutcome[] outcomes)
        {
            _name = name;
            _price = price;
            _outcomes.AddRange(outcomes);
        }

        public string Name => _name;
        public string Result => _result;
        public int Price => _price;
        public IReadOnlyList<RunOutcome> Outcomes => _outcomes;
    }
}
