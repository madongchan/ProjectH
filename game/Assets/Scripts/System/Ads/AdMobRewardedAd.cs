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
#if UNITY_ANDROID && !UNITY_EDITOR
        private bool _paused;
        private bool _focused = true;
#endif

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

        // 안드로이드는 전체 화면 광고 동안 Unity가 멈춘다. iOS는 그렇지 않아 긴 광고를 끊을 수 있다
#if UNITY_ANDROID && !UNITY_EDITOR
        private void OnApplicationPause(bool paused)
        {
            _paused = paused;
            _cycle.SetInForeground(!_paused && _focused);
        }

        private void OnApplicationFocus(bool focused)
        {
            _focused = focused;
            _cycle.SetInForeground(!_paused && _focused);
        }
#endif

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
