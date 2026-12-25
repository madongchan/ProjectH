#ifndef HAMSTER_ROOM_LIGHT_INCLUDED
#define HAMSTER_ROOM_LIGHT_INCLUDED

// 아침 햇살. 방의 밝기, 창으로 드는 빛, 반짝임을 조절하는 값은 이 파일에만 있다
// 점 좌표는 시안의 방 그림(540x1200, 왼쪽 위가 0, 가운데가 카메라 초점)이라 화면 크기가 달라도 같다
// 손으로 맞춘 좌표들이다. 동전, 창, 카메라를 옮기면 여기의 햇살, 별, 먼지, 창유리, 동전 더미 좌표도 함께 옮긴다

// 0보다 크면 반짝임의 시각을 이 값(초)으로 세운다. 촬영용
float _RoomClock;
// 점을 비교하는 검사용. 1이면 지나가는 빛, 먼지, 별을 끄고, 2면 햇살까지 끈다
float _RoomStill;

// 명도: c + Lift*c*(1-c), 그리고 채도를 조금 올린다
static const float RoomLift = 0.30;
static const float RoomSaturation = 1.17;

// 햇살. 길이는 시안의 단위이고 1단위 = 1/97.7칸
static const float RoomUnits = 97.7;
static const float FloorY = 0.082;
static const float SunSlope = 0.70;                                  // 벽에서 1 멀어질 때 낮아지는 높이
static const float SunDrift = -0.05;                                 // 벽에서 1 멀어질 때 옆으로 흐르는 거리
static const float4 SunWindow = float4(200.0, 165.0, 392.0, 322.0); // 창틀: 오른벽 방향 최소, 높이 최소, 최대, 최대
static const float2 SunMullion = float2(296.0, 243.0);              // 창살 자리
static const float SunNearest = 100.0;                               // 이보다 벽에 가까우면 창 자체라 비추지 않는다
static const float3 SunOuter = float3(255.0, 214.0, 104.0) / 255.0 * 0.40;
static const float3 SunInner = float3(255.0, 232.0, 140.0) / 255.0 * 0.30;
static const float SunBreath = 0.08;
static const float4 BedArea = float4(60.0, 105.0, 361.0, 292.0);   // 침대: 오른벽, 왼벽 방향 최소와 최대
static const float BedTop = 65.0;

// 반짝임. 4초에 한 바퀴, 0.1초가 한 장
static const int LoopFrames = 40;
static const int StarCount = 4;
static const int3 Stars[StarCount] = // 점 x, y, 시작하는 장
{
    int3(413, 647, 0), int3(400, 669, 13), int3(424, 672, 27), int3(379, 437, 1),
};
static const int StarArms[9] = { 1, 2, 3, 3, 3, 3, 3, 2, 1 };
static const int MoteCount = 9;
static const float4 Motes[MoteCount] = // 화면(1080x2400) x, y, 시작 위치, 흔들림
{
    float4(623, 1125, 0.000, 0.544), float4(658, 1197, 0.111, 0.604), float4(673, 1276, 0.222, 0.066),
    float4(631, 1254, 0.333, 0.837), float4(644, 1336, 0.444, 0.234), float4(581, 1129, 0.556, 0.470),
    float4(631, 1229, 0.667, 0.476), float4(525, 1224, 0.778, 0.151), float4(565, 1311, 0.889, 0.868),
};
// 먼지가 지나는 점 범위(x, y 최소, x, y 최대). Motes를 고치면 같이 고친다
static const int4 MoteBounds = int4(258, 533, 342, 670);
static const float3 StarCore = float3(255.0, 248.0, 234.0) / 255.0;  // 공통 색의 크림
static const float3 StarArm = float3(255.0, 216.0, 106.0) / 255.0;   // 노랑
static const float3 StarRim = float3(147.0, 83.0, 47.0) / 255.0;     // 진한 나무색
static const float3 MoteRim = float3(189.0, 110.0, 30.0) / 255.0;

float3 ScreenBlend(float3 color, float3 tint)
{
    return max(color, min(1.0 - (1.0 - color) * (1.0 - tint), 254.0 / 255.0));
}

// 창으로 든 빛이 닿는 면이면 두 단계로 밝힌다. 가구에 가린 곳은 깊이에서 저절로 빠진다
float3 Sunlight(float3 color, float3 positionWS, float breath)
{
    float a = -positionWS.z * RoomUnits;
    float b = -positionWS.x * RoomUnits;
    float h = (positionWS.y - FloorY) * RoomUnits;
    // 시선을 따라가면 a, b, 높이가 같이 늘어난다. 구겨진 이불은 평평한 침대 윗면까지 옮겨 무늬가 일그러지지 않게 한다
    float t = BedTop - h;
    float2 top = float2(a, b) + t;
    if (abs(t) < 40.0 && all(top > BedArea.xy - 20.0) && all(top < BedArea.zw))
    {
        a = top.x;
        b = top.y;
        h = BedTop;
    }
    // 앞쪽 침대 기둥은 비추지 않는다
    if (abs(a - BedArea.z) < 14.0 && abs(b - BedArea.w) < 14.0)
    {
        return color;
    }
    float2 window = float2(a - SunDrift * b, h + SunSlope * b);
    float2 mullion = abs(window - SunMullion);
    float2 inside = min(window - SunWindow.xy, SunWindow.zw - window);
    if (b < SunNearest || any(inside < 0.0) || mullion.x < 8.0 || mullion.y < 9.0)
    {
        return color;
    }
    color = ScreenBlend(color, SunOuter * breath);
    if (all(inside >= 11.0) && mullion.x >= 19.0 && mullion.y >= 20.0)
    {
        color = ScreenBlend(color, SunInner * breath);
    }
    return color;
}

// 비스듬한 줄이 dur장 동안 상자를 지나간다
float3 Sheen(float3 color, int2 p, int frame, int start, int dur, float4 box, float3 tint)
{
    int i = (frame - start + LoopFrames) % LoopFrames;
    if (i < dur)
    {
        float from = box.x + box.y;
        int position = (int)(from + (box.z + box.w - from) * (i + 0.5) / dur);
        int offset = p.x + p.y - position;
        if ((offset >= 0 && offset <= 3) || offset == 7)
        {
            color = ScreenBlend(color, tint);
        }
    }
    return color;
}

bool InStar(int2 d, int arm)
{
    int2 n = abs(d);
    return (min(n.x, n.y) == 0 && max(n.x, n.y) <= arm) || (arm >= 2 && n.x == 1 && n.y == 1);
}

float3 Sparkles(float3 color, int2 p, int frame)
{
    for (int s = 0; s < StarCount; s++)
    {
        int i = (frame - Stars[s].z + LoopFrames) % LoopFrames;
        int2 d = p - Stars[s].xy;
        if (i >= 9 || abs(d.x) > 4 || abs(d.y) > 4)
        {
            continue;
        }
        int arm = StarArms[i];
        if (InStar(d, arm))
        {
            int2 n = abs(d);
            color = min(n.x, n.y) == 0 && n.x + n.y == arm ? StarArm : StarCore;
        }
        else if (InStar(d + int2(1, 0), arm) || InStar(d - int2(1, 0), arm)
            || InStar(d + int2(0, 1), arm) || InStar(d - int2(0, 1), arm))
        {
            color = lerp(color, StarRim, 0.68);
        }
    }
    return color;
}

float3 Dust(float3 color, int2 p, int frame)
{
    if (any(p < MoteBounds.xy) || any(p > MoteBounds.zw))
    {
        return color;
    }
    for (int m = 0; m < MoteCount; m++)
    {
        float t = frac((float)frame / LoopFrames + Motes[m].z);
        if (t >= 0.8)
        {
            continue;
        }
        int2 at = int2((int)Motes[m].x + (int)(7.0 * sin(6.2831853 * (t * 1.5 + Motes[m].w))),
            (int)Motes[m].y - (int)(70.0 * t)) / 2;
        int2 d = p - at;
        if (any(d < -1) || any(d > 2))
        {
            continue;
        }
        bool small = t < 0.06 || t > 0.74;
        bool sideX = d.x == -1 || d.x == 2;
        bool sideY = d.y == -1 || d.y == 2;
        if (!small && sideX != sideY)
        {
            color = lerp(color, MoteRim, 0.38);
        }
        if (small ? all(d == 0) : !sideX && !sideY)
        {
            color = StarCore;
        }
    }
    return color;
}

// color는 sRGB. 방의 물건이 있는 점에만 부른다
float3 RoomLight(float3 color, int2 pixel, float3 positionWS, bool outline)
{
    int2 size = (int2)_ScreenParams.xy;
    int2 p = int2(pixel.x - size.x / 2 + 270, size.y / 2 + 599 - pixel.y);
    float clock = _RoomClock > 0.0 ? _RoomClock : _Time.y;
    int frame = (int)(frac(clock / (LoopFrames * 0.1)) * LoopFrames) % LoopFrames;

    // 동전 더미: 바닥에서 올라온 노란 점만
    bool coin = all(p >= int2(372, 645)) && all(p <= int2(436, 704)) && color.r > 200.0 / 255.0
        && color.g > 120.0 / 255.0 && color.b < 108.0 / 255.0 && positionWS.y > FloorY + 0.03;

    color += RoomLift * color * (1.0 - color);
    float grey = dot(color, float3(0.299, 0.587, 0.114));
    color = saturate(grey + (color - grey) * RoomSaturation);
    color = min(color, 254.0 / 255.0);

    if (!outline && _RoomStill < 2.0)
    {
        color = Sunlight(color, positionWS, 1.0 + SunBreath * sin(6.2831853 * frame / LoopFrames));
    }

    if (_RoomStill > 0.0)
    {
        return color;
    }

    // 창유리. 아래위 변이 오른벽을 따라 기울어 있다
    float glassTop = p.y - (p.x - 356) * 0.5833;
    if (p.x >= 356 && p.x <= 440 && glassTop >= 421.0 && glassTop <= 498.0)
    {
        color = Sheen(color, p, frame, 6, 6, float4(356, 421, 440, 547), float3(1.0, 1.0, 0.96) * 0.75);
    }
    if (coin)
    {
        color = Sheen(color, p, frame, 20, 12, float4(372, 645, 436, 704), float3(1.0, 0.98, 0.82) * 0.85);
    }

    color = Dust(color, p, frame);
    return Sparkles(color, p, frame);
}
#endif
