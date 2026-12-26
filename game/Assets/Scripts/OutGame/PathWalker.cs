using System;
using System.Collections.Generic;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Hamster.Game
{
    // 길을 천천히 걷고, 길이 끝날 때마다 쉰다. 쉬는 시간은 매번 조금씩 다르다
    public sealed class PathWalker : MonoBehaviour
    {
        // Route가 없을 때 왕복하는 점들. 점마다 쉰다
        [SerializeField] private Vector3[] _points;
        [SerializeField] private float _speed = 0.5f;
        [SerializeField] private float _shortestRest = 7f;
        [SerializeField] private float _longestRest = 10f;

        private readonly List<Vector3> _path = new List<Vector3>();
        private int _step;
        private int _target = 1;
        private int _direction = 1;
        private float _rest;

        // 쉬고 나면 다음 길을 빈 목록에 채운다. 채우지 않으면 한 번 더 쉰다
        public Action<List<Vector3>> Route { get; set; }

        // 곧 걷기 시작한다
        public bool IsLeaving => _rest < 0.4f;

        private void Awake()
        {
            Rest();
        }

        // 걷던 길을 버리고 그 자리에서 쉰다
        public void StandAt(Vector3 position)
        {
            transform.position = position;
            _path.Clear();
            _step = 0;
            Rest();
        }

        private void Update()
        {
            if (_rest > 0f)
            {
                _rest -= Time.deltaTime;
                return;
            }

            if (_step == _path.Count)
            {
                _path.Clear();
                _step = 0;
                (Route ?? BackAndForth)(_path);
                if (_path.Count == 0)
                {
                    Rest();
                    return;
                }
            }

            Vector3 goal = _path[_step];
            transform.position = Vector3.MoveTowards(transform.position, goal, _speed * Time.deltaTime);
            if (transform.position != goal)
            {
                return;
            }

            _step++;
            if (_step == _path.Count)
            {
                Rest();
            }
        }

        private void Rest()
        {
            _rest = Random.Range(_shortestRest, _longestRest);
        }

        private void BackAndForth(List<Vector3> path)
        {
            path.Add(_points[_target]);
            if (_target + _direction < 0 || _target + _direction >= _points.Length)
            {
                _direction = -_direction;
            }
            _target += _direction;
        }
    }
}
