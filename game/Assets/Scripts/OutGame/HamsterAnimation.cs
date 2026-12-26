using System;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hamster.Game
{
    // 부모가 움직이면 걷고, 멈추면 쉬면서 씨앗을 까먹거나 혼자 웃는다
    // 기분에 따라 표정과 자세가 함께 바뀐다. 먹거나 웃고 나면 기뻐하고, 가끔 혼자 수줍어한다
    // 살아 있어 보이게 때를 매번 다르게 하고, 표정은 눈을 감은 사이에 바꾼다
    [RequireComponent(typeof(SpriteRenderer))]
    public sealed class HamsterAnimation : MonoBehaviour
    {
        private enum Mood
        {
            Calm,
            Happy,
            Shy
        }

        private enum Act
        {
            Eat,
            Smile,
            None
        }

        [Serializable]
        private struct Look
        {
            // 팔을 내리고 선 그림, 두 손을 모은 그림, 그 사이에 팔을 올리는 그림
            public Sprite[] Stand;
            public Sprite[] Hold;
            public Sprite[] Arms;
            public Sprite[] Walk;
        }

        [Serializable]
        private struct Face
        {
            public Look Open;
            public Look Closed;
        }

        // 그림 한 장마다 이만큼 가야 발이 미끄러져 보이지 않는다
        private const float WalkStep = 0.042f;
        private const float FramesPerSecond = 12f;
        private const float BlinkSeconds = 0.13f;
        private const float DoubleBlinkChance = 0.2f;
        private const float CalmBreathSeconds = 1.1f;
        private const float ExcitedBreathSeconds = 0.8f;
        private const int ActCount = 3;

        [SerializeField] private Camera _camera;
        [SerializeField] private Face _soft;
        [SerializeField] private Face _shy;
        [SerializeField] private Sprite[] _eat;
        [SerializeField] private Sprite[] _smile;

        private SpriteRenderer _renderer;
        private PathWalker _walker;
        private Vector3 _last;
        private float _walked;
        private float _rested;
        private Mood _mood;
        private float _untilMood;
        private float _untilBlink;
        private bool _blinking;
        // 0이면 팔을 내렸고 Arms 그림 수와 같으면 두 손을 모았다
        private float _arms;
        private Act _act = Act.Eat;
        private float _actStart;
        private float _acted;
        private bool _actDone;

        private void Awake()
        {
            _renderer = GetComponent<SpriteRenderer>();
            _walker = GetComponentInParent<PathWalker>();
            _last = transform.parent.position;
            _untilMood = NextMoodSeconds();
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

            Vector3 position = transform.parent.position;
            Vector3 moved = position - _last;
            _last = position;
            if (moved != Vector3.zero)
            {
                UpdateMood();
                Walk(moved);
            }
            else if (IsMidStep())
            {
                // 발을 든 채로 도착하면 그 걸음을 마저 딛고 선다
                UpdateMood();
                _walked += WalkStep * FramesPerSecond * Time.deltaTime;
                _renderer.sprite = WalkSprite();
            }
            else
            {
                _rested += Time.deltaTime;
                _renderer.sprite = Rest();
            }
        }

        private void Walk(Vector3 moved)
        {
            if (_rested > 0f)
            {
                // 걸음은 늘 팔을 내리고 선 그림에서 시작한다
                _walked = 0f;
                _arms = 0f;
                if (_rested > _actStart)
                {
                    // 방금 한 일은 바로 다시 하지 않는다
                    _act = (Act)(((int)_act + Random.Range(1, ActCount)) % ActCount);
                    _actStart = NextActStart();
                }
                _acted = 0f;
                _actDone = false;
                _rested = 0f;
            }
            _walked += moved.magnitude;
            _renderer.sprite = WalkSprite();
            // 그림은 왼쪽을 보고 있다
            _renderer.flipX = Vector3.Dot(moved, _camera.transform.right) > 0f;
        }

        // 한 바퀴에 두 걸음이고, 걸음마다 앞의 두 장은 두 발이 바닥에 있다
        private bool IsMidStep()
        {
            return (int)(_walked / WalkStep) % (_soft.Open.Walk.Length / 2) >= 2;
        }

        private Sprite WalkSprite()
        {
            Sprite[] walk = CurrentLook().Walk;
            return walk[(int)(_walked / WalkStep) % walk.Length];
        }

        private Sprite Rest()
        {
            int raised = _soft.Open.Arms.Length;
            if (_act != Act.None && !_actDone && _rested >= _actStart)
            {
                // 씨앗은 팔을 내린 채로 꺼내고, 웃을 때는 두 손을 모은다
                float ready = _act == Act.Eat ? 0f : raised;
                if (_arms == ready)
                {
                    Sprite[] act = _act == Act.Eat ? _eat : _smile;
                    int frame = (int)(_acted * FramesPerSecond);
                    if (frame < act.Length)
                    {
                        _acted += Time.deltaTime;
                        return act[frame];
                    }

                    // 두 그림 모두 눈을 감고 두 손을 모은 채로 끝난다
                    _actDone = true;
                    _arms = raised;
                    _mood = Mood.Happy;
                    _untilMood = NextMoodSeconds();
                    _blinking = true;
                    _untilBlink = BlinkSeconds;
                }
                else
                {
                    MoveArms(ready);
                }
            }
            else
            {
                // 걷기 전에 팔을 미리 내린다
                MoveArms(_mood == Mood.Calm || _walker.IsLeaving ? 0f : raised);
            }

            UpdateMood();
            Look look = CurrentLook();
            if (_arms > 0f && _arms < raised)
            {
                return look.Arms[(int)_arms];
            }

            Sprite[] pose = _arms == 0f ? look.Stand : look.Hold;
            float breath = _mood == Mood.Calm ? CalmBreathSeconds : ExcitedBreathSeconds;
            return pose[(int)(_rested / breath) % pose.Length];
        }

        private void MoveArms(float target)
        {
            _arms = Mathf.MoveTowards(_arms, target, FramesPerSecond * Time.deltaTime);
        }

        private void UpdateMood()
        {
            _untilMood -= Time.deltaTime;
            _untilBlink -= Time.deltaTime;
            if (_untilBlink > 0f)
            {
                return;
            }

            _blinking = !_blinking;
            if (!_blinking)
            {
                _untilBlink = Random.value < DoubleBlinkChance ? BlinkSeconds : NextBlinkSeconds();
                return;
            }

            _untilBlink = BlinkSeconds;
            if (_untilMood <= 0f)
            {
                _mood = _mood == Mood.Calm ? Mood.Shy : Mood.Calm;
                _untilMood = NextMoodSeconds();
            }
        }

        private Look CurrentLook()
        {
            Face face = _mood == Mood.Shy ? _shy : _soft;
            return _blinking ? face.Closed : face.Open;
        }

        private static float NextMoodSeconds() => Random.Range(3.5f, 7f);

        private static float NextBlinkSeconds() => Random.Range(1.4f, 4.2f);

        private static float NextActStart() => Random.Range(0.7f, 1.5f);
    }
}
