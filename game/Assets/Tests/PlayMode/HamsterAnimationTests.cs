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
        private float _maximumDeltaTime;

        [UnitySetUp]
        public IEnumerator Open()
        {
            // 느린 PC에서도 0.3초짜리 그림을 건너뛰지 않게 한다
            _maximumDeltaTime = Time.maximumDeltaTime;
            Time.maximumDeltaTime = 0.1f;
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
        public IEnumerator Walk_UsesFourFramesInOrderAndFacesTheWay()
        {
            string seen = "";
            for (int i = 0; i < 8; i++)
            {
                _hamster.position += _right * 0.112f;
                yield return null;
                seen += _renderer.sprite.name + " ";
            }
            StringAssert.Contains("walk0 walk1 walk2 walk3 walk0", seen);
            Assert.IsTrue(_renderer.flipX);

            _hamster.position -= _right * 0.112f;
            yield return null;
            Assert.IsFalse(_renderer.flipX);
        }

        [UnityTest]
        public IEnumerator Rest_StandsThenJumpsThenStandsAgain()
        {
            _hamster.position += _right * 0.05f;
            yield return null;
            yield return null;
            Assert.AreEqual("hamster", _renderer.sprite.name);

            bool jumped = false;
            for (float time = 0f; time < 2.2f; time += Time.deltaTime)
            {
                jumped |= _renderer.sprite.name == "jump2";
                yield return null;
            }
            Assert.IsTrue(jumped);
            StringAssert.DoesNotStartWith("jump", _renderer.sprite.name);
        }

        [UnityTest]
        public IEnumerator Walker_LeavesTheFirstPointAndComesBack()
        {
            Vector3 start = _hamster.position;
            _hamster.GetComponent<PathWalker>().enabled = true;
            Time.timeScale = 20f;
            float farthest = 0f;
            for (float time = 0f; time < 60f; time += Time.deltaTime)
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
    }
}
