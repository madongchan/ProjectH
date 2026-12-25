using System;
using Hamster.Game.Ads;

namespace Hamster.EditTests
{
    public sealed class FakeLoadedAd : ILoadedRewardedAd
    {
        public bool CanShow { get; set; } = true;
        public int DestroyCount { get; private set; }
        public Action Earned { get; private set; }
        public Action Closed { get; private set; }
        public Action Failed { get; private set; }
        public bool ShowThrows { get; set; }

        public void Show(Action earned, Action closed, Action failed)
        {
            Earned = earned;
            Closed = closed;
            Failed = failed;
            if (ShowThrows)
            {
                throw new InvalidOperationException("show boom");
            }
        }

        public void Destroy()
        {
            DestroyCount++;
        }
    }
}
