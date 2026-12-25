using System;
using System.Collections.Generic;
using Hamster.Game.Ads;
using NUnit.Framework;
using UniCore.Ads;

namespace Hamster.EditTests
{
    public class RewardedAdCycleTests
    {
        private readonly List<Action<ILoadedRewardedAd>> _loads = new List<Action<ILoadedRewardedAd>>();
        private readonly List<AdOutcome> _outcomes = new List<AdOutcome>();
        private double _now;
        private RewardedAdCycle _cycle;

        [SetUp]
        public void SetUp()
        {
            _loads.Clear();
            _outcomes.Clear();
            _now = 0;
            _cycle = new RewardedAdCycle(_loads.Add, () => _now);
        }

        [Test]
        public void Load_WhileLoadingOrReady_DoesNothing()
        {
            _cycle.Load();
            _cycle.Load();
            _loads[0](new FakeLoadedAd());
            _cycle.Load();

            Assert.That(_loads.Count, Is.EqualTo(1));
            Assert.That(_cycle.IsReady, Is.True);
        }

        [Test]
        public void FailedLoad_RetriesAfter30Seconds_AtMostFiveTimes()
        {
            _cycle.Load();
            FailUntilGivingUp();

            Assert.That(_loads.Count, Is.EqualTo(1 + RewardedAdCycle.MaxRetries));
        }

        [Test]
        public void Load_AfterGivingUp_StartsAgain()
        {
            _cycle.Load();
            FailUntilGivingUp();
            int before = _loads.Count;

            _cycle.Load();
            FailUntilGivingUp();

            Assert.That(_loads.Count, Is.EqualTo(before + 1 + RewardedAdCycle.MaxRetries));
        }

        [Test]
        public void Success_ResetsRetryCount()
        {
            _cycle.Load();
            _loads[0](null);
            Advance(30);
            var ad = new FakeLoadedAd();
            _loads[1](ad);
            _cycle.TryShow(_outcomes.Add);
            ad.Failed();
            int before = _loads.Count;

            FailUntilGivingUp();

            Assert.That(_loads.Count, Is.EqualTo(before + RewardedAdCycle.MaxRetries));
        }

        [Test]
        public void Rewarded_CallsBackOnce_DestroysAd_LoadsNext()
        {
            FakeLoadedAd ad = LoadReady();
            bool showingInCallback = true;
            _cycle.TryShow(outcome =>
            {
                showingInCallback = _cycle.IsShowing;
                _outcomes.Add(outcome);
            });

            Assert.That(_cycle.TryShow(_outcomes.Add), Is.False);
            ad.Earned();
            ad.Closed();
            ad.Earned();
            ad.Closed();
            ad.Failed();
            Advance(5);

            Assert.That(_outcomes, Is.EqualTo(new[] { AdOutcome.Rewarded }));
            Assert.That(showingInCallback, Is.False);
            Assert.That(ad.DestroyCount, Is.EqualTo(1));
            Assert.That(_loads.Count, Is.EqualTo(2));
        }

        [Test]
        public void ClosedWithoutReward_SettlesAfterOneSecond()
        {
            FakeLoadedAd ad = LoadReady();
            _cycle.TryShow(_outcomes.Add);
            ad.Closed();
            Advance(0.5);
            Assert.That(_outcomes, Is.Empty);

            Advance(0.5);

            Assert.That(_outcomes, Is.EqualTo(new[] { AdOutcome.Closed }));
        }

        [Test]
        public void OldAdCallbacks_DoNotAffectCurrentShow()
        {
            FakeLoadedAd first = LoadReady();
            _cycle.TryShow(_outcomes.Add);
            first.Failed();
            var second = new FakeLoadedAd();
            _loads[1](second);
            _cycle.TryShow(_outcomes.Add);

            first.Earned();
            first.Closed();
            first.Failed();
            Advance(5);

            Assert.That(_outcomes, Is.EqualTo(new[] { AdOutcome.Failed }));
            Assert.That(_cycle.IsShowing, Is.True);
            Assert.That(second.DestroyCount, Is.Zero);
        }

        [Test]
        public void Dispose_ReleasesAd_AndSilencesCallbacks()
        {
            FakeLoadedAd ad = LoadReady();
            _cycle.TryShow(_outcomes.Add);

            _cycle.Dispose();
            ad.Earned();
            ad.Closed();
            Advance(60);
            _cycle.Load();

            Assert.That(_outcomes, Is.Empty);
            Assert.That(ad.DestroyCount, Is.EqualTo(1));
            Assert.That(_loads.Count, Is.EqualTo(1));
        }

        [Test]
        public void AdArrivingAfterDispose_IsDestroyed()
        {
            _cycle.Load();
            _cycle.Dispose();
            var ad = new FakeLoadedAd();

            _loads[0](ad);

            Assert.That(ad.DestroyCount, Is.EqualTo(1));
            Assert.That(_cycle.IsReady, Is.False);
        }

        [Test]
        public void Load_WithExpiredAd_ReplacesIt()
        {
            FakeLoadedAd ad = LoadReady();
            ad.CanShow = false;

            _cycle.Load();

            Assert.That(ad.DestroyCount, Is.EqualTo(1));
            Assert.That(_loads.Count, Is.EqualTo(2));
        }

        private FakeLoadedAd LoadReady()
        {
            var ad = new FakeLoadedAd();
            _cycle.Load();
            _loads[_loads.Count - 1](ad);
            return ad;
        }

        private void FailUntilGivingUp()
        {
            for (int i = 0; i < 10; i++)
            {
                int count = _loads.Count;
                _loads[count - 1](null);
                Advance(29.9);
                Assert.That(_loads.Count, Is.EqualTo(count));
                Advance(0.2);
                if (_loads.Count == count)
                {
                    return;
                }
            }
        }

        private void Advance(double seconds)
        {
            _now += seconds;
            _cycle.Tick();
        }
    }
}
