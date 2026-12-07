using System.Collections.Generic;
using Crookedile.Core;
using Crookedile.Data;
using Crookedile.Data.Save;
using NUnit.Framework;
using UnityEngine;

namespace Crookedile.Tests
{
    /// <summary>RunState's mutators publish one run event per change, and loading a save publishes none.</summary>
    public class RunEventsTests
    {
        private readonly List<string> _published = new List<string>();
        private RunState _run;
        private AllyData _ally;

        private void OnCredibility(RunCredibilityChangedEvent e) => _published.Add("credibility");

        private void OnFunds(RunFundsChangedEvent e) => _published.Add("funds");

        private void OnRecruited(AllyRecruitedEvent e) => _published.Add("recruited");

        private void OnLost(AllyLostEvent e) => _published.Add("lost");

        [SetUp]
        public void SetUp()
        {
            _run = RunState.Create(OriginType.FaithLeader, null);
            Assume.That(_run.MaxCredibility, Is.GreaterThan(20));
            _run.AdjustCredibility(-10);
            _ally = ScriptableObject.CreateInstance<AllyData>();
            EventBus.Subscribe<RunCredibilityChangedEvent>(OnCredibility);
            EventBus.Subscribe<RunFundsChangedEvent>(OnFunds);
            EventBus.Subscribe<AllyRecruitedEvent>(OnRecruited);
            EventBus.Subscribe<AllyLostEvent>(OnLost);
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.Unsubscribe<RunCredibilityChangedEvent>(OnCredibility);
            EventBus.Unsubscribe<RunFundsChangedEvent>(OnFunds);
            EventBus.Unsubscribe<AllyRecruitedEvent>(OnRecruited);
            EventBus.Unsubscribe<AllyLostEvent>(OnLost);
            UnityEngine.Object.DestroyImmediate(_ally);
            RunState.Clear();
        }

        [Test]
        public void EachChangePublishesExactlyOneEvent()
        {
            _run.RecruitAlly(_ally);
            _run.RemoveAlly(_ally);
            _run.AdjustCredibility(5);
            _run.AdjustFunds(3);

            CollectionAssert.AreEqual(new[] { "recruited", "lost", "credibility", "funds" }, _published);
        }

        [Test]
        public void NoChangePublishesNothing()
        {
            _run.RemoveAlly(_ally); // not held
            _run.AdjustCredibility(0);
            _run.AdjustFunds(-_run.Funds - 1);
            _published.Clear();
            _run.AdjustFunds(-1); // already at zero

            CollectionAssert.IsEmpty(_published);
        }

        [Test]
        public void LoadingASavePublishesNothing()
        {
            _run.RecruitAlly(_ally);
            var data = _run.ToSaveData();
            _published.Clear();

            RunState.Restore(data, SaveContent.Load(null), out _, out _);

            CollectionAssert.IsEmpty(_published);
        }
    }
}
