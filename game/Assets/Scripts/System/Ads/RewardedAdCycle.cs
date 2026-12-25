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
        public const double MaxAdAgeSeconds = 55 * 60;
        public const double ForegroundGraceSeconds = 10;

        private readonly Action<Action<ILoadedRewardedAd>> _load;
        private readonly Func<double> _now;
        private ILoadedRewardedAd _ad;
        private RewardedAdSettlement _settlement;
        private double? _retryAt;
        private double _loadedAt;
        private double? _returnedAt;
        private bool _leftDuringShow;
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

        public bool IsReady => !IsShowing && _ad != null && !IsExpired && _ad.CanShow;

        public bool IsShowing => _settlement != null;

        // SDK의 CanShowAd는 나이를 보지 않는데 광고는 불러온 지 한 시간이 지나면 못 쓴다
        private bool IsExpired => _now() - _loadedAt >= MaxAdAgeSeconds;

        public void Load()
        {
            if (_disposed || IsShowing || IsReady || _loading || _retryAt.HasValue)
            {
                return;
            }

            Reload();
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
            _leftDuringShow = false;
            _returnedAt = null;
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

        // 앱이 화면 앞에 있고 입력도 받는지 알려 준다
        public void SetInForeground(bool inForeground)
        {
            if (!IsShowing)
            {
                return;
            }

            if (!inForeground)
            {
                _leftDuringShow = true;
                _returnedAt = null;
            }
            else if (_leftDuringShow && !_returnedAt.HasValue)
            {
                _returnedAt = _now();
            }
        }

        public void Tick()
        {
            if (_disposed)
            {
                return;
            }

            double now = _now();
            _settlement?.Tick(now);
            SettleStuckShow(now);

            if (!IsShowing && _ad != null && IsExpired)
            {
                Reload();
            }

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

        // 광고에서 돌아왔는데 SDK가 닫힘도 실패도 알리지 않는 경우.
        // 앱을 떠난 적이 없으면 광고가 아직 화면에 있을 수 있어 끊지 않는다
        private void SettleStuckShow(double now)
        {
            if (_settlement == null || !_returnedAt.HasValue || now - _returnedAt.Value < ForegroundGraceSeconds)
            {
                return;
            }

            // 보상 알림이 왔었다면 Rewarded, 아니면 Closed로 끝난다
            RewardedAdSettlement settlement = _settlement;
            settlement.OnClosed(double.NegativeInfinity);
            settlement.Tick(now);
        }

        private void Reload()
        {
            DestroyAd();
            _retries = 0;
            BeginLoad();
        }

        private void BeginLoad()
        {
            _loading = true;
            int loadId = ++_loadId;
            try
            {
                _load(ad => OnLoaded(loadId, ad));
            }
            catch (Exception exception)
            {
                // 알림이 오지 않으니 여기서 실패로 처리하지 않으면 다시 부르지 않는다
                Debug.LogException(exception);
                OnLoaded(loadId, null);
            }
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
                _loadedAt = _now();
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
