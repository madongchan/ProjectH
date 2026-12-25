using Hamster.Rules;
using NUnit.Framework;

namespace Hamster.Rules.Tests
{
    public sealed class LineRuleTests
    {
        [Test]
        public void Line_time_counts_only_settled_coins_above_the_line()
        {
            Assert.That(LineRule.Advance(0.5f, true, true, 0.1f), Is.EqualTo(0.6f).Within(1e-5f));
            Assert.That(LineRule.Advance(0.5f, false, true, 0.1f), Is.Zero);
            Assert.That(LineRule.Advance(0.5f, true, false, 0.1f), Is.Zero);
        }

        // NaN이 한 번 섞이면 그 동전은 영영 게임오버가 되지 않는다
        [TestCase(float.NaN)]
        [TestCase(-0.1f)]
        public void Bad_delta_time_leaves_line_time_unchanged(float deltaTime)
        {
            Assert.That(LineRule.Advance(0.5f, true, true, deltaTime), Is.EqualTo(0.5f));
        }
    }
}
