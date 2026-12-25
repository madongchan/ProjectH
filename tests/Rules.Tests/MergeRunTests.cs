using System;
using System.Linq;
using Hamster.Rules;
using NUnit.Framework;

namespace Hamster.Rules.Tests
{
    public sealed class MergeRunTests
    {
        private static MergeRun NewRun(int seed = 1)
        {
            return new MergeRun(MergeConfig.Default(), new Random(seed));
        }

        [TestCase(0, 1, 5)]
        [TestCase(2, 3, 50)]
        [TestCase(8, 9, 50000)]
        public void Merge_creates_next_coin_and_earns_its_value(int tier, int newTier, int earned)
        {
            var run = NewRun();
            var r = run.Merge(tier);
            Assert.That((r.CreatesCoin, r.NewTier, r.Earned), Is.EqualTo((true, newTier, earned)));
            Assert.That(run.Earned, Is.EqualTo(earned));
        }

        [Test]
        public void Two_top_coins_vanish_and_earn_100000()
        {
            var r = NewRun().Merge(9);
            Assert.That((r.CreatesCoin, r.NewTier, r.Earned), Is.EqualTo((false, -1, 100000)));
        }

        [Test]
        public void Building_one_10000_coin_from_1000s_earns_20000()
        {
            var run = NewRun();
            run.Merge(6);
            run.Merge(6);
            run.Merge(7);
            Assert.That(run.Earned, Is.EqualTo(20000));
        }

        [Test]
        public void Drops_only_first_five_tiers_about_equally()
        {
            var run = NewRun(7);
            var counts = new int[10];
            for (int i = 0; i < 10000; i++)
            {
                counts[run.TakeNext()]++;
            }

            Assert.That(counts.Skip(5), Is.All.Zero);
            Assert.That(counts.Take(5), Is.All.InRange(1800, 2200));
        }

        [Test]
        public void TakeNext_returns_the_previewed_coin()
        {
            var run = NewRun(3);
            for (int i = 0; i < 20; i++)
            {
                int shown = run.NextTier;
                Assert.That(run.TakeNext(), Is.EqualTo(shown));
            }
        }

        [Test]
        public void Nothing_is_earned_after_the_run_ends()
        {
            var run = NewRun();
            run.End();
            Assert.That(run.IsOver, Is.True);
            Assert.Throws<InvalidOperationException>(() => run.Merge(0));
            Assert.That(run.Earned, Is.Zero);
        }

        [Test]
        public void EarnedChanged_reports_the_total_already_applied()
        {
            var run = NewRun();
            run.Merge(0);
            long told = 0;
            long seen = 0;
            run.EarnedChanged += total =>
            {
                told = total;
                seen = run.Earned;
            };
            run.Merge(1);
            Assert.That((told, seen), Is.EqualTo((15L, 15L)));
        }

        [TestCase(-1)]
        [TestCase(10)]
        public void Unknown_tier_is_rejected_without_earning(int tier)
        {
            var run = NewRun();
            Assert.Throws<ArgumentOutOfRangeException>(() => run.Merge(tier));
            Assert.That(run.Earned, Is.Zero);
        }

        [TestCase(new[] { 1, 5, 5 }, 1)]
        [TestCase(new[] { 5, 1 }, 1)]
        [TestCase(new[] { 1, 5 }, 0)]
        [TestCase(new[] { 1, 5 }, 3)]
        public void Config_rejects_bad_values(int[] values, int dropTierCount)
        {
            Assert.Throws<ArgumentException>(() => new MergeConfig(values, dropTierCount, 1, 1f));
        }

        [Test]
        public void Default_config_matches_the_design()
        {
            var config = MergeConfig.Default();
            var values = Enumerable.Range(0, config.TierCount).Select(config.ValueOf);
            Assert.That(values, Is.EqualTo(new[] { 1, 5, 10, 50, 100, 500, 1000, 5000, 10000, 50000 }));
            Assert.That((config.DropTierCount, config.TopPairReward, config.LineSeconds), Is.EqualTo((5, 100000, 1f)));
        }
    }
}
