using UnityEngine;

namespace Hamster.Game
{
    // 정해 둔 길을 천천히 왕복하고, 점마다 쉬는 시간이 조금씩 다르다
    public sealed class PathWalker : MonoBehaviour
    {
        [SerializeField] private Vector3[] _points;
        [SerializeField] private float _speed = 0.5f;
        [SerializeField] private float _shortestRest = 7f;
        [SerializeField] private float _longestRest = 10f;

        private int _target = 1;
        private int _direction = 1;
        private float _rest;

        // 곧 걷기 시작한다
        public bool IsLeaving => _rest < 0.4f;

        private void Awake()
        {
            _rest = Random.Range(_shortestRest, _longestRest);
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

            _rest = Random.Range(_shortestRest, _longestRest);
            if (_target + _direction < 0 || _target + _direction >= _points.Length)
            {
                _direction = -_direction;
            }
            _target += _direction;
        }
    }
}
