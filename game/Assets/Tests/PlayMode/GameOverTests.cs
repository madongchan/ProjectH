using System.Collections;
using Hamster.Game;
using Hamster.Rules;
using NUnit.Framework;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Is = UnityEngine.TestTools.Constraints.Is;
using UnityEngine.TestTools.Constraints;
using Object = UnityEngine.Object;

namespace Hamster.PlayTests
{
    public sealed class GameOverTests
    {
        private const float Step = 0.02f;

        private MergeBoard _board;
        private CoinPool _pool;
        private DropInput _input;
        private MergeSceneBoot _boot;
        private MergeHud _hud;
        private MergeRun _run;
        private GameObject _support;
        private SimulationMode2D _mode;

        [UnitySetUp]
        public IEnumerator Open()
        {
            _mode = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            yield return SceneManager.LoadSceneAsync("Merge");
            yield return null;
            _board = Object.FindAnyObjectByType<MergeBoard>();
            _pool = Object.FindAnyObjectByType<CoinPool>();
            _input = Object.FindAnyObjectByType<DropInput>();
            _boot = Object.FindAnyObjectByType<MergeSceneBoot>();
            _hud = Object.FindAnyObjectByType<MergeHud>();
            _board.enabled = false;
            _run = new MergeRun(MergeConfig.Default(), new System.Random(1));
            _boot.Begin(_run);
        }

        [TearDown]
        public void Restore()
        {
            Physics2D.simulationMode = _mode;
            Object.Destroy(_support);
        }

        private void Advance(float seconds)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / Step); i++)
            {
                Physics2D.Simulate(Step);
                _board.Step(Step);
            }
        }

        // 선 바로 아래의 받침. 위에 놓은 동전은 곧바로 선 위에 멈춘다
        private Coin CoinAboveLine(float x = 0f)
        {
            if (_support == null)
            {
                _support = new GameObject("Support", typeof(BoxCollider2D));
                _support.transform.position = new Vector3(0f, 3.4f, 0f);
                _support.GetComponent<BoxCollider2D>().size = new Vector2(6f, 0.2f);
            }
            return _pool.Get(0, new Vector2(x, 3.9f));
        }

        private void EndRun()
        {
            CoinAboveLine();
            Advance(1.2f);
            Assert.IsTrue(_board.IsOver);
        }

        [UnityTest]
        public IEnumerator Settled_coin_above_the_line_for_one_second_ends_the_run()
        {
            int crossed = 0;
            _board.LineCrossed += () => crossed++;
            CoinAboveLine();
            Advance(0.9f);
            Assert.IsFalse(_board.IsOver);
            Advance(0.3f);
            Assert.IsTrue(_board.IsOver);
            Advance(1f);
            Assert.AreEqual(1, crossed);
            yield break;
        }

        [UnityTest]
        public IEnumerator Falling_coin_passing_the_line_does_not_end_the_run()
        {
            Assert.IsTrue(_board.TryDrop(0f));
            Coin coin = _board.Coins[0];
            for (int i = 0; i < 200; i++)
            {
                Advance(Step);
                Assert.IsFalse(_board.IsOver);
            }
            Assert.IsTrue(coin.IsSettled);
            Assert.Less(coin.Position.y, -4f);
            yield break;
        }

        [UnityTest]
        public IEnumerator Restart_clears_coins_and_money()
        {
            _run.Merge(0);
            EndRun();
            Object.DestroyImmediate(_support);
            _boot.Restart();
            Assert.AreEqual(0, _board.Coins.Count);
            Assert.AreEqual(0, _board.Earned);
            Assert.IsFalse(_board.IsOver);
            Assert.IsFalse(_hud.IsGameOverShown);
            Assert.IsTrue(_input.enabled);
            Assert.IsTrue(_board.TryDrop(0f));
            // 두 번 눌린 두 번째는 새 판을 건드리지 않는다
            _boot.Restart();
            Assert.AreEqual(1, _board.Coins.Count);
            // 다시 꺼낸 동전은 물리가 켜져 있다
            Advance(2f);
            Assert.Less(_board.Coins[0].Position.y, -4f);
            yield break;
        }

        [UnityTest]
        public IEnumerator Game_over_stops_coins_and_input_even_with_a_finger_down()
        {
            var at = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            _input.FingerDown(1, at, false);
            Assert.IsTrue(_input.IsAiming);
            Coin falling = _pool.Get(2, new Vector2(3f, 0f));
            EndRun();
            Vector2 stopped = falling.Position;
            Physics2D.Simulate(0.5f);
            Assert.AreEqual(stopped, falling.Position);
            Assert.IsFalse(_input.enabled);
            Assert.IsFalse(_input.IsAiming);
            _input.FingerUp(1, at, false);
            _input.FingerDown(2, at, false);
            _input.FingerUp(2, at, false);
            Assert.AreEqual(2, _board.Coins.Count);
            Assert.IsFalse(_board.TryDrop(0f));
            // 끝난 뒤 앱이 뒤로 갔다 와도 그대로다
            _input.SendMessage("OnApplicationPause", true, SendMessageOptions.DontRequireReceiver);
            _input.SendMessage("OnApplicationPause", false, SendMessageOptions.DontRequireReceiver);
            Assert.IsTrue(_hud.IsGameOverShown);
            Assert.IsFalse(_input.enabled);
            yield break;
        }

        [UnityTest]
        public IEnumerator Restart_button_appears_only_after_a_moment()
        {
            EndRun();
            Assert.IsTrue(_hud.IsGameOverShown);
            Assert.IsFalse(_hud.Again.gameObject.activeSelf);
            yield return new WaitForSecondsRealtime(1f);
            Assert.IsTrue(_hud.Again.gameObject.activeSelf);
            _hud.Again.onClick.Invoke();
            Assert.IsFalse(_board.IsOver);
            Assert.IsFalse(_hud.IsGameOverShown);
        }

        [UnityTest]
        public IEnumerator Merge_that_clears_the_line_on_the_last_step_keeps_the_run()
        {
            Coin high = CoinAboveLine();
            Advance(0.5f);
            high.SecondsAboveLine = 0.99f;
            _pool.Get(0, high.Position + new Vector2(0.5f, 0f));
            Physics2D.Simulate(Step);
            _board.Step(Step);
            Assert.AreEqual(1, _board.Coins.Count);
            Assert.IsFalse(_board.IsOver);
            yield break;
        }

        [UnityTest]
        public IEnumerator Money_of_a_merge_on_the_last_step_is_in_the_window()
        {
            Coin high = CoinAboveLine(2f);
            Advance(0.5f);
            high.SecondsAboveLine = 0.99f;
            for (int i = 0; i < 100; i++)
            {
                _run.Merge(9);
            }
            _pool.Get(4, new Vector2(-2.5f, -4f));
            _pool.Get(4, new Vector2(-1.5f, -4f));
            Physics2D.Simulate(Step);
            _board.Step(Step);
            Assert.IsTrue(_board.IsOver);
            yield return null;
            Assert.AreEqual(10000500, _board.Earned);
            yield return null;
            StringAssert.StartsWith("10,000,500", _hud.WindowMoney.GetParsedText());
        }

        [UnityTest]
        public IEnumerator Money_on_the_board_follows_the_run()
        {
            _run.Merge(9);
            _run.Merge(9);
            yield return null;
            yield return null;
            StringAssert.StartsWith("200,000", _hud.Money.GetParsedText());
        }

        [UnityTest]
        public IEnumerator Run_begun_by_a_money_listener_stays_empty()
        {
            var next = new MergeRun(MergeConfig.Default(), new System.Random(2));
            int merged = 0;
            _run.EarnedChanged += _ => _board.Begin(next);
            _board.Merged += (_, _) => merged++;
            _pool.Get(0, new Vector2(-0.3f, -5f));
            _pool.Get(0, new Vector2(0.3f, -5f));
            Advance(0.2f);
            Assert.AreEqual(0, _board.Coins.Count);
            Assert.AreEqual(0, merged);
            yield break;
        }

        // 선 위까지 가득 차 서로 밀리는 더미에서도 몇 초 안에 끝난다
        [UnityTest]
        public IEnumerator Full_pile_above_the_line_ends_within_a_few_seconds([Values(1, 2, 3, 4, 5)] int seed)
        {
            var random = new System.Random(seed);
            for (int i = 0; i < 60; i++)
            {
                var at = new Vector2(-3f + (i % 6) * 1.2f + (float)random.NextDouble() * 0.1f, -5f + (i / 6) * 1.3f);
                _pool.Get((i % 6 + i / 6 * 2) % 4 + 2, at);
            }
            int steps = 0;
            float highest = 0f;
            while (!_board.IsOver && steps < 1000)
            {
                Advance(Step);
                steps++;
                foreach (Coin coin in _board.Coins)
                {
                    highest = Mathf.Max(highest, coin.SecondsAboveLine);
                }
            }
            Debug.Log($"PILE seed {seed}: over={_board.IsOver} after {steps * Step:0.00}s, coins {_board.Coins.Count}, longest {highest:0.00}");
            Assert.IsTrue(_board.IsOver);
            Assert.Less(steps * Step, 8f);
            yield break;
        }

        // 합치지 않고 60개가 서로 밀리게 두어도 선 위의 시간은 쌓인다
        [UnityTest]
        public IEnumerator Sixty_jostling_coins_still_count_line_time([Values(1, 2, 5)] int seed)
        {
            var random = new System.Random(seed);
            var seconds = new float[60];
            for (int i = 0; i < 60; i++)
            {
                var at = new Vector2(-3f + (i % 6) * 1.2f + (float)random.NextDouble() * 0.1f, -5f + (i / 6) * 1.3f);
                _pool.Get(i % 4 + 1, at);
            }
            int steps = 0;
            float longest = 0f;
            while (longest < 1f && steps < 1000)
            {
                Physics2D.Simulate(Step);
                steps++;
                for (int i = 0; i < 60; i++)
                {
                    Coin coin = _board.Coins[i];
                    seconds[i] = LineRule.Advance(seconds[i], coin.IsSettled, coin.Position.y + coin.Radius > 4f, Step);
                    longest = Mathf.Max(longest, seconds[i]);
                }
            }
            Debug.Log($"PILE 60 seed {seed}: {steps * Step:0.00}s, longest {longest:0.00}");
            Assert.Less(steps * Step, 8f);
            yield break;
        }

        [Test]
        public void Money_is_written_with_commas()
        {
            var buffer = new char[MergeHud.MoneyLength];
            foreach (long negative in new[] { -1L, -1234567L, long.MinValue })
            {
                int start = MergeHud.WriteMoney(negative, buffer);
                Assert.AreEqual("0원", new string(buffer, start, buffer.Length - start));
            }
            foreach (long value in new[] { 0L, 7L, 999L, 1000L, 1234567L, 100000000L, long.MaxValue })
            {
                int start = MergeHud.WriteMoney(value, buffer);
                Assert.AreEqual(value.ToString("#,0", System.Globalization.CultureInfo.InvariantCulture) + "원",
                    new string(buffer, start, buffer.Length - start));
            }
        }

        [UnityTest]
        public IEnumerator Aim_follows_the_finger_inside_the_walls()
        {
            var camera = Object.FindAnyObjectByType<Camera>();
            Vector2 Screen2(float x) => camera.WorldToScreenPoint(new Vector3(x, 0f, 0f));
            var aim = GameObject.Find("Aim").GetComponent<SpriteRenderer>();
            Assert.IsFalse(aim.enabled);
            _input.FingerDown(1, Screen2(1f), false);
            Assert.IsTrue(aim.enabled);
            Assert.AreEqual(1f, aim.transform.position.x, 0.05f);
            Assert.AreEqual(5.5f, aim.transform.position.y, 0.01f);
            _input.FingerMove(1, Screen2(9f));
            Assert.Less(aim.transform.position.x, 4f - 0.39f);
            _input.FingerUp(1, Screen2(9f), false);
            Assert.IsFalse(aim.enabled);
            Assert.AreEqual(1, _board.Coins.Count);
            yield break;
        }

        // 편집기의 TextMeshPro는 SetCharArray에서 인스펙터용 문자열을 만든다. 그래서 글자에 넘기는 것은 빼고
        // 합치기, 번 돈 알림, 숫자 적기만 잰다
        [UnityTest]
        public IEnumerator Money_changed_by_a_merge_does_not_allocate()
        {
            var buffer = new char[MergeHud.MoneyLength];
            // 목록과 물리가 한 번 자란 뒤에 같은 자리에서 잰다
            for (int round = 0; round < 3; round++)
            {
                _pool.Get(0, new Vector2(-0.3f, -5f));
                _pool.Get(0, new Vector2(0.3f, -5f));
                if (round < 2)
                {
                    Advance(0.6f);
                    yield return null;
                    _board.Begin(_run);
                }
            }
            Assert.That(() =>
            {
                Advance(0.6f);
                MergeHud.WriteMoney(_board.Earned, buffer);
            }, Is.Not.AllocatingGCMemory());
            Assert.AreEqual(15, _board.Earned);
            yield return null;
            StringAssert.StartsWith("15", _hud.Money.GetParsedText());
        }

        // 짧은 화면과 노치에서도 번 돈 표시가 떨어뜨리는 자리와 안전 영역 윗변 사이에 읽을 만한 크기로 들어간다
        [UnityTest]
        public IEnumerator Hud_fits_above_the_drop_coin(
            [Values("1080x1640+0x1", "1080x1820+0x2", "1080x2000+90x2", "1080x1920+0x2", "1080x2400+0x2",
                "1620x2160+0x2", "2048x2732+0x3")] string screen)
        {
            string[] parts = screen.Split('x', '+');
            int width = int.Parse(parts[0]);
            int height = int.Parse(parts[1]);
            int inset = int.Parse(parts[2]);
            var camera = Object.FindAnyObjectByType<Camera>();
            var target = new RenderTexture(width, height, 24);
            camera.targetTexture = target;
            _boot.Fit(width, height, inset);
            var safe = (RectTransform)Object.FindAnyObjectByType<UniCore.Layout.SafeArea>().transform;
            safe.GetComponent<UniCore.Layout.SafeArea>().enabled = false;
            safe.anchorMax = new Vector2(1f, 1f - (float)inset / height);
            for (int i = 0; i < 3; i++)
            {
                yield return null;
                Canvas.ForceUpdateCanvases();
            }
            Assert.AreEqual(int.Parse(parts[3]), height / (120f * camera.orthographicSize), 0.001f, "도트 배율");
            var bar = (RectTransform)GameObject.Find("Bar").transform;
            var corners = new Vector3[4];
            bar.GetWorldCorners(corners);
            float bottom = camera.WorldToViewportPoint(corners[0]).y;
            float top = camera.WorldToViewportPoint(corners[1]).y;
            float drop = camera.WorldToViewportPoint(new Vector3(0f, _board.DropTop, 0f)).y;
            Debug.Log($"FIT {screen}: bar {bar.localScale.x:0.00}, gap {(bottom - drop) * height:0}px");
            camera.targetTexture = null;
            Object.Destroy(target);
            Assert.GreaterOrEqual(bar.localScale.x, 0.6f);
            Assert.GreaterOrEqual(bottom, drop - 0.001f);
            Assert.LessOrEqual(top, safe.anchorMax.y + 0.001f);
        }

        [UnityTest]
        public IEnumerator Unchanged_hud_and_aim_do_not_allocate()
        {
            var at = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            _input.FingerDown(1, at, false);
            yield return null;
            yield return null;
            _hud.Refresh();
            _input.FingerMove(1, at);
            Assert.That(() =>
            {
                _hud.Refresh();
                _input.FingerMove(1, at);
            }, Is.Not.AllocatingGCMemory());
        }
    }
}
