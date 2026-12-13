using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Owns the victory and defeat panel GameObjects.
    ///
    /// The <see cref="OnContinueClicked"/> event fires when the player presses Continue
    /// on either face. <c>PostBattleFlow</c> opens this panel and runs what follows Continue.
    /// </summary>
    public class BattleResultPanel : UIView
    {
        /// <summary>The player must press Continue — ESC never dismisses the result.</summary>
        public override bool EscapeClosable => false;

        [Header("Result Panels")]
        [SerializeField]
        private GameObject victoryPanel;

        [SerializeField]
        private GameObject defeatPanel;

        [Header("Buttons")]
        [Tooltip(
            "Continue button shown inside the victory panel. Fires OnContinueClicked when pressed."
        )]
        [SerializeField]
        private Button _continueButton;

        [Tooltip("Continue button shown inside the defeat panel. Fires OnContinueClicked when pressed.")]
        [SerializeField]
        private Button _defeatContinueButton;

        #region Events
        /// <summary>Fired when the player presses Continue after a victory.</summary>
        public event Action OnContinueClicked;

        #endregion

        #region Lifecycle
        private void Awake()
        {
            _defeatContinueButton ??= defeatPanel != null
                ? defeatPanel.GetComponentInChildren<Button>(true)
                : null;
            _continueButton?.onClick.AddListener(ContinueClicked);
            _defeatContinueButton?.onClick.AddListener(ContinueClicked);
            HideFaces();
        }

        private void OnDestroy()
        {
            _continueButton?.onClick.RemoveListener(ContinueClicked);
            _defeatContinueButton?.onClick.RemoveListener(ContinueClicked);
        }

        #endregion

        #region Public API
        /// <summary>Opens the result popup showing the victory or defeat face.</summary>
        public void Show(bool isVictory)
        {
            if (victoryPanel != null)
                victoryPanel.SetActive(isVictory);
            if (defeatPanel != null)
                defeatPanel.SetActive(!isVictory);
            PushAsPopup();
            // Selected so a gamepad's Submit presses Continue; a mouse click works as before.
            Button continueButton = isVictory ? _continueButton : _defeatContinueButton;
            if (continueButton != null && continueButton.gameObject.activeInHierarchy)
                EventSystem.current?.SetSelectedGameObject(continueButton.gameObject);
        }

        /// <summary>Hides the popup and both faces.</summary>
        public override void Hide()
        {
            HideFaces();
            base.Hide();
        }

        private void HideFaces()
        {
            if (victoryPanel != null)
                victoryPanel.SetActive(false);
            if (defeatPanel != null)
                defeatPanel.SetActive(false);
        }

        private void ContinueClicked() => OnContinueClicked?.Invoke();
        #endregion
    }
}
