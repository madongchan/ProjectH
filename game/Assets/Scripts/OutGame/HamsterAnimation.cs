using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hamster.Game
{
    // 부모가 움직이면 걷고, 멈추면 숨을 쉬다가 씨앗을 까먹거나 혼자 웃는다
    // 살아 있어 보이게 깜박이는 때와 쉬면서 하는 일이 매번 다르고, 표정은 눈을 감은 사이에 바뀐다
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class HamsterAnimation : MonoBehaviour
    {
        // 표정 하나로 서고 걷는 그림. 눈 감은 그림은 순서가 같다
        [Serializable]
        private struct Face
        {
            public Sprite[] Idle;
            public Sprite[] IdleBlink;
            public Sprite[] Walk;
            public Sprite[] WalkBlink;
        }

        // 그림 한 장마다 이만큼 가야 발이 미끄러져 보이지 않는다
        private const float WalkStep = 0.042f;
        private const float SettleFramesPerSecond = 12f;
        private const float IdleSeconds = 0.25f;
        private const float BlinkSeconds = 0.13f;
        private const float DoubleBlinkChance = 0.2f;
        private const float ActFramesPerSecond = 12f;

        private const int Eat = 0;
        private const int Smile = 1;
        private const int ActCount = 3;

        [SerializeField] private Camera _camera;
        [SerializeField] private Face[] _faces;
        [SerializeField] private Sprite[] _eat;
        [SerializeField] private Sprite[] _smile;

        private SpriteRenderer _renderer;
        private Vector3 _last;
        private float _walked;
        private float _rested;
        private int _face;
        private float _untilFace;
        private float _untilBlink;
        private bool _blinking;
        private int _act = Eat;
        private float _actStart;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _last = transform.parent.position;
            _untilFace = NextFaceSeconds();
            _untilBlink = NextBlinkSeconds();
            _actStart = NextActStart();
        }

        private void LateUpdate()
        {
            // 일시정지하면 걷던 그림 그대로 멈춘다
            if (Time.deltaTime == 0f)
            {
                return;
            }

            UpdateFace();
            Vector3 position = transform.parent.position;
            Vector3 moved = position - _last;
            _last = position;
            if (moved == Vector3.zero)
            {
                if (IsMidStep())
                {
                    // 발을 든 채로 도착하면 그 걸음을 마저 딛고 선다
                    _walked += WalkStep * SettleFramesPerSecond * Time.deltaTime;
                    _renderer.sprite = Walking();
                    return;
                }

                _rested += Time.deltaTime;
                _renderer.sprite = Resting();
                return;
            }

            if (_rested > 0f)
            {
                // 걸음은 늘 서 있는 그림에서 시작한다
                _walked = 0f;
                if (_rested > _actStart)
                {
                    // 방금 한 일은 바로 다시 하지 않는다
                    _act = (_act + Random.Range(1, ActCount)) % ActCount;
                    _actStart = NextActStart();
                }
                _rested = 0f;
            }
            _walked += moved.magnitude;
            _renderer.sprite = Walking();
            // 그림은 왼쪽을 보고 있다
            _renderer.flipX = Vector3.Dot(moved, _camera.transform.right) > 0f;
        }

        // 한 바퀴에 두 걸음이고, 걸음마다 앞의 두 장은 두 발이 바닥에 있다
        private bool IsMidStep()
        {
            return (int)(_walked / WalkStep) % (_faces[_face].Walk.Length / 2) >= 2;
        }

        private Sprite Walking()
        {
            Face face = _faces[_face];
            return (_blinking ? face.WalkBlink : face.Walk)[(int)(_walked / WalkStep) % face.Walk.Length];
        }

        private void UpdateFace()
        {
            _untilFace -= Time.deltaTime;
            _untilBlink -= Time.deltaTime;
            if (!_blinking && _untilBlink <= 0f)
            {
                _blinking = true;
                _untilBlink = BlinkSeconds;
                if (_untilFace <= 0f)
                {
                    _face = (_face + 1) % _faces.Length;
                    _untilFace = NextFaceSeconds();
                }
            }
            else if (_blinking && _untilBlink <= 0f)
            {
                _blinking = false;
                _untilBlink = Random.value < DoubleBlinkChance ? BlinkSeconds : NextBlinkSeconds();
            }
        }

        private Sprite Resting()
        {
            // 셋 중 하나는 가만히 서서 쉬는 것이다
            Sprite[] act = _act == Eat ? _eat : _act == Smile ? _smile : Array.Empty<Sprite>();
            float time = _rested - _actStart;
            int frame = (int)(time * ActFramesPerSecond);
            if (time >= 0f && frame < act.Length)
            {
                // 먹고 웃는 그림은 첫 번째 표정으로 끝난다
                _face = 0;
                _blinking = false;
                _untilBlink = NextBlinkSeconds();
                return act[frame];
            }

            // 행동을 마치면 서 있는 그림의 처음부터 숨을 쉰다
            float idle = time < 0f || act.Length == 0 ? _rested : time - act.Length / ActFramesPerSecond;
            Face face = _faces[_face];
            return (_blinking ? face.IdleBlink : face.Idle)[(int)(idle / IdleSeconds) % face.Idle.Length];
        }

        private static float NextFaceSeconds() => Random.Range(3f, 7f);

        private static float NextBlinkSeconds() => Random.Range(1.4f, 4.2f);

        private static float NextActStart() => Random.Range(0.7f, 1.5f);
    }
}
