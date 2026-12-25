using System;
using System.Collections;
using Hamster.Game;
using Hamster.Rules;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;
using Is = UnityEngine.TestTools.Constraints.Is;
using UnityEngine.TestTools.Constraints;
using Object = UnityEngine.Object;
using TouchPhase = UnityEngine.InputSystem.TouchPhase;

namespace Hamster.PlayTests
{
    public sealed class MergeBoardTests
    {
        private const float Step = 0.02f;

        private MergeBoard _board;
        private CoinPool _pool;
        private DropInput _input;
        private MergeRun _run;
        private SimulationMode2D _mode;

        // 저장한 장면을 그대로 열고, 물리는 시험이 직접 돌린다
        [UnitySetUp]
        public IEnumerator Open()
        {
            _mode = Physics2D.simulationMode;
            Physics2D.simulationMode = SimulationMode2D.Script;
            yield return SceneManager.LoadSceneAsync("Merge");
            // 장면의 Start가 제 판을 시작한 뒤에 시험의 판으로 바꾼다
            yield return null;
            _board = Object.FindAnyObjectByType<MergeBoard>();
            _pool = Object.FindAnyObjectByType<CoinPool>();
            _input = Object.FindAnyObjectByType<DropInput>();
            // FixedUpdate가 시험 사이에 끼어들어 시간을 더하지 않게 끈다
            _board.enabled = false;
            _run = new MergeRun(MergeConfig.Default(), new System.Random(1));
            _board.Begin(_run);
        }

        [TearDown]
        public void Restore()
        {
            Physics2D.simulationMode = _mode;
        }

        private void Advance(float seconds, float step = Step)
        {
            for (int i = 0; i < Mathf.RoundToInt(seconds / step); i++)
            {
                Physics2D.Simulate(step);
                _board.Step(step);
            }
        }

        private int CountOf(int tier)
        {
            int count = 0;
            foreach (Coin coin in _board.Coins)
            {
                count += coin.Tier == tier ? 1 : 0;
            }
            return count;
        }

        [UnityTest]
        public IEnumerator Two_same_coins_become_one_at_the_middle()
        {
            _pool.Get(0, new Vector2(-0.3f, -5f));
            _pool.Get(0, new Vector2(0.3f, -5f));
            Advance(1f);
            Assert.AreEqual(1, _board.Coins.Count);
            Assert.AreEqual(1, _board.Coins[0].Tier);
            Assert.Less(Mathf.Abs(_board.Coins[0].Position.x), 0.2f);
            Assert.AreEqual(5, _run.Earned);
            yield break;
        }

        [UnityTest]
        public IEnumerator Three_touching_coins_merge_only_one_pair()
        {
            _pool.Get(0, new Vector2(-0.7f, 0f));
            _pool.Get(0, new Vector2(0f, 0f));
            _pool.Get(0, new Vector2(0.7f, 0f));
            Physics2D.Simulate(Step);
            _board.Step(Step);
            Assert.AreEqual(1, CountOf(1));
            Assert.AreEqual(1, CountOf(0));
            Assert.AreEqual(5, _run.Earned);
            yield break;
        }

        [UnityTest]
        public IEnumerator Many_pairs_in_one_step_all_merge()
        {
            for (int i = 0; i < 5; i++)
            {
                _pool.Get(0, new Vector2(-3.2f + i * 1.6f, 0f));
                _pool.Get(0, new Vector2(-2.5f + i * 1.6f, 0f));
            }
            Physics2D.Simulate(Step);
            _board.Step(Step);
            Assert.AreEqual(5, _board.Coins.Count);
            Assert.AreEqual(5, CountOf(1));
            Assert.AreEqual(25, _run.Earned);
            yield break;
        }

        [UnityTest]
        public IEnumerator Two_top_coins_leave_an_empty_board()
        {
            _pool.Get(9, new Vector2(-1.7f, -3.6f));
            _pool.Get(9, new Vector2(1.7f, -3.6f));
            Advance(1f);
            // 지름 4.66 동전 둘은 8칸 안에서 겹치므로 곧바로 닿는다
            Assert.AreEqual(0, _board.Coins.Count);
            Assert.AreEqual(100000, _run.Earned);
            yield break;
        }

        [UnityTest]
        public IEnumerator Second_drop_within_half_a_second_is_refused()
        {
            Assert.IsTrue(_board.TryDrop(0f));
            Assert.IsFalse(_board.TryDrop(0f));
            Advance(0.4f);
            Assert.IsFalse(_board.TryDrop(0f));
            Advance(0.1f);
            Assert.IsTrue(_board.TryDrop(0f));
            yield break;
        }

        [UnityTest]
        public IEnumerator Drop_is_kept_inside_the_walls()
        {
            Assert.IsTrue(_board.TryDrop(100f));
            Coin coin = _board.Coins[0];
            Assert.LessOrEqual(coin.Position.x + coin.Radius, 4f);
            Advance(0.52f);
            Assert.IsTrue(_board.TryDrop(-100f));
            coin = _board.Coins[_board.Coins.Count - 1];
            Assert.GreaterOrEqual(coin.Position.x - coin.Radius, -4f);
            yield break;
        }

        [UnityTest]
        public IEnumerator Reused_coin_starts_clean()
        {
            _pool.Get(9, new Vector2(-1.7f, -3.6f)).SecondsAboveLine = 0.7f;
            _pool.Get(9, new Vector2(1.7f, -3.6f));
            Advance(0.2f);
            Assert.AreEqual(0, _board.Coins.Count);
            for (int i = 0; i < 2; i++)
            {
                Coin coin = _pool.Get(0, new Vector2(i * 2f, 2f));
                Assert.IsFalse(coin.IsMerging);
                Assert.IsFalse(coin.IsSettled);
                Assert.AreEqual(0f, coin.SecondsAboveLine);
                Assert.AreEqual(Vector2.zero, coin.GetComponent<Rigidbody2D>().linearVelocity);
                Assert.AreEqual(0f, coin.GetComponent<Rigidbody2D>().angularVelocity);
                Assert.AreEqual(0.4f, coin.Radius);
            }
            yield break;
        }

        // 초당 20번만 계산해도 빠른 동전이 벽과 바닥을 뚫지 않는다
        [UnityTest]
        public IEnumerator Fast_coins_stay_inside_at_a_coarse_step()
        {
            for (int i = 0; i < 6; i++)
            {
                Coin coin = _pool.Get(i, new Vector2(i % 2 == 0 ? -2f : 2f, -4f + i * 1.5f));
                coin.GetComponent<Rigidbody2D>().linearVelocity = new Vector2(i % 2 == 0 ? -40f : 40f, -40f);
            }
            for (int i = 0; i < 40; i++)
            {
                Advance(0.05f, 0.05f);
                foreach (Coin coin in _board.Coins)
                {
                    Vector2 at = coin.GetComponent<Rigidbody2D>().position;
                    Assert.Less(Mathf.Abs(at.x), 4f, "벽");
                    Assert.Greater(at.y, -6f, "바닥");
                }
            }
            yield break;
        }

        [UnityTest]
        public IEnumerator Merge_next_to_a_wall_stays_inside()
        {
            _pool.Get(6, new Vector2(2.55f, -4.5f));
            _pool.Get(6, new Vector2(2.55f, -1.7f));
            Advance(1f);
            Assert.AreEqual(1, _board.Coins.Count);
            Coin coin = _board.Coins[0];
            Assert.LessOrEqual(coin.Position.x + coin.Radius, 4.05f);
            Assert.GreaterOrEqual(coin.Position.y - coin.Radius, -6.05f);
            yield break;
        }

        [UnityTest]
        public IEnumerator Ended_run_does_not_merge()
        {
            _run.End();
            _pool.Get(0, new Vector2(-0.3f, -5f));
            _pool.Get(0, new Vector2(0.3f, -5f));
            Advance(0.2f);
            Assert.AreEqual(2, _board.Coins.Count);
            Assert.IsFalse(_board.TryDrop(0f));
            yield break;
        }

        [UnityTest]
        public IEnumerator Settled_coin_above_the_line_counts_time()
        {
            Coin low = _pool.Get(0, new Vector2(2f, -5.59f));
            Coin falling = _pool.Get(1, new Vector2(-2f, 5f));
            Advance(0.3f);
            Assert.IsTrue(low.IsSettled);
            Assert.AreEqual(0f, low.SecondsAboveLine);
            Assert.IsFalse(falling.IsSettled);
            Assert.AreEqual(0f, falling.SecondsAboveLine);
            yield break;
        }

        [UnityTest]
        public IEnumerator Merging_does_not_allocate()
        {
            // 목록과 물리가 한 번 자란 뒤에 잰다
            for (int round = 0; round < 3; round++)
            {
                _pool.Get(0, new Vector2(-0.3f, -5f));
                _pool.Get(0, new Vector2(0.3f, -5f));
                if (round < 2)
                {
                    Advance(0.6f);
                    _board.Begin(_run);
                }
            }
            Assert.That(() => Advance(0.6f), Is.Not.AllocatingGCMemory());
            Assert.AreEqual(1, _board.Coins.Count);
            yield break;
        }

        // 시험이 손대지 않아도 저장한 장면이 판을 시작하고 FixedUpdate로 굴러간다
        [UnityTest]
        public IEnumerator Saved_scene_plays_by_itself()
        {
            Physics2D.simulationMode = SimulationMode2D.FixedUpdate;
            yield return SceneManager.LoadSceneAsync("Merge");
            yield return null;
            var board = Object.FindAnyObjectByType<MergeBoard>();
            Assert.IsTrue(board.TryDrop(0f));
            yield return new WaitForSeconds(2.5f);
            Assert.AreEqual(1, board.Coins.Count);
            Assert.IsTrue(board.Coins[0].IsSettled);
            Assert.Less(board.Coins[0].Position.y, -3f);
        }

        [UnityTest]
        public IEnumerator Second_finger_and_ui_touch_do_not_drop()
        {
            var at = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            _input.FingerDown(1, at, false);
            _input.FingerDown(2, at, false);
            _input.FingerUp(2, at, false);
            Assert.AreEqual(0, _board.Coins.Count, "두 번째 손가락");
            _input.FingerUp(1, at, false);
            Assert.AreEqual(1, _board.Coins.Count);
            Advance(0.6f);

            _input.FingerDown(3, at, true);
            _input.FingerUp(3, at, false);
            Assert.AreEqual(1, _board.Coins.Count, "버튼 위에서 시작");
            _input.FingerDown(4, at, false);
            _input.FingerUp(4, at, true);
            Assert.AreEqual(1, _board.Coins.Count, "버튼 위에서 뗌");
            _input.FingerDown(5, at, false);
            _input.FingerCancel(5);
            _input.FingerUp(5, at, false);
            Assert.AreEqual(1, _board.Coins.Count, "취소");
            _input.FingerDown(6, at, false);
            _input.SendMessage("OnApplicationPause", true);
            _input.FingerUp(6, at, false);
            Assert.AreEqual(1, _board.Coins.Count, "누른 채 앱이 멈춤");
            _input.FingerDown(7, at, false);
            _input.FingerUp(7, at, false);
            Assert.AreEqual(2, _board.Coins.Count, "그 뒤의 손가락은 다시 된다");
            yield break;
        }

        // 손으로 부른 함수가 아니라 터치 화면에서 온 입력도 같은 길을 지난다
        [UnityTest]
        public IEnumerator Real_touches_drop_once_and_buttons_block_them()
        {
            InputSettings.BackgroundBehavior background = InputSystem.settings.backgroundBehavior;
            InputSettings.EditorInputBehaviorInPlayMode editor = InputSystem.settings.editorInputBehaviorInPlayMode;
            InputSystem.settings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            InputSystem.settings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            Touchscreen screen = InputSystem.AddDevice<Touchscreen>();
            var at = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            try
            {
                Send(screen, 1, TouchPhase.Began, at);
                Send(screen, 2, TouchPhase.Began, at);
                yield return null;
                Send(screen, 2, TouchPhase.Ended, at);
                yield return null;
                Assert.AreEqual(0, _board.Coins.Count);
                Send(screen, 1, TouchPhase.Ended, at);
                yield return null;
                yield return null;
                Assert.AreEqual(1, _board.Coins.Count);
                Advance(0.6f);

                // 화면을 덮는 버튼
                var canvas = new GameObject("Canvas", typeof(Canvas), typeof(GraphicRaycaster));
                canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
                var button = new GameObject("Button", typeof(Image), typeof(Button));
                var area = (RectTransform)button.transform;
                area.SetParent(canvas.transform, false);
                area.anchorMin = Vector2.zero;
                area.anchorMax = Vector2.one;
                area.offsetMin = area.offsetMax = Vector2.zero;
                Assert.IsNotNull(EventSystem.current);
                yield return null;
                Send(screen, 3, TouchPhase.Began, at);
                yield return null;
                Send(screen, 3, TouchPhase.Ended, at);
                yield return null;
                yield return null;
                Assert.AreEqual(1, _board.Coins.Count);
            }
            finally
            {
                InputSystem.RemoveDevice(screen);
                InputSystem.settings.backgroundBehavior = background;
                InputSystem.settings.editorInputBehaviorInPlayMode = editor;
            }
        }

        private static void Send(Touchscreen screen, int id, TouchPhase phase, Vector2 at)
        {
            InputSystem.QueueStateEvent(screen, new TouchState { touchId = id, phase = phase, position = at });
        }
    }
}
