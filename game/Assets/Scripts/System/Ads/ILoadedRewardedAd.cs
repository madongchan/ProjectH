using System;

namespace Hamster.Game.Ads
{
    // 광고 SDK 없이 시험할 수 있게, 불러온 광고 하나를 감싼다
    public interface ILoadedRewardedAd
    {
        bool CanShow { get; }
        void Show(Action earned, Action closed, Action failed);
        void Destroy();
    }
}
