# 햄스터 동전 하숙집 1차 계획: 먼저 확인 + 합치기 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Unity 6.7로 갈 수 있는지 폰에서 확인하고, 임시 그림으로 합치기 한 판이 끝까지 돌아가게 만든다.

**Architecture:** 규칙은 Unity를 쓰지 않는 C# 어셈블리(`Hamster.Rules`)에 두고 `dotnet test`로 시험한다. 다음 게임에서도 쓸 기능은 개인 라이브러리 패키지(`com.projecth.kit`)에 둔다. Unity 쪽(`Hamster.Game`)은 규칙을 부르고 화면에 보여 주기만 한다. 장면마다 시작 코드 하나가 눈에 보이는 순서로 나머지를 켠다.

**Tech Stack:** Unity 6000.7.1f1, URP, IL2CPP, 2D 물리(`Rigidbody2D`), Google Mobile Ads 11.8.0, Unity Pipeline 패키지, NUnit, Blender 5.3.1

**Spec:** `docs/superpowers/specs/2026-12-25-hamster-game-design.md`

## 전체 계획에서의 위치

설계 9번의 단계를 네 계획으로 나눈다. 뒤 계획은 앞 계획이 끝난 뒤 그때 알게 된 것으로 쓴다.

| 계획 | 설계의 단계 | 끝나면 볼 수 있는 것 |
|---|---|---|
| **1차 (이 문서)** | 0, 1 | 폰에서 합치기 한 판, 도트로 보이는 3D 방 한 칸 |
| 2차 | 2, 3 | 돈 저장, 이어 하기 광고, 가구, 이사, 다람쥐와 월세 |
| 3차 | 4 | 정식 그림, 말풍선, 움직임, 소리 |
| 4차 | 5, 6 | 최적화, 스토어 준비 |

## Global Constraints

- Unity 6000.7.1f1. 0단계에서 막히면 6000.3으로 바꾼다 (작업 5에서 사용자가 결정)
- 모바일 빌드는 IL2CPP. CoreCLR, Physics Core 2D 컴포넌트는 쓰지 않는다
- 최소 기기: 안드로이드 8.0(API 26), iOS 16.0. 세로 화면만
- 외부 패키지는 Google Mobile Ads와 LitMotion만. LitMotion은 3차 계획에서 넣는다. Unity가 만든 패키지는 예외
- 광고는 구글의 시험용 ID만 쓴다
- 동전 값: 1, 5, 10, 50, 100, 500, 1,000, 5,000, 10,000, 50,000원. 떨어지는 동전은 앞의 다섯 가지, 확률은 같다
- 매 프레임 메모리 할당 0바이트, 초당 60번(16.6ms), 동전 60개까지
- 방 화면: 삼각형 50,000개, SetPass 30 이하
- `Hamster.Rules`와 `Kit.Core`에서는 `UnityEngine`을 쓰지 않는다 (`noEngineReferences: true`)
- `Kit.*`은 `Hamster.*`과 외부 패키지를 참조하지 않는다. 쓰지 않는 기능은 넣지 않는다
- 게임오버 선에는 글자를 쓰지 않는다
- 다른 프로젝트의 코드는 옮기지 않는다. 모든 코드를 새로 쓴다
- 코드 모양: 네임스페이스 `Hamster.*`, 비공개 필드 `_camelCase`, `[SerializeField] private`, 중괄호는 새 줄, 공백 4칸, CRLF, UTF-8. 주석은 한국어로 이유만 쓴다. 파일 하나에 타입 하나
- 광고 앱 ID처럼 바뀌는 값과 비밀번호, 서명 파일은 저장소에 넣지 않는다. 구글의 공개 시험용 ID는 예외

## Review Focus

1. 광고를 끝까지 본 알림과 닫힘 알림이 거꾸로 오거나 두 번 온다: 보상은 정확히 한 번 (작업 2)
2. 폰 화면 비율이 다르다(19.5:9, 태블릿 4:3): 도트가 정수 배로 커지고 판이 잘리지 않는다 (작업 3, 7)
3. 같은 동전 세 개가 같은 물리 계산에서 닿는다: 한 쌍만 합쳐지고 하나는 남는다 (작업 7)
4. 떨어지는 중인 동전이 선을 지나간다: 게임오버가 아니다 (작업 6, 8)
5. 손가락 두 개로 누르거나 버튼 위에서 손을 뗀다: 동전이 두 번 떨어지거나 엉뚱하게 떨어지지 않는다 (작업 7)

## 파일 구조

```
D:\ProjectH\
  game\                              Unity 프로젝트
    Packages\com.projecth.kit\       개인 라이브러리
      Runtime\Core\                 Kit.Core (Unity 사용 금지)
        RewardedAdSettlement.cs      광고 한 번의 결과를 한 번만 확정
        PixelGrid.cs                 도트 배율과 카메라 맞춤 계산
      Runtime\Unity\                Kit.Unity
        IRewardedAd.cs, FakeRewardedAd.cs
        SafeArea.cs
        SpriteClipSet.cs, SpriteClipPlayer.cs   2D 동작 묶음과 재생
    Assets\Scripts\Rules\            Hamster.Rules (Unity 사용 금지)
      MergeConfig.cs                 합치기 수치 묶음
      MergeRun.cs                    한 판의 규칙과 번 돈
      MergeResult.cs                 합친 결과
      LineRule.cs                    선 위에 머문 시간 규칙
    Assets\Scripts\Game\             Hamster.Game
      Ads\AdMobRewardedAd.cs
      Merge\                         MergeConfigAsset, Coin, CoinPool, MergeBoard, DropInput, MergeHud, MergeSceneBoot
      Room\                          PixelRoomCamera, BillboardSprite
    Assets\Scripts\Editor\           BuildAndroid, ArtImportRules
    Assets\Shaders\                  PixelLit.shader, PixelOutline.shader
    Assets\Scenes\                   Merge.unity, RoomTest.unity, AdTest.unity
    Assets\Tests\PlayMode\           Hamster.PlayTests
  tests\Rules.Tests\                 dotnet test 프로젝트. Rules와 Kit.Core의 .cs를 그대로 포함
  tools\blender\export_room.py       make_room.py의 모델을 FBX로 내보냄
  docs\art\ref\                      기준 그림 (햄스터, 방)
  docs\checks\2026-12-foundation.md  0단계 확인 결과
```

---

### Task 1: 저장소, Unity 프로젝트, 폰에 올라가는 빈 앱

**Files:**
- Create: `.gitignore`, `.gitattributes`, `.editorconfig`, `game/` 프로젝트, `game/Assets/Scripts/Rules/Hamster.Rules.asmdef`, `game/Assets/Scripts/Game/Hamster.Game.asmdef`, `game/Assets/Scripts/Editor/Hamster.Editor.asmdef`, `game/Packages/com.projecth.kit/package.json`, `game/Packages/com.projecth.kit/Runtime/Core/Kit.Core.asmdef`, `game/Packages/com.projecth.kit/Runtime/Unity/Kit.Unity.asmdef`, `game/Assets/Scripts/Editor/BuildAndroid.cs`, `docs/art/ref/hamster.png`, `docs/art/ref/room-pixel.png`

**Interfaces:**
- Produces: `Hamster.EditorTools.BuildAndroid.Development()` (개발용 APK를 `game/Builds/dev.apk`에 만드는 정적 메서드), 다섯 어셈블리. 방향은 `Hamster.Editor → Hamster.Game → Hamster.Rules`, `Hamster.Game → Kit.Unity → Kit.Core`

- [x] **Step 1:** `D:\ProjectH`에서 `git init -b main`. `.gitignore`는 Unity 표준 목록(`game/Library/`, `game/Temp/`, `game/Logs/`, `game/UserSettings/`, `game/Builds/`, `*.csproj`는 `tests/`만 제외하고 무시)에 `.superpowers/`, `*.keystore`, `*.blend1`을 더한다. `.gitattributes`는 `*.png *.fbx *.blend *.wav *.ogg *.ttf`를 LFS로, `*.cs`를 `text eol=crlf`로 둔다
- [x] **Step 2:** `.superpowers/room3d/hamster.png`와 `room-pixel.png`를 `docs/art/ref/`로 복사하고, 설계 문서의 두 경로를 새 위치로 고친다
- [ ] **Step 3:** 프로젝트를 만든다. Unity Cloud에는 연결하지 않는다

```powershell
unity projects create game --output-dir D:\ProjectH --editor-version 6000.7.1f1 --template 3d --no-cloud
```

- [ ] **Step 4:** `unity pipeline install`을 `game`에서 실행하고, Package Manager에서 `2D Sprite`를 넣는다. `manifest.json`에 쓰지 않는 패키지(Visual Scripting, Multiplayer Center, Timeline)가 있으면 뺀다
- [ ] **Step 5:** Player 설정: 회사 이름은 비워 두지 않고 `ProjectH`, 안드로이드 패키지 이름은 임시로 `com.projecth.hamster`(스토어에 올린 뒤에는 못 바꾸므로 4차 계획에서 사용자가 확정), IL2CPP, ARM64만, 최소 API 26, 세로 고정, iOS 최소 16.0
- [ ] **Step 6:** `BuildAndroid.Development()`를 만든다. `BuildOptions.Development`로 등록된 장면을 모두 빌드하고, 실패하면 예외를 던져 명령줄이 0이 아닌 값으로 끝나게 한다
- [ ] **Step 7:** 빌드한다

Run: `unity build D:\ProjectH\game --target Android --execute-method Hamster.EditorTools.BuildAndroid.Development`
Expected: 종료 코드 0, `game/Builds/dev.apk`가 생김

- [ ] **Step 8:** 폰을 USB로 연결해 `adb install -r game/Builds/dev.apk` 뒤 실행한다. 빈 장면이 뜨고 `adb logcat -s Unity`에 예외가 없어야 한다. 폰이 아직 없으면 이 단계만 남겨 두고 다음 작업으로 간다
- [ ] **Step 9:** `git commit -m "chore: Unity 6.7 project with Android build"`

---

### Task 2: 시험용 보상 광고

**Files:**
- Create: `game/Packages/com.projecth.kit/Runtime/Core/RewardedAdSettlement.cs`, `game/Packages/com.projecth.kit/Runtime/Unity/IRewardedAd.cs`, `game/Packages/com.projecth.kit/Runtime/Unity/FakeRewardedAd.cs`, `game/Assets/Scripts/Game/Ads/AdMobRewardedAd.cs`, `game/Assets/Scenes/AdTest.unity`, `tests/Rules.Tests/Rules.Tests.csproj`
- Test: `tests/Rules.Tests/RewardedAdSettlementTests.cs`

**Interfaces:**
- Produces:

```csharp
namespace Kit.Core
{
    public enum AdOutcome { Pending, Rewarded, Closed, Failed }

    // 광고를 한 번 보여 줄 때마다 새로 만든다
    public sealed class RewardedAdSettlement
    {
        public AdOutcome Outcome { get; }
        public event Action<AdOutcome> Settled;      // 정확히 한 번
        public void OnRewardEarned();
        public void OnClosed(double now);            // 바로 확정하지 않고 보상 알림을 1초 기다림
        public void OnFailed();
        public void Tick(double now);
    }
}

namespace Kit.Unity
{
    public interface IRewardedAd
    {
        bool IsReady { get; }
        bool IsShowing { get; }
        void Load();
        bool TryShow(Action<AdOutcome> onSettled);   // 준비 안 됨, 이미 보여 주는 중이면 false
    }
}
```

- [ ] **Step 1:** `Rules.Tests.csproj`를 만든다. `net11.0`, `LangVersion` 9.0, NUnit, `<Compile>`로 `game/Assets/Scripts/Rules`와 `game/Packages/com.projecth.kit/Runtime/Core`의 `.cs`를 모두 포함
- [ ] **Step 2:** 실패하는 시험을 쓴다

```csharp
[Test] public void Reward_then_close_settles_once_as_rewarded()
{
    var s = new RewardedAdSettlement(); var seen = new List<AdOutcome>(); s.Settled += seen.Add;
    s.OnRewardEarned(); s.OnClosed(10); s.Tick(20);
    Assert.That(seen, Is.EqualTo(new[] { AdOutcome.Rewarded }));
}
[Test] public void Close_then_late_reward_within_one_second_is_rewarded()
{
    var s = new RewardedAdSettlement(); var seen = new List<AdOutcome>(); s.Settled += seen.Add;
    s.OnClosed(10); s.Tick(10.5); s.OnRewardEarned(); s.Tick(12);
    Assert.That(seen, Is.EqualTo(new[] { AdOutcome.Rewarded }));
}
[Test] public void Close_without_reward_settles_closed_after_one_second()
{
    var s = new RewardedAdSettlement(); s.OnClosed(10);
    s.Tick(10.9); Assert.That(s.Outcome, Is.EqualTo(AdOutcome.Pending));
    s.Tick(11.0); Assert.That(s.Outcome, Is.EqualTo(AdOutcome.Closed));
}
[Test] public void Duplicate_and_late_callbacks_are_ignored()
{
    var s = new RewardedAdSettlement(); var seen = new List<AdOutcome>(); s.Settled += seen.Add;
    s.OnFailed(); s.OnRewardEarned(); s.OnRewardEarned(); s.OnClosed(1); s.Tick(9);
    Assert.That(seen, Is.EqualTo(new[] { AdOutcome.Failed }));
}
```

- [ ] **Step 3:** Run: `dotnet test tests/Rules.Tests` / Expected: 컴파일 실패(`RewardedAdSettlement` 없음)
- [ ] **Step 4:** `RewardedAdSettlement`를 만들고 다시 실행한다. Expected: 4개 통과
- [ ] **Step 5:** `manifest.json`에 OpenUPM 저장소(`https://package.openupm.com`, 범위 `com.google`)와 `com.google.ads.mobile` 11.8.0을 넣는다. 앱 ID는 구글의 시험용 앱 ID, 보상 광고 단위는 안드로이드 `ca-app-pub-3940256099942544/5224354917`, 아이폰 `ca-app-pub-3940256099942544/1712485313`
- [ ] **Step 6:** `AdMobRewardedAd`를 만든다. `MobileAds.RaiseAdEventsOnUnityMainThread = true`로 알림을 메인 스레드에서 받는다. 한 번 쓴 광고는 버리고 다음 것을 부른다. 불러오기가 실패하면 30초 뒤에 다시 부르고, 연속 5번까지만 한다. `FakeRewardedAd`는 결과를 미리 정해 바로 돌려준다
- [ ] **Step 7:** `AdTest` 장면에 버튼 하나와 결과 글자 하나를 두고 빌드한다. 폰에서 끝까지 보기, 중간에 닫기, 비행기 모드 세 가지를 해 본다
Expected: `Rewarded`, `Closed`, 버튼이 꺼지고 「지금은 광고가 없어요」
- [ ] **Step 8:** `git commit -m "feat: test rewarded ad with single settlement"`

---

### Task 3: Blender 방을 도트로 보이게 옮기기

**Files:**
- Create: `tools/blender/export_room.py`, `game/Assets/Art/Room/*.fbx`, `game/Assets/Art/Room/palette.png`, `game/Assets/Shaders/PixelLit.shader`, `game/Assets/Shaders/PixelOutline.shader`, `game/Packages/com.projecth.kit/Runtime/Core/PixelGrid.cs`, `game/Assets/Scripts/Game/Room/PixelRoomCamera.cs`, `BillboardSprite.cs`, `game/Assets/Scripts/Editor/ArtImportRules.cs`, `game/Assets/Scenes/RoomTest.unity`
- Test: `tests/Rules.Tests/PixelGridTests.cs`

**Interfaces:**
- Consumes: `tools/blender/make_room.py`의 가구 함수(`bed`, `lamp`, `plant`, `tv_table`, `picture`, `rug`, `window`, `floor`, `walls`)와 `ELEV`(35.5도), `PPU`(60)
- Produces:

```csharp
public readonly struct PixelGrid
{
    public int Scale { get; }            // 도트 한 칸이 화면 몇 픽셀인지
    public int Width { get; }            // 작게 그릴 그림의 크기
    public int Height { get; }
    // 최소 크기가 다 들어가는 가장 큰 정수 배
    public static PixelGrid Fit(int screenWidth, int screenHeight, int minWidth, int minHeight);
    public static float Snap(float value, float pixelsPerUnit);
}
```

- [ ] **Step 1:** 실패하는 시험을 쓴다

```csharp
// 방: 최소 540x720
[TestCase(1080, 1440, 540, 720, 2, 540, 720)]
[TestCase(1080, 2400, 540, 720, 2, 540, 1200)]
[TestCase(1440, 3120, 540, 720, 2, 720, 1560)]
[TestCase(480, 800, 540, 720, 1, 480, 800)]
// 합치기 판: 최소 510x820
[TestCase(1080, 1920, 510, 820, 2, 540, 960)]
[TestCase(720, 1600, 510, 820, 1, 720, 1600)]
[TestCase(1620, 2160, 510, 820, 2, 810, 1080)]
public void Fit_uses_largest_integer_scale(int w, int h, int minW, int minH, int scale, int gw, int gh)
{
    var g = PixelGrid.Fit(w, h, minW, minH);
    Assert.That((g.Scale, g.Width, g.Height), Is.EqualTo((scale, gw, gh)));
}
[Test] public void Snap_moves_to_nearest_pixel() =>
    Assert.That(PixelGrid.Snap(0.026f, 60f), Is.EqualTo(2f / 60f).Within(1e-6f));
```

- [ ] **Step 2:** Run: `dotnet test tests/Rules.Tests` / Expected: 컴파일 실패. `PixelGrid`를 만든다. 배율은 `max(1, min(가로 / 최소 가로, 세로 / 최소 세로))`(정수 나눗셈), 크기는 화면 크기를 배율로 나눈 몫. 다시 실행해 모두 통과
- [ ] **Step 3:** `export_room.py`는 `make_room.py`의 함수를 불러 가구마다 FBX 하나를 내보낸다. 바닥 가운데를 기준점으로 하고, Unity 축에 맞추고, 크기는 1단위 = 바닥 한 칸이다. 삼각형 1,500개 이하, 재질 1개, 기준점 높이 0을 확인하고 하나라도 어긋나면 이름을 출력하고 종료 코드 1로 끝낸다

Run: `& "C:\Program Files\Blender Foundation\Blender 5.3\blender.exe" -b --python tools/blender/export_room.py`
Expected: 가구마다 `OK 이름 삼각형수`, 종료 코드 0

- [ ] **Step 4:** `ArtImportRules`(`AssetPostprocessor`): `Assets/Art/` 아래 그림은 Point 필터, 밉맵 끔, 60 PPU. 모델은 재질을 새로 만들지 않고 읽기 전용으로 가져온다
- [ ] **Step 5:** `PixelLit.shader`: 빛을 3단계로 나누고, 단계마다 색을 `palette.png`의 가로줄에서 고른다(가로 32칸 = 색, 세로 3줄 = 어두움, 보통, 밝음). 그림자 받기, 추가 조명 하나(스탠드)도 같은 단계로 더한다. SRP Batcher와 맞게 만든다
- [ ] **Step 6:** `PixelOutline.shader`를 URP의 Full Screen Pass로 넣는다. 깊이와 노멀이 옆 픽셀과 크게 다르면 어두운 갈색 1픽셀을 그린다. 불투명 물체를 그린 직후에 실행하고 햄스터는 그 뒤에 그려, 햄스터에 외곽선이 두 번 생기지 않게 한다
- [ ] **Step 7:** `PixelRoomCamera`: 직교 카메라를 35.5도로 두고 `PixelGrid` 크기의 `RenderTexture`에 그린 뒤 정수 배로 화면에 띄운다. 카메라 위치는 카메라의 오른쪽, 위쪽 축에서 `Snap`한다. 화면 크기가 바뀌면 다시 만든다
- [ ] **Step 8:** `BillboardSprite`: 햄스터를 바닥에 똑바로 세우고 카메라 쪽으로 돌린다. 높이는 `1 / cos(35.5도)`만큼 늘려 화면에서 1:1로 보이게 한다. 투명 순서에서 깊이를 비교하며 그려 가구 뒤에 있는 부분이 가려지게 한다
- [ ] **Step 9:** `RoomTest` 장면을 기준 그림과 같은 배치로 만들고, 햄스터가 침대 앞에서 뒤로 천천히 오가게 한다. 화면을 찍어 `docs/art/ref/room-pixel.png` 옆에 붙인 비교 그림을 만든다
Expected: 침대 뒤에서 몸이 가려짐, 표면 색이 32색의 3단계 안에 있음, 움직일 때 외곽선이 깜빡이지 않음
- [ ] **Step 10:** 폰에서 개발용 빌드로 60초 동안 재고, 프레임 시간, SetPass, 삼각형 수를 적는다. 기준은 16.6ms, 30, 50,000
- [ ] **Step 11:** `git commit -m "feat: pixel-look 3D room with 2D hamster"`

---

### Task 4: 햄스터 걷기 그림 시험

**Files:**
- Create: `tools/sprites/make_walk.py`, `docs/checks/walk/`(후보 그림), `game/Assets/Art/Hamster/walk.png`, `game/Packages/com.projecth.kit/Runtime/Unity/SpriteClipSet.cs`, `SpriteClipPlayer.cs`, `game/Assets/Art/Hamster/HamsterClips.asset`
- Test: `game/Assets/Tests/PlayMode/SpriteClipPlayerTests.cs`

**Interfaces:**
- Consumes: `docs/art/ref/hamster.png`(70x96, 24색)
- Produces: `walk.png`. 한 칸 70x96, 4칸 가로로 이어 붙임, 발바닥 높이 같음

```csharp
[Serializable] public sealed class SpriteClip { public string Name; public Sprite[] Frames; public float FramesPerSecond; public bool Loop; }
public sealed class SpriteClipSet : ScriptableObject { public SpriteClip Find(string name); }   // 없으면 이름을 담은 예외
public sealed class SpriteClipPlayer : MonoBehaviour
{
    public void Play(string clipName);     // 같은 동작을 다시 부르면 처음으로 돌아가지 않음
    public string Current { get; }
    public event Action<string> Finished;  // 반복하지 않는 동작이 끝났을 때 한 번
    public void Tick(float deltaTime);     // Update가 부른다
}
```

- [ ] **Step 1:** 이 PC의 ComfyUI로 기준 햄스터를 참고 그림으로 넣어 걷는 자세 4장을 여러 벌 뽑는다. 시도는 세 번까지. 도트 격자와 색은 기준 그림의 24색에 맞춰 다시 줄인다
- [ ] **Step 2:** 기준 그림을 두 부분(몸, 발)으로 나눠 위아래로 1~3픽셀 움직이는 방식도 같은 크기로 만든다
- [ ] **Step 3:** 두 방식을 각각 움직이는 그림으로 만들어 아티팩트로 보여 주고 사용자가 고른다. 얼굴과 줄무늬가 장마다 달라지면 AI 방식은 떨어뜨린다
- [ ] **Step 4:** 실패하는 시험을 쓰고 `SpriteClipSet`, `SpriteClipPlayer`를 만들어 통과시킨다. 초당 10장짜리 4장 동작에서 `Tick(0.35f)` 뒤 네 번째 그림, 반복 동작은 `Tick(0.1f)`를 더하면 첫 번째 그림, 반복하지 않는 동작은 마지막 그림에 머물고 `Finished`가 한 번만 온다
- [ ] **Step 5:** 고른 것을 `walk.png`로 만들고 `HamsterClips.asset`에 넣어 `RoomTest`의 햄스터가 걷게 한다. `git commit -m "feat: hamster walk cycle"`

---

### Task 5: 확인 결과를 보고 엔진 확정 (사용자 결정)

**Files:**
- Create: `docs/checks/2026-12-foundation.md`
- Modify: `docs/superpowers/specs/2026-12-25-hamster-game-design.md` (3번, 7번, 11번)

- [ ] **Step 1:** 결과 표를 쓴다. 칸은 항목, 기준, 잰 값, 통과 여부. 항목은 안드로이드 빌드, 시험용 광고 세 가지 경우, 방 프레임 시간, SetPass, 가려짐, 카메라 떨림, 걷기 그림. 재지 못한 것은 「못 잼」과 이유를 쓴다
- [ ] **Step 2:** 사용자에게 표와 방 비교 그림을 보여 주고 세 가지를 정한다: 6.7로 계속할지 6000.3으로 바꿀지, 도트 방으로 계속할지, 최적화 기준을 고칠지
- [ ] **Step 3:** 답을 설계 문서에 적고 `git commit -m "docs: foundation check results"`

작업 6은 이 결정과 상관없으므로 폰을 기다리는 동안 먼저 해도 된다.

---

### Task 6: 합치기 규칙

**Files:**
- Create: `game/Assets/Scripts/Rules/MergeConfig.cs`, `MergeResult.cs`, `MergeRun.cs`, `LineRule.cs`
- Test: `tests/Rules.Tests/MergeRunTests.cs`, `LineRuleTests.cs`

**Interfaces:**
- Produces:

```csharp
public sealed class MergeConfig
{
    public MergeConfig(int[] coinValues, int dropTierCount, int topPairReward, float lineSeconds);
    public int TierCount { get; }
    public int ValueOf(int tier);
    public int DropTierCount { get; }
    public int TopPairReward { get; }
    public float LineSeconds { get; }
    public static MergeConfig Default();   // 설계 4번의 값
}

public readonly struct MergeResult
{
    public bool CreatesCoin { get; }
    public int NewTier { get; }            // CreatesCoin이 false면 -1
    public int Earned { get; }
}

public sealed class MergeRun
{
    public MergeRun(MergeConfig config, System.Random random);
    public int NextTier { get; }
    public long Earned { get; }
    public bool IsOver { get; }
    public event Action<long> EarnedChanged;    // 바뀐 뒤의 합계
    public int TakeNext();                      // 지금 것을 돌려주고 다음 것을 뽑음
    public MergeResult Merge(int tier);
    public void End();
}

public static class LineRule
{
    // 멈춘 동전이 선 위에 머문 시간. 떨어지는 중이거나 선 아래면 0으로 돌아간다
    public static float Advance(float seconds, bool settled, bool aboveLine, float deltaTime);
}
```

- [ ] **Step 1:** 실패하는 시험을 쓴다

```csharp
[TestCase(0, 1, 5)] [TestCase(2, 3, 50)] [TestCase(8, 9, 50000)]
public void Merge_creates_next_coin_and_earns_its_value(int tier, int newTier, int earned)
{
    var run = new MergeRun(MergeConfig.Default(), new Random(1));
    var r = run.Merge(tier);
    Assert.That((r.CreatesCoin, r.NewTier, r.Earned), Is.EqualTo((true, newTier, earned)));
    Assert.That(run.Earned, Is.EqualTo(earned));
}
[Test] public void Two_top_coins_vanish_and_earn_100000()
{
    var run = new MergeRun(MergeConfig.Default(), new Random(1));
    var r = run.Merge(9);
    Assert.That((r.CreatesCoin, r.NewTier, r.Earned), Is.EqualTo((false, -1, 100000)));
}
[Test] public void Building_one_10000_coin_from_1000s_earns_20000()
{
    var run = new MergeRun(MergeConfig.Default(), new Random(1));
    run.Merge(6); run.Merge(6); run.Merge(7);
    Assert.That(run.Earned, Is.EqualTo(20000));
}
[Test] public void Drops_only_first_five_tiers_about_equally()
{
    var run = new MergeRun(MergeConfig.Default(), new Random(7));
    var counts = new int[10];
    for (int i = 0; i < 10000; i++) counts[run.TakeNext()]++;
    Assert.That(counts.Skip(5), Is.All.Zero);
    Assert.That(counts.Take(5), Is.All.InRange(1800, 2200));
}
[Test] public void TakeNext_returns_the_previewed_coin()
{
    var run = new MergeRun(MergeConfig.Default(), new Random(3));
    int shown = run.NextTier;
    Assert.That(run.TakeNext(), Is.EqualTo(shown));
}
[Test] public void Nothing_is_earned_after_the_run_ends()
{
    var run = new MergeRun(MergeConfig.Default(), new Random(1)); run.End();
    Assert.Throws<InvalidOperationException>(() => run.Merge(0));
    Assert.That(run.Earned, Is.Zero);
}
[Test] public void Line_time_counts_only_settled_coins_above_the_line()
{
    Assert.That(LineRule.Advance(0.5f, true, true, 0.1f), Is.EqualTo(0.6f).Within(1e-5f));
    Assert.That(LineRule.Advance(0.5f, false, true, 0.1f), Is.Zero);
    Assert.That(LineRule.Advance(0.5f, true, false, 0.1f), Is.Zero);
}
```

- [ ] **Step 2:** Run: `dotnet test tests/Rules.Tests` / Expected: 컴파일 실패
- [ ] **Step 3:** 네 파일을 만든다. `MergeConfig` 생성자는 값이 커지는 순서가 아니거나 `dropTierCount`가 범위를 벗어나면 `ArgumentException`을 던진다. `Default()`의 `LineSeconds`는 1
- [ ] **Step 4:** Run: `dotnet test tests/Rules.Tests` / Expected: 모두 통과
- [ ] **Step 5:** `git commit -m "feat: merge rules"`

---

### Task 7: 동전이 떨어지고 합쳐지는 판

**Files:**
- Create: `game/Assets/Scripts/Game/Merge/MergeConfigAsset.cs`, `Coin.cs`, `CoinPool.cs`, `MergeBoard.cs`, `DropInput.cs`, `MergeSceneBoot.cs`, `game/Assets/Scenes/Merge.unity`, `game/Assets/Art/Coins/temp/`(지금 있는 동전 10개), `game/Assets/Tests/PlayMode/Hamster.PlayTests.asmdef`
- Test: `game/Assets/Tests/PlayMode/MergeBoardTests.cs`

**Interfaces:**
- Consumes: 작업 6의 `MergeRun`, `MergeConfig`, 작업 3의 `PixelGrid`
- Produces:

```csharp
public sealed class MergeConfigAsset : ScriptableObject
{
    public MergeConfig ToRules();
    public float RadiusOf(int tier);
    public Sprite SpriteOf(int tier);
}
public sealed class Coin : MonoBehaviour
{
    public int Tier { get; }
    public bool IsMerging { get; }       // 이미 짝을 찾은 동전
    public bool IsSettled { get; }       // 다른 것에 닿은 적이 있고 속도가 0.2 아래
    public float SecondsAboveLine { get; set; }
}
public sealed class CoinPool : MonoBehaviour
{
    public Coin Get(int tier, Vector2 position);
    public void Release(Coin coin);
}
public sealed class MergeBoard : MonoBehaviour
{
    public void Begin(MergeRun run);
    public bool TryDrop(float x);        // 0.5초 안에 다시 부르면 false
    public IReadOnlyList<Coin> Coins { get; }
    public void Step(float deltaTime);   // FixedUpdate가 부른다. 짝 합치기와 선 검사
    public event Action<MergeResult, Vector2> Merged;
}
```

판의 크기(1단위 = 60도트): 안쪽 가로 8, 바닥 y = -6, 선 y = 4, 떨어뜨리는 높이 y = 5.5. 반지름은 1원부터 0.40, 0.50, 0.64, 0.80, 0.98, 1.20, 1.44, 1.70, 2.00, 2.33. 재질은 탄성 0.05, 마찰 0.3. 모두 `MergeConfigAsset`이나 장면에서 조절할 수 있다.

- [ ] **Step 1:** 실패하는 PlayMode 시험을 쓴다. 물리는 `Physics2D.simulationMode = Script`로 두고 시험이 직접 돌린다

```csharp
[UnityTest] public IEnumerator Two_same_coins_become_one_at_the_middle()
    // 단계 0 동전 둘을 x = -0.3, 0.3에 놓고 1초 진행
    // Coins.Count == 1, Coins[0].Tier == 1, |Coins[0].x| < 0.2, run.Earned == 5
[UnityTest] public IEnumerator Three_touching_coins_merge_only_one_pair()
    // 단계 0 동전 셋을 서로 닿게 놓고 Physics2D.Simulate(0.02f) 한 번
    // 단계 1이 1개, 단계 0이 1개, run.Earned == 5
[UnityTest] public IEnumerator Two_top_coins_leave_an_empty_board()
    // 단계 9 둘. Coins.Count == 0, run.Earned == 100000
[UnityTest] public IEnumerator Second_drop_within_half_a_second_is_refused()
    // TryDrop(0) == true, 바로 TryDrop(0) == false, 0.5초 뒤 true
[UnityTest] public IEnumerator Drop_is_kept_inside_the_walls()
    // TryDrop(100) 뒤 동전의 x + 반지름 <= 4
[UnityTest] public IEnumerator Reused_coin_starts_clean()
    // 합쳐져 돌아온 동전을 다시 꺼내면 IsMerging == false, SecondsAboveLine == 0, 속도 0
```

- [ ] **Step 2:** Run: `unity test D:\ProjectH\game --mode PlayMode --filter MergeBoardTests` / Expected: 컴파일 실패
- [ ] **Step 3:** 구현한다. 충돌 알림에서는 짝만 표시하고(`IsMerging`), 실제 합치기는 물리 계산이 끝난 뒤 `MergeBoard`가 한꺼번에 한다. 짝은 두 동전 중 번호가 작은 쪽이 한 번만 등록한다. `CoinPool`은 `UnityEngine.Pool.ObjectPool<Coin>`으로 60개를 미리 만든다
- [ ] **Step 4:** `DropInput`: 첫 번째 손가락만 따라간다. 버튼 위에서 시작한 손가락은 무시한다. 손을 떼면 `TryDrop`. 손가락이 취소되면(전화가 오거나 앱이 뒤로 감) 떨어뜨리지 않는다. 시험 `Second_finger_and_ui_touch_do_not_drop`을 더해 확인한다
- [ ] **Step 5:** 카메라는 `PixelGrid.Fit(가로, 세로, 510, 820)`의 크기를 쓴다. 판 안쪽 가로 8단위(480도트)와 양쪽 벽, y = -6.5부터 7까지(810도트)가 들어가는 크기다. 1080x2400, 1080x1920, 1620x2160에서 찍어 양쪽 벽이 모두 보이는지 확인한다
- [ ] **Step 6:** Run: 같은 시험 / Expected: 7개 통과
- [ ] **Step 7:** `git commit -m "feat: coin merge board"`

---

### Task 8: 게임오버, 번 돈 표시, 다시 하기

**Files:**
- Create: `game/Assets/Scripts/Game/Merge/MergeHud.cs`, `game/Packages/com.projecth.kit/Runtime/Unity/SafeArea.cs`, `game/Assets/Art/Fonts/Jua.ttf`와 라이선스 파일
- Modify: `MergeBoard.cs`, `MergeSceneBoot.cs`
- Test: `game/Assets/Tests/PlayMode/GameOverTests.cs`

**Interfaces:**
- Consumes: 작업 6의 `LineRule`, `MergeRun.End()`, 작업 7의 `MergeBoard`
- Produces: `MergeBoard.LineCrossed`(`event Action`), `MergeSceneBoot.Restart()`

- [ ] **Step 1:** 실패하는 시험을 쓴다

```csharp
[UnityTest] public IEnumerator Settled_coin_above_the_line_for_one_second_ends_the_run()
    // 선 위에 고정된 받침을 두고 동전을 올림. 0.9초: IsOver == false. 1.2초: IsOver == true
[UnityTest] public IEnumerator Falling_coin_passing_the_line_does_not_end_the_run()
    // TryDrop(0) 뒤 바닥에 닿을 때까지 IsOver == false
[UnityTest] public IEnumerator Restart_clears_coins_and_money()
    // 게임오버 뒤 Restart(). Coins.Count == 0, Earned == 0, TryDrop(0) == true
```

- [ ] **Step 2:** Run: `unity test D:\ProjectH\game --mode PlayMode --filter GameOverTests` / Expected: 실패
- [ ] **Step 3:** 구현한다. 게임오버가 되면 떨어뜨리기를 막고 동전을 멈춘다. 선은 점선 그림만 두고 글자는 넣지 않는다
- [ ] **Step 4:** `MergeHud`: 번 돈(`#,0원`), 다음 동전 그림, 게임오버 창(번 돈, 「다시 하기」). 번 돈 글자는 `EarnedChanged`가 온 프레임의 끝에 한 번만 고친다. 문자열을 새로 만들지 않도록 쉼표를 넣은 숫자를 다시 쓰는 `char[]`에 적고 TextMeshPro의 `SetCharArray`로 넘긴다. 글꼴은 주아(OFL), 라이선스 파일을 옆에 둔다
- [ ] **Step 5:** `SafeArea`: `Screen.safeArea`나 화면 크기가 바뀌면 다시 맞춘다
- [ ] **Step 6:** Run: 두 시험 모음 전체 / Expected: 모두 통과. `dotnet test tests/Rules.Tests`도 통과
- [ ] **Step 7:** `git commit -m "feat: game over, HUD and restart"`

---

### Task 9: 폰에서 한 판 하고 재기

**Files:**
- Create: `game/Assets/Tests/PlayMode/AllocationTests.cs`
- Modify: `docs/checks/2026-12-foundation.md`

- [ ] **Step 1:** 시험 `Board_with_sixty_coins_allocates_nothing`을 쓴다. 동전 60개를 놓고 멈춘 뒤 `Physics2D.Simulate(0.02f)`와 `MergeBoard.Step(0.02f)` 100번을 `Is.Not.AllocatingGCMemory()`로 확인한다. 에디터 자체의 할당이 섞이지 않게 이 두 호출만 잰다
- [ ] **Step 2:** 실패하면 할당한 곳을 고치고 통과시킨다
- [ ] **Step 3:** 개발용 빌드를 폰에 올려 동전 60개에서 60초 동안 프레임 시간과 `GC Allocated In Frame`을 재고 결과 문서에 적는다. 기준은 16.6ms, 0바이트
- [ ] **Step 4:** 사용자가 다섯 판을 해 본다. 판마다 번 돈과 걸린 시간을 적어 한 판 평균이 10,000원에 가까운지 본다. 두 배 넘게 다르면 떨어지는 동전의 종류와 반지름을 고쳐 다시 한다
- [ ] **Step 5:** 작은 동전의 동물이 구분되는지, 한 판 더 하고 싶은지 사용자에게 묻고 결과 문서에 적는다
- [ ] **Step 6:** `git commit -m "test: allocation and phone measurements"`
