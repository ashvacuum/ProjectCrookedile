using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Campaign
{
    /// <summary>
    /// A reason a Poll Rating moved, as an icon: with a + or - badge on a district's row, or with its name in the
    /// popup's key.
    /// </summary>
    public class PollReasonIcon : MonoBehaviour
    {
        [SerializeField]
        private Image _icon;

        [Tooltip("The badge behind the + or -.")]
        [SerializeField]
        private Image _badge;

        [SerializeField]
        private TMP_Text _sign;

        [Tooltip("The reason's name, shown in the key only.")]
        [SerializeField]
        private TMP_Text _label;

        [SerializeField]
        private Color _wonColour = new Color(0.4f, 0.78f, 0.34f);

        [SerializeField]
        private Color _lostColour = new Color(0.93f, 0.34f, 0.28f);

        public void ShowChange(Sprite icon, int amount)
        {
            _icon.sprite = icon;
            _badge.color = amount < 0 ? _lostColour : _wonColour;
            _sign.text = amount < 0 ? "-" : "+";
            _label.gameObject.SetActive(false);
        }

        public void ShowKey(Sprite icon, string label)
        {
            _icon.sprite = icon;
            _badge.gameObject.SetActive(false);
            _label.text = label;
        }
    }
}
