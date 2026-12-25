using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using Hamster.Game.Ads;
using NUnit.Framework;
using UniCore.Ads;
using UnityEngine;
using UnityEngine.TestTools;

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

            // UniCore 0.3.0은 기한이 지난 뒤 한 프레임을 더 기다려 확정한다
            Advance(0);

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

        [Test]
        public void OldAd_IsNotReady_EvenBeforeTick()
        {
            FakeLoadedAd ad = LoadReady();

            _now += RewardedAdCycle.MaxAdAgeSeconds;

            Assert.That(_cycle.IsReady, Is.False);
            Assert.That(_cycle.TryShow(_outcomes.Add), Is.False);
            Assert.That(ad.Closed, Is.Null);
        }

        [Test]
        public void Tick_ReplacesOldAd_WithRetriesReset()
        {
            _cycle.Load();
            _loads[0](null);
            Advance(30);
            var ad = new FakeLoadedAd();
            _loads[1](ad);

            Advance(RewardedAdCycle.MaxAdAgeSeconds - 1);
            Assert.That(_cycle.IsReady, Is.True);
            Assert.That(_loads.Count, Is.EqualTo(2));
            Advance(1);

            Assert.That(ad.DestroyCount, Is.EqualTo(1));
            Assert.That(_loads.Count, Is.EqualTo(3));
            FailUntilGivingUp();
            Assert.That(_loads.Count, Is.EqualTo(3 + RewardedAdCycle.MaxRetries));
        }

        [Test]
        public void Load_ReplacesOldAd()
        {
            FakeLoadedAd ad = LoadReady();
            _now += RewardedAdCycle.MaxAdAgeSeconds;

            _cycle.Load();

            Assert.That(ad.DestroyCount, Is.EqualTo(1));
            Assert.That(_loads.Count, Is.EqualTo(2));
        }

        [Test]
        public void ShowingAd_IsNeverReplaced_ForItsAge()
        {
            FakeLoadedAd ad = LoadReady();
            _cycle.TryShow(_outcomes.Add);

            Advance(RewardedAdCycle.MaxAdAgeSeconds * 2);
            _cycle.Load();

            Assert.That(ad.DestroyCount, Is.Zero);
            Assert.That(_loads.Count, Is.EqualTo(1));
            Assert.That(_cycle.IsShowing, Is.True);
        }

        [Test]
        public void LoadThatThrows_CountsAsFailure_AndKeepsRetrying()
        {
            int calls = 0;
            var cycle = new RewardedAdCycle(
                _ =>
                {
                    calls++;
                    throw new InvalidOperationException("load boom");
                },
                () => _now);
            for (int i = 0; i <= RewardedAdCycle.MaxRetries; i++)
            {
                LogAssert.Expect(LogType.Exception, new Regex("load boom"));
            }

            cycle.Load();
            for (int i = 0; i < 10; i++)
            {
                _now += RewardedAdCycle.RetryDelaySeconds;
                cycle.Tick();
            }

            Assert.That(calls, Is.EqualTo(1 + RewardedAdCycle.MaxRetries));
        }

        [Test]
        public void ShowThatThrows_SettlesFailed_AndLoadsNext()
        {
            FakeLoadedAd ad = LoadReady();
            ad.ShowThrows = true;
            LogAssert.Expect(LogType.Exception, new Regex("show boom"));

            Assert.That(_cycle.TryShow(_outcomes.Add), Is.True);

            Assert.That(_outcomes, Is.EqualTo(new[] { AdOutcome.Failed }));
            Assert.That(_cycle.IsShowing, Is.False);
            Assert.That(ad.DestroyCount, Is.EqualTo(1));
            Assert.That(_loads.Count, Is.EqualTo(2));
        }

        [TestCase(false, AdOutcome.Closed)]
        [TestCase(true, AdOutcome.Rewarded)]
        public void SilentShow_SettlesTenSecondsAfterReturning(bool rewarded, AdOutcome expected)
        {
            FakeLoadedAd ad = LoadReady();
            _cycle.TryShow(_outcomes.Add);
            _cycle.SetInForeground(false);
            Advance(60);
            if (rewarded)
            {
                ad.Earned();
            }

            _cycle.SetInForeground(true);
            Advance(RewardedAdCycle.ForegroundGraceSeconds - 0.1);
            Assert.That(_outcomes, Is.Empty);
            Advance(0.2);
            Advance(0);

            Assert.That(_outcomes, Is.EqualTo(new[] { expected }));
            Assert.That(_cycle.IsShowing, Is.False);
        }

        [Test]
        public void SilentShow_TimerRestarts_WhenLeavingAgain()
        {
            LoadReady();
            _cycle.TryShow(_outcomes.Add);
            _cycle.SetInForeground(false);
            _cycle.SetInForeground(true);
            Advance(9);
            _cycle.SetInForeground(false);
            Advance(100);
            _cycle.SetInForeground(true);
            Advance(9);

            Assert.That(_outcomes, Is.Empty);
        }

        [Test]
        public void Show_ThatNeverLeftTheForeground_IsNotCutOff()
        {
            _cycle.SetInForeground(false);
            _cycle.SetInForeground(true);
            LoadReady();
            _cycle.TryShow(_outcomes.Add);

            _cycle.SetInForeground(true);
            Advance(600);

            Assert.That(_outcomes, Is.Empty);
            Assert.That(_cycle.IsShowing, Is.True);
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
