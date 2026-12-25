using UnityEngine;

namespace Hamster.Game
{
    internal static class FrameRate
    {
        // 정하지 않으면 모바일은 초당 30장이다. 어느 장면으로 시작해도 한 번 지나간다
        [RuntimeInitializeOnLoadMethod]
        private static void Apply()
        {
            Application.targetFrameRate = 60;
        }
    }
}
