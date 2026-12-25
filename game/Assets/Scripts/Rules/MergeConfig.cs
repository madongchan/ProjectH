using System;

namespace Hamster.Rules
{
    public sealed class MergeConfig
    {
        private readonly int[] _coinValues;

        public MergeConfig(int[] coinValues, int dropTierCount, int topPairReward, float lineSeconds)
        {
            for (int i = 1; i < coinValues.Length; i++)
            {
                if (coinValues[i] <= coinValues[i - 1])
                {
                    throw new ArgumentException("동전 값은 점점 커져야 한다", nameof(coinValues));
                }
            }

            if (dropTierCount < 1 || dropTierCount > coinValues.Length)
            {
                throw new ArgumentException("떨어지는 단계 수가 범위를 벗어났다", nameof(dropTierCount));
            }

            // 밖에서 배열을 고쳐도 검사한 값이 유지되게 복사한다
            _coinValues = (int[])coinValues.Clone();
            DropTierCount = dropTierCount;
            TopPairReward = topPairReward;
            LineSeconds = lineSeconds;
        }

        public int TierCount => _coinValues.Length;
        public int DropTierCount { get; }
        public int TopPairReward { get; }
        public float LineSeconds { get; }

        public int ValueOf(int tier)
        {
            return _coinValues[tier];
        }

        public static MergeConfig Default()
        {
            return new MergeConfig(new[] { 1, 5, 10, 50, 100, 500, 1000, 5000, 10000, 50000 }, 5, 100000, 1f);
        }
    }
}
