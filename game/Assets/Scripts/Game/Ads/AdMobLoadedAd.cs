using System;
using GoogleMobileAds.Api;

namespace Hamster.Game.Ads
{
    public sealed class AdMobLoadedAd : ILoadedRewardedAd
    {
        private readonly RewardedAd _ad;

        public AdMobLoadedAd(RewardedAd ad)
        {
            _ad = ad;
        }

        public bool CanShow => _ad.CanShowAd();

        public void Show(Action earned, Action closed, Action failed)
        {
            _ad.OnAdFullScreenContentClosed += closed;
            _ad.OnAdFullScreenContentFailed += _ => failed();
            _ad.Show(_ => earned());
        }

        public void Destroy()
        {
            _ad.Destroy();
        }
    }
}
