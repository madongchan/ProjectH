using System.Collections;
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

        [UnitySetUp]
        public IEnumerator Open()
        {
            // PC 빠르기와 상관없이 한 프레임을 0.04초로 맞춰 그림을 건너뛰지 않게 한다
            Time.captureDeltaTime = 0.04f;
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
            Time.captureDeltaTime = 0f;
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
            StringAssert.Contains("walk6 stand", seen);
        }

        [UnityTest]
        public IEnumerator Rest_EatsAndHoldsItsPawsTogether()
        {
            _hamster.position += _right * 0.05f;
            yield return null;
            yield return null;
            StringAssert.StartsWith("stand", Pose());

            bool ate = false;
            bool finished = false;
            for (float time = 0f; time < 5.6f && !finished; time += Time.deltaTime)
            {
                ate |= _renderer.sprite.name == "eat15";
                finished |= _renderer.sprite.name == "eat37";
                yield return null;
            }
            Assert.IsTrue(ate);
            Assert.IsTrue(finished);
            for (int i = 0; i < 4; i++)
            {
                yield return null;
            }
            StringAssert.StartsWith("hold_soft", _renderer.sprite.name);
        }

        [UnityTest]
        public IEnumerator Mood_ChangesTheFaceWithClosedEyesAndThenThePose()
        {
            string last = "";
            string seen = "";
            for (float time = 0f; time < 60f; time += Time.deltaTime)
            {
                yield return null;
                string name = _renderer.sprite.name;
                if (name.StartsWith("eat"))
                {
                    last = "";
                    continue;
                }

                string face = name.Contains("shy") ? "shy" : "soft";
                if (last != "" && face != last)
                {
                    StringAssert.Contains("blink", name);
                }
                last = face;
                string pose = name.Split('_')[0] + (name.StartsWith("arms") ? name.Substring(name.Length - 1) : "") + "_" + face + " ";
                if (!seen.EndsWith(pose))
                {
                    seen += pose;
                }
            }
            StringAssert.Contains("arms0_shy arms1_shy hold_shy ", seen);
            StringAssert.Contains("hold_soft arms1_soft arms0_soft stand_soft ", seen);
        }

        [UnityTest]
        public IEnumerator Walker_LeavesTheFirstPointAndComesBack()
        {
            Vector3 start = _hamster.position;
            _hamster.GetComponent<PathWalker>().enabled = true;
            Time.timeScale = 20f;
            float farthest = 0f;
            for (float time = 0f; time < 110f; time += Time.deltaTime)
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
