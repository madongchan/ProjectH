using System;
using UniCore.Ads;
using UnityEngine;

namespace Hamster.Game.Ads
{
    // 불러오기, 보여 주기, 다시 부르기를 맡는다. 메인 스레드에서만 쓴다
    public sealed class RewardedAdCycle : IRewardedAd, IDisposable
    {
        public const double RetryDelaySeconds = 30;
        public const int MaxRetries = 5;

        private readonly Action<Action<ILoadedRewardedAd>> _load;
        private readonly Func<double> _now;
        private ILoadedRewardedAd _ad;
        private RewardedAdSettlement _settlement;
        private double? _retryAt;
        private int _retries;
        private int _loadId;
        private bool _loading;
        private bool _disposed;

        // load는 끝나면 받은 광고를, 실패하면 null을 넘긴다
        public RewardedAdCycle(Action<Action<ILoadedRewardedAd>> load, Func<double> now)
        {
            _load = load;
            _now = now;
        }

        public bool IsReady => !IsShowing && _ad != null && _ad.CanShow;

        public bool IsShowing => _settlement != null;

        public void Load()
        {
            if (_disposed || IsShowing || IsReady || _loading || _retryAt.HasValue)
            {
                return;
            }

            // 불러온 지 오래돼 못 쓰게 된 광고
            DestroyAd();
            _retries = 0;
            BeginLoad();
        }

        public bool TryShow(Action<AdOutcome> onSettled)
        {
            if (_disposed || !IsReady)
            {
                return false;
            }

            // 지난 광고의 늦은 알림은 지난 정산에만 닿는다
            var settlement = new RewardedAdSettlement();
            _settlement = settlement;
            settlement.Settled += outcome => Finish(outcome, onSettled);

            try
            {
                _ad.Show(settlement.OnRewardEarned, () => settlement.OnClosed(_now()), settlement.OnFailed);
            }
            catch (Exception exception)
            {
                // 여기서 확정하지 않으면 계속 '보여 주는 중'으로 남는다
                Debug.LogException(exception);
                settlement.OnFailed();
            }

            return true;
        }

        public void Tick()
        {
            if (_disposed)
            {
                return;
            }

            double now = _now();
            _settlement?.Tick(now);

            if (_retryAt.HasValue && now >= _retryAt.Value)
            {
                _retryAt = null;
                BeginLoad();
            }
        }

        public void Dispose()
        {
            _disposed = true;
            _settlement = null;
            _retryAt = null;
            DestroyAd();
        }

        private void BeginLoad()
        {
            _loading = true;
            int loadId = ++_loadId;
            _load(ad => OnLoaded(loadId, ad));
        }

        private void OnLoaded(int loadId, ILoadedRewardedAd ad)
        {
            if (_disposed || !_loading || loadId != _loadId)
            {
                ad?.Destroy();
                return;
            }

            _loading = false;
            if (ad != null)
            {
                _ad = ad;
                _retries = 0;
            }
            else if (_retries < MaxRetries)
            {
                _retries++;
                _retryAt = _now() + RetryDelaySeconds;
            }
        }

        private void Finish(AdOutcome outcome, Action<AdOutcome> onSettled)
        {
            // Dispose 뒤에는 아무것도 알리지 않는다
            if (_disposed)
            {
                return;
            }

            _settlement = null;
            DestroyAd();
            Load();

            // 호출한 쪽에서 예외가 나도 다음 광고는 이미 불러오는 중이다
            onSettled?.Invoke(outcome);
        }

        private void DestroyAd()
        {
            _ad?.Destroy();
            _ad = null;
        }
    }
}
