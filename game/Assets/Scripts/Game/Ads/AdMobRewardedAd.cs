using System;
using GoogleMobileAds.Api;
using UniCore.Ads;
using UnityEngine;

namespace Hamster.Game.Ads
{
    public sealed class AdMobRewardedAd : MonoBehaviour, IRewardedAd
    {
        // 구글이 공개한 시험용 광고 단위 ID. 시험용 앱 ID는 GoogleMobileAdsSettings.asset에 있다
#if UNITY_IOS
        private const string AdUnitId = "ca-app-pub-3940256099942544/1712485313";
#else
        private const string AdUnitId = "ca-app-pub-3940256099942544/5224354917";
#endif

        private RewardedAdCycle _cycle;

        public bool IsReady => _cycle.IsReady;

        public bool IsShowing => _cycle.IsShowing;

        public void Load()
        {
            _cycle.Load();
        }

        public bool TryShow(Action<AdOutcome> onSettled)
        {
            return _cycle.TryShow(onSettled);
        }

        private void Awake()
        {
            _cycle = new RewardedAdCycle(LoadAd, () => Time.realtimeSinceStartupAsDouble);

            // SDK 알림은 다른 스레드에서 오는데 정산과 화면은 메인 스레드 전용이다
            MobileAds.RaiseAdEventsOnUnityMainThread = true;
            MobileAds.Initialize(_ => _cycle.Load());
        }

        private void Update()
        {
            _cycle.Tick();
        }

        private void OnDestroy()
        {
            _cycle.Dispose();
        }

        private static void LoadAd(Action<ILoadedRewardedAd> onLoaded)
        {
            RewardedAd.Load(AdUnitId, new AdRequest(), (ad, error) =>
            {
                if (error != null || ad == null)
                {
                    Debug.LogWarning($"Rewarded ad load failed: {error}");
                    ad?.Destroy();
                    onLoaded(null);
                    return;
                }

                onLoaded(new AdMobLoadedAd(ad));
            });
        }
    }
}
