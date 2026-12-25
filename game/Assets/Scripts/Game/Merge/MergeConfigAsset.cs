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

        // 손맛. 처음 닿기 전의 중력 배수와 시작 속도가 낙하 시간을 정한다
        [SerializeField] private float _fallGravity = 2.5f;
        // 닿은 뒤의 중력 배수. 크면 더미가 서로 파고들고 벽에 박힌다
        [SerializeField] private float _restGravity = 2f;
        [SerializeField] private float _dropSpeed = 10f;
        [SerializeField] private float _dropInterval = 0.35f;
        // 닿은 뒤의 이동 감쇠. 더미가 빨리 가라앉는다
        [SerializeField] private float _landedDrag = 1f;
        // 회전 감쇠. 빨리 움직일 때는 작게 두어 구르는 것이 보이고, 닿은 채 느려지면 크게 잡아 기어가지 않게 한다
        [SerializeField] private float _rollDamping = 0.5f;
        [SerializeField] private float _stopDamping = 10f;
        // 합쳐 생긴 동전: 튀어나오는 시간, 다시 합쳐지기까지의 시간, 이웃을 미는 속도.
        // 미는 속도가 Coin의 멈춤 기준 1을 넘으면 선 위의 시간이 다시 0이 된다
        [SerializeField] private float _popSeconds = 0.14f;
        [SerializeField] private float _chainSeconds = 0.1f;
        [SerializeField] private float _nudgeSpeed = 0.8f;

        public int DropTierCount => _dropTierCount;
        public float LineSeconds => _lineSeconds;
        public float FallGravity => _fallGravity;
        public float RestGravity => _restGravity;
        public float DropSpeed => _dropSpeed;
        public float DropInterval => _dropInterval;
        public float LandedDrag => _landedDrag;
        public float RollDamping => _rollDamping;
        public float StopDamping => _stopDamping;
        public float PopSeconds => _popSeconds;
        public float ChainSeconds => _chainSeconds;
        public float NudgeSpeed => _nudgeSpeed;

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
