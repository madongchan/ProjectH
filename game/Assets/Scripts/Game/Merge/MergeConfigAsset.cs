using Hamster.Rules;
using UnityEngine;

namespace Hamster.Game
{
    // 배열의 순서가 곧 단계다
    public sealed class MergeConfigAsset : ScriptableObject
    {
        [SerializeField] private int[] _coinValues = { 1, 5, 10, 50, 100, 500, 1000, 5000, 10000, 50000 };
        [SerializeField] private int _dropTierCount = 5;
        [SerializeField] private int _topPairReward = 100000;
        [SerializeField] private float _lineSeconds = 1f;
        [SerializeField] private float[] _radii = { 0.40f, 0.50f, 0.64f, 0.80f, 0.98f, 1.20f, 1.44f, 1.70f, 2.00f, 2.33f };
        [SerializeField] private Sprite[] _sprites;

        public int DropTierCount => _dropTierCount;
        public float LineSeconds => _lineSeconds;

        public MergeConfig ToRules()
        {
            return new MergeConfig(_coinValues, _dropTierCount, _topPairReward, _lineSeconds);
        }

        public float RadiusOf(int tier)
        {
            return _radii[tier];
        }

        public Sprite SpriteOf(int tier)
        {
            return _sprites[tier];
        }
    }
}
