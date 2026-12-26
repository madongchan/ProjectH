using UnityEngine;

namespace Hamster.Game
{
    // 정해 둔 길을 천천히 왕복하고, 점마다 잠깐 쉰다
    public sealed class PathWalker : MonoBehaviour
    {
        [SerializeField] private Vector3[] _points;
        [SerializeField] private float _speed = 0.6f;
        [SerializeField] private float _restSeconds = 3f;

        private int _target = 1;
        private int _direction = 1;
        private float _rest;

        private void Awake()
        {
            _rest = _restSeconds;
        }

        private void Update()
        {
            if (_rest > 0f)
            {
                _rest -= Time.deltaTime;
                return;
            }

            Vector3 goal = _points[_target];
            transform.position = Vector3.MoveTowards(transform.position, goal, _speed * Time.deltaTime);
            if (transform.position != goal)
            {
                return;
            }

            _rest = _restSeconds;
            if (_target + _direction < 0 || _target + _direction >= _points.Length)
            {
                _direction = -_direction;
            }
            _target += _direction;
        }
    }
}
