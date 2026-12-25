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
        private const float NudgeReach = 0.1f;

        [SerializeField] private CoinPool _pool;
        [SerializeField] private float _halfWidth = 4f;
        [SerializeField] private float _floorY = -6f;
        [SerializeField] private float _lineY = 4f;
        [SerializeField] private float _dropY = 5.5f;
        [SerializeField] private MergeConfigAsset _config;

        private readonly List<Coin> _pairs = new List<Coin>(32);
        private MergeRun _run;
        private float _dropWait;

        public event Action<MergeResult, Vector2> Merged;

        // 선 위에 오래 머문 동전이 있어 판이 끝났다
        public event Action LineCrossed;

        public IReadOnlyList<Coin> Coins => _pool.Active;
        public bool IsOver => _run != null && _run.IsOver;
        public long Earned => _run?.Earned ?? 0;

        // 떨어지기 전의 가장 큰 동전 윗변. 화면 위쪽 표시는 이 위에 둔다
        public float DropTop => _dropY + _config.RadiusOf(_config.DropTierCount - 1);

        public void Begin(MergeRun run)
        {
            _pool.ReleaseAll();
            _run = run;
            _dropWait = 0f;
        }

        public bool TryDrop(float x)
        {
            if (_run == null || _run.IsOver || _dropWait > 0f || float.IsNaN(x)
                || !TrySpawnPoint(x, _config.RadiusOf(_run.NextTier), out Vector2 at))
            {
                return false;
            }

            Coin coin = _pool.Get(_run.TakeNext(), at);
            coin.Push(Vector2.down * _config.DropSpeed);
            _dropWait = _config.DropInterval;
            return true;
        }

        // 지금 x에서 손을 떼면 어떤 동전이 어디에 생기는지. ready는 다음 동전을 떨어뜨릴 수 있는지
        public bool TryAim(float x, out Vector2 position, out Sprite sprite, out bool ready)
        {
            position = default;
            sprite = null;
            ready = false;
            if (_run == null || _run.IsOver || float.IsNaN(x))
            {
                return false;
            }

            int tier = _run.NextTier;
            bool room = TrySpawnPoint(x, _config.RadiusOf(tier), out position);
            sprite = _config.SpriteOf(tier);
            ready = room && _dropWait <= 0f;
            return true;
        }

        // 높은 더미에서는 겹치는 동전 위에 만든다. 화면 위쪽 표시에 닿을 만큼 높으면 자리가 없다.
        // 자리를 막는 동전은 선 위에 있어, 그대로 있으면 판이 끝난다
        private bool TrySpawnPoint(float x, float radius, out Vector2 point)
        {
            point = new Vector2(Inside(x, radius), _dropY);
            IReadOnlyList<Coin> coins = _pool.Active;
            bool moved = true;
            while (moved && point.y + radius <= DropTop)
            {
                moved = false;
                for (int i = 0; i < coins.Count; i++)
                {
                    Vector2 other = coins[i].Position;
                    float reach = radius + coins[i].Radius;
                    float dx = point.x - other.x;
                    float dy = point.y - other.y;
                    if (dx * dx + dy * dy < reach * reach - 0.001f)
                    {
                        point.y = other.y + Mathf.Sqrt(reach * reach - dx * dx);
                        moved = true;
                    }
                }
            }

            if (point.y + radius <= DropTop + 0.001f)
            {
                return true;
            }

            point.y = _dropY;
            return false;
        }

        // FixedUpdate가 부른다. 앞의 물리 계산에서 표시한 짝을 합치고 선을 검사한다
        public void Step(float deltaTime)
        {
            if (_run == null || _run.IsOver)
            {
                return;
            }

            // 0.02씩 빼 가면 0에 아주 조금 못 미칠 수 있다
            _dropWait -= deltaTime;
            if (_dropWait < 0.0001f)
            {
                _dropWait = 0f;
            }

            for (int i = 0; i < _pool.Active.Count; i++)
            {
                _pool.Active[i].Tick(deltaTime);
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
            float angle = (first.Position.y < second.Position.y ? first : second).Angle;
            _pool.Release(first);
            _pool.Release(second);
            MergeRun run = _run;
            MergeResult result = run.Merge(tier);
            // 번 돈을 듣는 쪽이 새 판을 시작했으면 앞 판의 동전은 만들지 않는다
            if (_run != run)
            {
                return;
            }

            if (result.CreatesCoin)
            {
                // 큰 동전이 벽이나 바닥에 파묻혀 밖으로 밀려나지 않게 안쪽에 만든다
                float radius = _config.RadiusOf(result.NewTier);
                middle = new Vector2(Inside(middle.x, radius), Mathf.Max(middle.y, _floorY + radius + WallGap));
                Coin born = _pool.Get(result.NewTier, middle);
                born.Turn(angle);
                born.Pop(_config.PopSeconds, _config.ChainSeconds);
                Nudge(born, middle, radius);
            }

            Merged?.Invoke(result, middle);
        }

        // 새 동전에 닿은 이웃을 살짝 밀어낸다
        private void Nudge(Coin born, Vector2 middle, float radius)
        {
            IReadOnlyList<Coin> coins = _pool.Active;
            for (int i = 0; i < coins.Count; i++)
            {
                Coin coin = coins[i];
                Vector2 away = coin.Position - middle;
                float reach = radius + coin.Radius + NudgeReach;
                if (coin != born && away.sqrMagnitude < reach * reach)
                {
                    coin.Push(away.normalized * _config.NudgeSpeed);
                }
            }
        }

        private void CheckLine(float deltaTime)
        {
            // 합치기를 듣는 쪽이 판을 끝냈을 수 있다
            if (_run.IsOver)
            {
                return;
            }

            bool crossed = false;
            IReadOnlyList<Coin> coins = _pool.Active;
            for (int i = 0; i < coins.Count; i++)
            {
                Coin coin = coins[i];
                bool above = coin.Position.y + coin.Radius > _lineY;
                coin.SecondsAboveLine = LineRule.Advance(coin.SecondsAboveLine, coin.IsSettled, above, deltaTime);
                crossed |= coin.SecondsAboveLine >= _config.LineSeconds - 0.0001f;
            }

            if (!crossed)
            {
                return;
            }

            _run.End();
            for (int i = 0; i < coins.Count; i++)
            {
                coins[i].Freeze();
            }

            LineCrossed?.Invoke();
        }

        private float Inside(float x, float radius)
        {
            float limit = _halfWidth - radius - WallGap;
            return Mathf.Clamp(x, -limit, limit);
        }
    }
}
