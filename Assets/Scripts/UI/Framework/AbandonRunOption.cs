using Crookedile.Data;
using Crookedile.Data.Save;
using Crookedile.Utilities;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI
{
    /// <summary>
    /// "Abandon run" for a pause menu: a copy of the menu's Save &amp; Quit button placed right after it. The first press
    /// arms it ("Confirm abandon"); the second ends the run as a loss and goes to its summary. It disarms when
    /// the menu closes. An abandoned run counts as lost, so abandoning never dodges a loss; the <c>saveabandon</c>
    /// cheat is the uncounted version.
    /// </summary>
    public sealed class AbandonRunOption : MonoBehaviour
    {
        private const string Label = "Abandon run";
        private const string ConfirmLabel = "Confirm abandon";

        private TMP_Text _label;
        private bool _armed;

        /// <summary>Adds the option after <paramref name="saveQuit"/>, in the same menu and style.</summary>
        public static AbandonRunOption AddAfter(Button saveQuit)
        {
            if (saveQuit == null)
                return null;
            var copy = Instantiate(saveQuit.gameObject, saveQuit.transform.parent, false);
            copy.name = Label;
            copy.transform.SetSiblingIndex(saveQuit.transform.GetSiblingIndex() + 1);
            var button = copy.GetComponent<Button>();
            button.onClick = new Button.ButtonClickedEvent(); // drop Save & Quit's own wiring
            var option = copy.AddComponent<AbandonRunOption>();
            option._label = copy.GetComponentInChildren<TMP_Text>(true);
            option.Disarm();
            button.onClick.AddListener(option.Press);
            return option;
        }

        private void OnDisable() => Disarm(); // the menu closed

        private void Press()
        {
            if (!_armed)
            {
                _armed = true;
                if (_label != null)
                    _label.text = ConfirmLabel;
                return;
            }
            bool campaign = RunState.Current?.IsCampaignRun == true;
            if (campaign)
                SaveSystem.EndRun(RunEnding.Abandoned);
            else
                RunState.Clear();
            GameLogger.LogInfo("Save", "Run abandoned by the player; counted as a loss.");
            SceneLoader.Instance?.LoadScene(campaign ? "campaign" : "title");
        }

        private void Disarm()
        {
            _armed = false;
            if (_label != null)
                _label.text = Label;
        }
    }
}
