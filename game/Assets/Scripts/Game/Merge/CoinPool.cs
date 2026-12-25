using System.Collections.Generic;
using UniCore.Pooling;
using UnityEngine;

namespace Hamster.Game
{
    // 판에 나와 있는 동전의 목록도 여기가 갖는다
    public sealed class CoinPool : MonoBehaviour
    {
        private const int Prewarm = 60;

        [SerializeField] private MergeConfigAsset _config;
        [SerializeField] private Coin _prefab;

        private readonly List<Coin> _active = new List<Coin>(Prewarm);
        private PrefabPool<Coin> _pool;
        private int _serial;

        public IReadOnlyList<Coin> Active => _active;

        private void Awake()
        {
            _pool = new PrefabPool<Coin>(_prefab, transform, Prewarm);
        }

        private void OnDestroy()
        {
            _pool?.Dispose();
        }

        public Coin Get(int tier, Vector2 position)
        {
            Coin coin = _pool.Get();
            coin.Setup(tier, _config.RadiusOf(tier), _config.SpriteOf(tier), position, _serial++);
            _active.Add(coin);
            return coin;
        }

        public void Release(Coin coin)
        {
            coin.Unpair();
            _pool.Return(coin);
            _active.Remove(coin);
        }

        public void ReleaseAll()
        {
            for (int i = _active.Count - 1; i >= 0; i--)
            {
                Release(_active[i]);
            }
        }
    }
}
