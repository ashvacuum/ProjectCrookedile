using System.Collections;
using System.Collections.Generic;
using System.Linq;
using Crookedile.Data;
using Crookedile.Data.Cards;
using Crookedile.Data.Enemy;
using Crookedile.Gameplay;
using Crookedile.Gameplay.Battle;
using Crookedile.UI.Battle;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.TestTools;
using static Crookedile.Tests.TestContent;

namespace Crookedile.Tests
{
    /// <summary>The Opinion Meter's opening: the battle's own start first, then what the district gave or took.</summary>
    public class CommunityOpeningTests
    {
        private readonly List<Object> _objects = new();

        [TearDown]
        public void TearDown()
        {
            foreach (var item in _objects)
                Object.DestroyImmediate(item);
            _objects.Clear();
        }

        [UnityTest]
        public IEnumerator TheMeterReadsTheBattlesOwnStartUntilTheDistrictIsCounted([Values(6, -6)] int community)
        {
            var bar = new GameObject("Bar", typeof(RectTransform));
            _objects.Add(bar);
            ((RectTransform)bar.transform).sizeDelta = new Vector2(400f, 30f);
            var root = new GameObject("Meter", typeof(RectTransform));
            _objects.Add(root);
            root.SetActive(false);
            var meter = root.AddComponent<OpinionMeterUI>();
            var value = new GameObject("Value").AddComponent<TextMeshProUGUI>();
            _objects.Add(value.gameObject);
            Set(meter, "_barContainer", bar.transform);
            Set(meter, "_valueText", value);
            Set(meter, "_ghostDuration", 0f);
            root.SetActive(true);

            var filler = Card(_objects, "Filler", CardType.Pressure, 1, Make<ApplyOpinionEffect>(("_amount", 1)));
            var enemy = ScriptableObject.CreateInstance<EnemyData>();
            _objects.Add(enemy);
            var host = new GameObject("Community opening test");
            _objects.Add(host);
            var battle = host.AddComponent<BattleManager>();
            battle.ConfigureForSimulation(System.Array.Empty<AllyData>());
            battle.StartBattle(
                new BattleSetup
                {
                    enemies = new List<EnemyData> { enemy },
                    playerDeck = Enumerable.Repeat(filler, 12).ToList(),
                    startingOpinion = 50 + community,
                    communityOpinion = community,
                    maxTurns = 20,
                }
            );
            float until = Time.realtimeSinceStartup + 10f;
            while (!battle.IsPlayerTurn && Time.realtimeSinceStartup < until)
                yield return null;
            yield return null;

            Assert.AreEqual(50 + community, battle.CurrentOpinion);
            Assert.AreEqual("50 / 100", value.text);

            meter.CountHeadStart();
            Assert.AreEqual($"{50 + community} / 100", value.text);

            meter.CountHeadStart();
            Assert.AreEqual($"{50 + community} / 100", value.text, "It only counts once.");
        }
    }
}
