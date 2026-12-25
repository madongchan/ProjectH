using System;
using System.Collections.Generic;
using Hamster.Rules;
using UnityEngine;

namespace Hamster.Game
{
    public sealed class MergeBoard : MonoBehaviour
    {
        // 벽에 닿은 채 태어나지 않게 두는 틈
        private const float WallGap = 0.02f;

        [SerializeField] private CoinPool _pool;
        [SerializeField] private float _halfWidth = 4f;
        [SerializeField] private float _floorY = -6f;
        [SerializeField] private float _lineY = 4f;
        [SerializeField] private float _dropY = 5.5f;
        [SerializeField] private float _dropInterval = 0.5f;
        [SerializeField] private MergeConfigAsset _config;

        private readonly List<Coin> _pairs = new List<Coin>(32);
        private MergeRun _run;
        private float _dropWait;

        public event Action<MergeResult, Vector2> Merged;

        public IReadOnlyList<Coin> Coins => _pool.Active;

        public void Begin(MergeRun run)
        {
            _pool.ReleaseAll();
            _run = run;
            _dropWait = 0f;
        }

        public bool TryDrop(float x)
        {
            if (_run == null || _run.IsOver || _dropWait > 0f || float.IsNaN(x))
            {
                return false;
            }

            int tier = _run.TakeNext();
            _pool.Get(tier, new Vector2(Inside(x, _config.RadiusOf(tier)), _dropY));
            _dropWait = _dropInterval;
            return true;
        }

        // FixedUpdate가 부른다. 앞의 물리 계산에서 표시한 짝을 합치고 선을 검사한다
        public void Step(float deltaTime)
        {
            if (_run == null)
            {
                return;
            }

            // 0.02를 더해 가면 0.5에 아주 조금 모자랄 수 있다
            _dropWait -= deltaTime;
            if (_dropWait < 0.0001f)
            {
                _dropWait = 0f;
            }

            MergePairs();
            CheckLine(deltaTime);
        }

        private void FixedUpdate()
        {
            Step(Time.fixedDeltaTime);
        }

        private void MergePairs()
        {
            // 합치면 목록이 바뀌므로 먼저 모은다
            _pairs.Clear();
            IReadOnlyList<Coin> coins = _pool.Active;
            for (int i = 0; i < coins.Count; i++)
            {
                if (coins[i].Partner != null)
                {
                    _pairs.Add(coins[i]);
                }
            }

            // Merged를 듣는 쪽이 판을 끝내면 남은 짝은 그대로 둔다
            for (int i = 0; i < _pairs.Count && !_run.IsOver; i++)
            {
                Merge(_pairs[i], _pairs[i].Partner);
            }
        }

        private void Merge(Coin first, Coin second)
        {
            // 듣는 쪽이 판을 비웠으면 짝이 풀려 있다
            if (second == null)
            {
                return;
            }

            Vector2 middle = (first.Position + second.Position) * 0.5f;
            int tier = first.Tier;
            _pool.Release(first);
            _pool.Release(second);
            MergeResult result = _run.Merge(tier);
            if (result.CreatesCoin)
            {
                // 큰 동전이 벽이나 바닥에 파묻혀 밖으로 밀려나지 않게 안쪽에 만든다
                float radius = _config.RadiusOf(result.NewTier);
                middle = new Vector2(Inside(middle.x, radius), Mathf.Max(middle.y, _floorY + radius + WallGap));
                _pool.Get(result.NewTier, middle);
            }

            Merged?.Invoke(result, middle);
        }

        private void CheckLine(float deltaTime)
        {
            IReadOnlyList<Coin> coins = _pool.Active;
            for (int i = 0; i < coins.Count; i++)
            {
                Coin coin = coins[i];
                bool above = coin.Position.y + coin.Radius > _lineY;
                coin.SecondsAboveLine = LineRule.Advance(coin.SecondsAboveLine, coin.IsSettled, above, deltaTime);
            }
        }

        private float Inside(float x, float radius)
        {
            float limit = _halfWidth - radius - WallGap;
            return Mathf.Clamp(x, -limit, limit);
        }
    }
}
