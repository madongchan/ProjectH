using System;

namespace Hamster.Rules
{
    public sealed class MergeRun
    {
        private readonly MergeConfig _config;
        private readonly Random _random;

        public MergeRun(MergeConfig config, Random random)
        {
            _config = config;
            _random = random;
            NextTier = _random.Next(_config.DropTierCount);
        }

        public event Action<long> EarnedChanged;

        public int NextTier { get; private set; }
        public long Earned { get; private set; }
        public bool IsOver { get; private set; }

        public int TakeNext()
        {
            int tier = NextTier;
            NextTier = _random.Next(_config.DropTierCount);
            return tier;
        }

        public MergeResult Merge(int tier)
        {
            if (IsOver)
            {
                throw new InvalidOperationException("끝난 판에서는 돈을 벌 수 없다");
            }

            if (tier < 0 || tier >= _config.TierCount)
            {
                throw new ArgumentOutOfRangeException(nameof(tier));
            }

            MergeResult result = tier == _config.TierCount - 1
                ? new MergeResult(-1, _config.TopPairReward)
                : new MergeResult(tier + 1, _config.ValueOf(tier + 1));

            // 듣는 쪽이 Earned를 다시 읽어도 같은 값이 되게 먼저 더한다
            Earned += result.Earned;
            EarnedChanged?.Invoke(Earned);
            return result;
        }

        public void End()
        {
            IsOver = true;
        }
    }
}
