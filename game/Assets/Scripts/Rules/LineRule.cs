namespace Hamster.Rules
{
    public static class LineRule
    {
        // 멈춘 동전이 선 위에 머문 시간. 떨어지는 중이거나 선 아래면 0으로 돌아간다
        public static float Advance(float seconds, bool settled, bool aboveLine, float deltaTime)
        {
            if (!settled || !aboveLine)
            {
                return 0f;
            }

            // NaN과 음수는 누적 시간을 망가뜨리므로 더하지 않는다
            return deltaTime > 0f ? seconds + deltaTime : seconds;
        }
    }
}
