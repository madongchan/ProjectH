using UnityEngine;

namespace Hamster.Game
{
    // 부모가 움직이면 걷고, 멈추면 숨을 쉬고 깜박이다가 한 번 뛰거나 표정을 짓는다
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class HamsterAnimation : MonoBehaviour
    {
        // 그림 한 장마다 이만큼 가야 발이 미끄러져 보이지 않는다
        private const float WalkStep = 0.11f;
        private const float ActStart = 1f;
        private const float MoodSeconds = 1.3f;
        private const float BreathSeconds = 1.2f;
        private const float BlinkEvery = 2.6f;
        private const float BlinkSeconds = 0.14f;

        // 움츠림, 떠오름, 꼭대기, 내려옴, 착지
        private static readonly int[] JumpOrder = { 0, 1, 2, 1, 3 };
        private static readonly float[] JumpSeconds = { 0.2f, 0.08f, 0.3f, 0.08f, 0.25f };

        [SerializeField] private Camera _camera;
        [SerializeField] private Sprite _stand;
        [SerializeField] private Sprite _breath;
        [SerializeField] private Sprite _blink;
        [SerializeField] private Sprite[] _walk;
        [SerializeField] private Sprite[] _jump;
        [SerializeField] private Sprite[] _moods;

        private SpriteRenderer _renderer;
        private Vector3 _last;
        private float _walked;
        private float _rested;
        private int _act;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _last = transform.parent.position;
        }

        private void LateUpdate()
        {
            // 일시정지하면 걷던 그림 그대로 멈춘다
            if (Time.deltaTime == 0f)
            {
                return;
            }

            Vector3 position = transform.parent.position;
            Vector3 moved = position - _last;
            _last = position;
            if (moved == Vector3.zero)
            {
                _rested += Time.deltaTime;
                _renderer.sprite = Resting();
                return;
            }

            if (_rested > ActStart)
            {
                _act++;
            }
            _rested = 0f;
            _walked += moved.magnitude;
            _renderer.sprite = _walk[(int)(_walked / WalkStep) % _walk.Length];
            // 그림은 왼쪽을 보고 있다
            _renderer.flipX = Vector3.Dot(moved, _camera.transform.right) > 0f;
        }

        private Sprite Resting()
        {
            float time = _rested - ActStart;
            // 뛰기와 표정을 번갈아 한다
            if (time >= 0f && _act % 2 == 0)
            {
                for (int i = 0; i < JumpOrder.Length; i++)
                {
                    time -= JumpSeconds[i];
                    if (time < 0f)
                    {
                        return _jump[JumpOrder[i]];
                    }
                }
            }
            else if (time >= 0f && time < MoodSeconds)
            {
                return _moods[_act / 2 % _moods.Length];
            }

            if (_rested % BlinkEvery > BlinkEvery - BlinkSeconds)
            {
                return _blink;
            }
            return _rested % BreathSeconds > BreathSeconds * 0.5f ? _breath : _stand;
        }
    }
}
