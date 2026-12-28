using System;
using Crookedile.Gameplay.Battle;
using Crookedile.Utilities;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;

namespace Crookedile.UI.Battle
{
    /// <summary>
    /// Opens a battle by showing what the player's standing in the district is worth: the district backs them or is
    /// against them, and the Opinion Meter moves by it. A district with no opinion of them says nothing.
    /// </summary>
    public class CommunityBannerUI : BattleBannerUI
    {
        [Tooltip("The Opinion Meter that moves once the banner is up.")]
        [SerializeField]
        private OpinionMeterUI _meter;

        [Tooltip("The district's icon, beside the strip's text.")]
        [SerializeField]
        private Image _icon;

        [Header("Ahead")]
        [SerializeField]
        private string _backedWords = "HOME CROWD!";

        [SerializeField]
        private Color _backedColor = new Color(0.62f, 0.95f, 0.36f);

        [Header("Behind")]
        [SerializeField]
        private string _againstWords = "TOUGH CROWD!";

        [SerializeField]
        private Color _againstColor = new Color(1f, 0.38f, 0.3f);

        [Header("Timing")]
        [Tooltip("Seconds after the loading screen opens before the lettering, so the HUD has slid in.")]
        [SerializeField]
        [Min(0f)]
        private float _delay = 0.9f;

        [Tooltip("Seconds from the lettering to the meter moving.")]
        [SerializeField]
        [Min(0f)]
        private float _countDelay = 0.6f;

        private void OnEnable()
        {
            On<BattleStartedEvent>(evt =>
            {
                Hide();
                if (evt.Setup != null && evt.Setup.communityOpinion != 0)
                    Open(evt.Setup).Forget();
            });
            On<BattleEndedEvent>(_ => Hide());
        }

        private async UniTaskVoid Open(BattleSetup setup)
        {
            var token = this.GetCancellationTokenOnDestroy();
            await UniTask.WaitUntil(
                () => SceneLoader.Instance == null || !SceneLoader.Instance.IsCovered,
                cancellationToken: token
            );
            bool backed = setup.communityOpinion > 0;
            _icon.sprite = setup.district != null ? setup.district.Icon : null;
            _icon.gameObject.SetActive(_icon.sprite != null);
            Announce(
                backed ? _backedWords : _againstWords,
                backed ? _backedColor : _againstColor,
                setup.CommunityLine,
                _delay
            );
            await UniTask.Delay(TimeSpan.FromSeconds(_delay + _countDelay), cancellationToken: token);
            _meter.CountHeadStart();
        }
    }
}
