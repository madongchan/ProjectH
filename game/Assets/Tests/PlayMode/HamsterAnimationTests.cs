using System.Collections;
using System.Collections.Generic;
using Hamster.Game;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace Hamster.PlayTests
{
    public sealed class HamsterAnimationTests
    {
        private Transform _hamster;
        private SpriteRenderer _renderer;
        private Vector3 _right;
        private float _maximumDeltaTime;

        [UnitySetUp]
        public IEnumerator Open()
        {
            // 느린 PC에서도 0.08초짜리 그림을 건너뛰지 않게 한다
            _maximumDeltaTime = Time.maximumDeltaTime;
            Time.maximumDeltaTime = 0.05f;
            yield return SceneManager.LoadSceneAsync("RoomTest");
            var walker = Object.FindAnyObjectByType<PathWalker>();
            walker.enabled = false;
            _hamster = walker.transform;
            _renderer = _hamster.GetComponentInChildren<HamsterAnimation>().GetComponent<SpriteRenderer>();
            _right = Object.FindAnyObjectByType<PixelRoomCamera>().transform.right;
            yield return null;
        }

        [TearDown]
        public void Close()
        {
            Time.timeScale = 1f;
            Time.maximumDeltaTime = _maximumDeltaTime;
        }

        [UnityTest]
        public IEnumerator Walk_UsesTwelveFramesInOrderAndFacesTheWay()
        {
            string seen = "";
            for (int i = 0; i < 26; i++)
            {
                _hamster.position += _right * 0.0425f;
                yield return null;
                seen += Pose() + " ";
            }
            StringAssert.Contains("walk9 walk10 walk11 walk0 walk1", seen);
            Assert.IsTrue(_renderer.flipX);

            _hamster.position -= _right * 0.0425f;
            yield return null;
            Assert.IsFalse(_renderer.flipX);
        }

        [UnityTest]
        public IEnumerator Stop_FinishesTheStepBeforeStanding()
        {
            for (int i = 0; i < 3; i++)
            {
                _hamster.position += _right * 0.0425f;
                yield return null;
            }
            Assert.AreEqual("walk3", Pose());

            string seen = "";
            for (float time = 0f; time < 0.6f; time += Time.deltaTime)
            {
                yield return null;
                seen += Pose() + " ";
            }
            StringAssert.Contains("walk5 walk6 ", seen);
            StringAssert.Contains("walk6 idle0 ", seen);
        }

        [UnityTest]
        public IEnumerator Rest_StandsThenEatsThenStandsAgain()
        {
            _hamster.position += _right * 0.05f;
            yield return null;
            yield return null;
            Assert.AreEqual("idle0", Pose());

            bool ate = false;
            bool finished = false;
            for (float time = 0f; time < 5.6f; time += Time.deltaTime)
            {
                ate |= _renderer.sprite.name == "eat15";
                finished |= _renderer.sprite.name == "eat41";
                yield return null;
            }
            Assert.IsTrue(ate);
            Assert.IsTrue(finished);
            StringAssert.DoesNotStartWith("eat", _renderer.sprite.name);
        }

        [UnityTest]
        public IEnumerator Face_ChangesOnlyWhileTheEyesAreClosed()
        {
            Time.timeScale = 3f;
            string last = "soft";
            var seen = new HashSet<string>();
            for (float time = 0f; time < 40f && seen.Count < 2; time += Time.deltaTime)
            {
                yield return null;
                string name = _renderer.sprite.name;
                if (!name.StartsWith("idle"))
                {
                    last = "soft";
                    continue;
                }

                string face = name.Contains("shy") ? "shy" : "soft";
                if (face != last)
                {
                    StringAssert.Contains("blink", name);
                }
                last = face;
                seen.Add(face);
            }
            Assert.AreEqual(2, seen.Count);
        }

        [UnityTest]
        public IEnumerator Walker_LeavesTheFirstPointAndComesBack()
        {
            Vector3 start = _hamster.position;
            _hamster.GetComponent<PathWalker>().enabled = true;
            Time.timeScale = 20f;
            float farthest = 0f;
            for (float time = 0f; time < 80f; time += Time.deltaTime)
            {
                float distance = Vector3.Distance(start, _hamster.position);
                farthest = Mathf.Max(farthest, distance);
                if (farthest > 3.5f && distance < 0.01f)
                {
                    yield break;
                }
                yield return null;
            }
            Assert.Fail("돌아오지 않음, 가장 멀리 간 거리 " + farthest);
        }

        // 표정과 깜박임을 뺀 자세 이름
        private string Pose()
        {
            return _renderer.sprite.name.Replace("_soft", "").Replace("_shy", "").Replace("_blink", "");
        }
    }
}
