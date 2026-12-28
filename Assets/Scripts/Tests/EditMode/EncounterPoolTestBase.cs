using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Crookedile.Data;
using Crookedile.Data.Campaign;
using Crookedile.Gameplay.Campaign;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>Builds encounters, pools and runs in code, and cleans them up after each test.</summary>
    public abstract class EncounterPoolTestBase
    {
        private readonly List<ScriptableObject> _made = new List<ScriptableObject>();

        [SetUp]
        public void ClearRun() => RunState.Clear();

        [TearDown]
        public void DestroyMade()
        {
            RunState.Clear();
            foreach (var made in _made)
                Object.DestroyImmediate(made);
            _made.Clear();
        }

        protected static RunState Run(out CampaignController campaign, EncounterPoolData pool, int eventsPerDay = 5)
        {
            campaign = new CampaignController(pool, 3, _ => { }, eventsPerDay, saves: false);
            return RunState.Create(OriginType.FaithLeader, null, isCampaignRun: true, seed: 1);
        }

        protected T Make<T>(string name)
            where T : ScriptableObject
        {
            var made = ScriptableObject.CreateInstance<T>();
            _made.Add(made);
            made.name = name;
            return made;
        }

        protected T Stop<T>(string id, int opens = 0, int closes = 0)
            where T : EncounterData
        {
            var stop = Make<T>(id);
            Set(stop, "_id", id);
            Set(stop, "_openingMinute", opens);
            Set(stop, "_closingMinute", closes);
            return stop;
        }

        protected EncounterPoolData Pool(params EncounterPoolEntry[] rows)
        {
            var pool = ScriptableObject.CreateInstance<EncounterPoolData>();
            _made.Add(pool);
            Set(pool, "_entries", rows.ToList());
            return pool;
        }

        protected static EncounterPoolEntry Row(
            EncounterData encounter,
            bool late = false,
            bool guaranteed = false,
            float weight = 1f,
            bool oncePerRun = true
        )
        {
            var row = new EncounterPoolEntry();
            Set(row, "_encounter", encounter);
            Set(row, "_late", late);
            Set(row, "_guaranteed", guaranteed);
            Set(row, "_weight", weight);
            Set(row, "_oncePerRun", oncePerRun);
            return row;
        }

        protected static void Set(object target, string field, object value)
        {
            for (var type = target.GetType(); type != null; type = type.BaseType)
            {
                var info = type.GetField(field, BindingFlags.Instance | BindingFlags.NonPublic);
                if (info == null)
                    continue;
                info.SetValue(target, value);
                return;
            }
            Assert.Fail($"{target.GetType().Name} has no field {field}.");
        }
    }
}
