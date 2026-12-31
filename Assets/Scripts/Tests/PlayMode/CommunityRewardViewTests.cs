using System.Collections;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Data.Save;
using Crookedile.UI.Battle;
using Crookedile.UI.Campaign;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Crookedile.Tests
{
    /// <summary>A community reward is announced by its district levelling up before its pick opens.</summary>
    public class CommunityRewardViewTests : CampaignSceneTests
    {
        private const BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;

        [UnityTest]
        public IEnumerator ADistrictLevelsUpBeforeItsRewardIsPicked()
        {
            SaveSystem.StartNewRun(OriginType.FaithLeader, seed: 7, skipIntro: true);
            yield return SceneManager.LoadSceneAsync("campaign");
            var pins = Object.FindFirstObjectByType<LocationPinsView>();
            yield return Until(() => pins.HasPins);

            var run = RunState.Current;
            var fight = Resources
                .FindObjectsOfTypeAll<BattleEncounterData>()
                .First(battle => run.DistrictOf(battle) != null && run.CanInvestIn(run.DistrictOf(battle)));
            var district = run.DistrictOf(fight);
            run.SettleDebate(fight, won: true);
            var flow = Object.FindFirstObjectByType<CampaignFlow>();
            typeof(CampaignFlow).GetMethod("RefreshView", Private).Invoke(flow, null);

            var levelUp = Object.FindFirstObjectByType<CommunityRewardView>();
            Assert.IsNotNull(levelUp, "the level-up opens first");
            Assert.IsNull(Object.FindFirstObjectByType<CardPickerPanel>(), "the pick waits for it");
            Assert.AreEqual(district.DisplayName, Text(levelUp, "_title").text);
            var rewards = OutreachConfig.Current.CommunityRewards;
            Assert.AreEqual(rewards.Count, levelUp.GetComponentsInChildren<RewardStop>().Length, "every reward is on the bar");
            StringAssert.Contains(rewards[1].GetPlayerText(), Text(levelUp, "_next").text);

            var fill = (RectTransform)typeof(CommunityRewardView).GetField("_fill", Private).GetValue(levelUp);
            yield return Until(() => fill.anchorMax.x >= 0.99f / rewards.Count);
            Assert.AreEqual(1f / rewards.Count, fill.anchorMax.x, 0.01f, "the bar stops at the reward just earned");

            ((Button)typeof(CommunityRewardView).GetField("_chooseButton", Private).GetValue(levelUp)).onClick.Invoke();
            yield return Until(() => Object.FindFirstObjectByType<CardPickerPanel>() != null);
            var picker = Object.FindFirstObjectByType<CardPickerPanel>();
            Assert.IsNotNull(picker, "then the pick");
            var title = (TMP_Text)typeof(CardPickerPanel).GetField("titleText", Private).GetValue(picker);
            StringAssert.StartsWith(district.DisplayName, title.text);
            title.ForceMeshUpdate();
            Assert.LessOrEqual(title.textBounds.size.x, title.rectTransform.rect.width + 1f, "its title fits its window");
        }

        private static TMP_Text Text(CommunityRewardView view, string field) =>
            (TMP_Text)typeof(CommunityRewardView).GetField(field, Private).GetValue(view);
    }
}
