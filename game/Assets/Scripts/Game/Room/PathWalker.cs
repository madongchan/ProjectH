using UnityEngine;

namespace Hamster.Game
{
    // 정해 둔 길을 천천히 왕복한다
    public sealed class PathWalker : MonoBehaviour
    {
        [SerializeField] private Vector3[] _points;
        [SerializeField] private float _speed = 0.6f;

        private float _travelled;

        private void Update()
        {
            float length = 0f;
            for (int i = 1; i < _points.Length; i++)
            {
                length += Vector3.Distance(_points[i - 1], _points[i]);
            }

            _travelled += _speed * Time.deltaTime;
            float left = Mathf.PingPong(_travelled, length);
            for (int i = 1; i < _points.Length; i++)
            {
                float step = Vector3.Distance(_points[i - 1], _points[i]);
                if (left <= step)
                {
                    transform.position = Vector3.Lerp(_points[i - 1], _points[i], left / step);
                    return;
                }
                left -= step;
            }
        }
    }
}
