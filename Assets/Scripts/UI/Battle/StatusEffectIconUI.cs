using Crookedile.Gameplay.Battle;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Displays a single active status effect as an icon pill.
    /// Placed on the <c>StatusEffectIconPrefab</c> and managed by <see cref="StatusEffectPanelUI"/>.
    ///
    /// Hovering the icon opens the shared <see cref="BattleTooltipUI"/> with the effect's
    /// name, description, and current stack count.
    ///
    /// The stack count badge (<see cref="_stackText"/>) is shown whenever stacks &gt; 1;
    /// hidden for single-stack effects to keep the icon clean.
    ///
    /// Setup: Assign <see cref="_icon"/> and <see cref="_stackText"/> (can be null) in the Inspector.
    /// </summary>
    public class StatusEffectIconUI : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField]
        private Image _icon;

        [SerializeField]
        private TMP_Text _stackText;

        private StatusBehavior _behavior; // the tooltip's name and text
        private int _currentStacks;

        #region Initialisation
        /// <summary>
        /// Full initialisation — sets the icon sprite, tint color, and initial stack count.
        /// Call once when the icon is first created for an effect.
        /// </summary>
        public void Setup(
            StatusBehavior behavior,
            Sprite icon,
            Color color,
            int stacks
        )
        {
            _behavior = behavior;

            if (_icon != null)
            {
                _icon.sprite = icon;
                _icon.color = color;
            }

            Refresh(stacks);
            UITween.PopIn(this);
        }

        /// <summary>
        /// Updates the stored stack count and refreshes the badge text.
        /// Badge is hidden when stacks == 1 (single-stack effects read cleaner without a number).
        /// </summary>
        public void Refresh(int stacks)
        {
            if (_currentStacks > 0 && stacks != _currentStacks)
                UITween.Punch(this, stacks > _currentStacks ? 0.3f : -0.2f);
            _currentStacks = stacks;

            if (_stackText != null)
            {
                _stackText.gameObject.SetActive(stacks > 1);
                _stackText.text = stacks.ToString();
            }
        }

        #endregion

        #region Pointer Events
        public void OnPointerEnter(PointerEventData _)
        {
            if (_behavior == null || BattleTooltipUI.Instance == null)
                return;

            BattleTooltipUI.Instance.Show(_behavior.DisplayName, _behavior.Describe(_currentStacks));
        }

        public void OnPointerExit(PointerEventData _)
        {
            BattleTooltipUI.Instance?.Hide();
        }
        #endregion
    }
}
