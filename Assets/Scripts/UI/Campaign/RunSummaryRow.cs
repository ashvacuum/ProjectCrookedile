using System;
using TMPro;
using UnityEngine;

namespace Crookedile.UI.Campaign
{
    /// <summary>One count on the run summary: its name and a number that counts up from 0. Look only.</summary>
    public class RunSummaryRow : MonoBehaviour
    {
        [SerializeField]
        private TMP_Text _label;

        [SerializeField]
        private TMP_Text _value;

        public void Show(string label, int value, Func<int, string> format, float seconds, float delay)
        {
            _label.text = label;
            UITween.Count(_value, 0, value, seconds, format, delay);
        }
    }
}
