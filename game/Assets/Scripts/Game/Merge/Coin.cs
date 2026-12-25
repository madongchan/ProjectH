using UnityEngine;

namespace Hamster.Game
{
    public sealed class Coin : MonoBehaviour
    {
        // 꽉 찬 더미의 동전은 눌려서 계속 꿈틀거려, 기준이 낮으면 선 위의 시간이 쌓이지 않는다.
        // 떨어지는 동전은 0.1초면 이 속도를 넘는다
        private const float SettledSpeed = 1f;

        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private CircleCollider2D _collider;
        [SerializeField] private SpriteRenderer _art;

        private bool _touched;
        private Coin _claimedBy;

        public int Tier { get; private set; }
        public bool IsMerging { get; private set; }
        public bool IsSettled => _touched && _body.linearVelocity.sqrMagnitude < SettledSpeed * SettledSpeed;
        public float SecondsAboveLine { get; set; }
        public float Radius => _collider.radius;
        public Vector2 Position => _body.position;

        // 먼저 꺼낸 동전일수록 작다. 한 쌍을 한쪽만 등록하는 데 쓴다
        internal int Serial { get; private set; }

        // 짝의 두 동전 중 번호가 작은 쪽에만 있다
        internal Coin Partner { get; private set; }

        // 풀에서 꺼낼 때마다 앞에 쓰던 값을 남기지 않는다
        internal void Setup(int tier, float radius, Sprite sprite, Vector2 position, int serial)
        {
            Tier = tier;
            Serial = serial;
            _collider.radius = radius;
            _art.sprite = sprite;
            _art.transform.rotation = Quaternion.identity;
            transform.SetPositionAndRotation(position, Quaternion.identity);
            _body.simulated = true;
            _body.position = position;
            _body.rotation = 0f;
            _body.linearVelocity = Vector2.zero;
            _body.angularVelocity = 0f;
            _touched = false;
            IsMerging = false;
            Partner = null;
            _claimedBy = null;
            SecondsAboveLine = 0f;
        }

        // 판이 끝나면 그 자리에 멈춘다. 다시 꺼낼 때 Setup이 푼다
        internal void Freeze()
        {
            _body.simulated = false;
        }

        // 짝이 있는 채로 치워지면 상대는 다시 짝을 찾을 수 있어야 한다
        internal void Unpair()
        {
            Coin other = Partner != null ? Partner : _claimedBy;
            if (other == null)
            {
                return;
            }

            other.IsMerging = false;
            other.Partner = null;
            other._claimedBy = null;
            IsMerging = false;
            Partner = null;
            _claimedBy = null;
        }

        private void OnCollisionEnter2D(Collision2D collision)
        {
            _touched = true;
            Claim(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            Claim(collision);
        }

        // 물리 계산 중에는 표시만 하고, 합치기는 MergeBoard가 뒤에 한다
        private void Claim(Collision2D collision)
        {
            if (IsMerging || !collision.collider.TryGetComponent(out Coin other))
            {
                return;
            }

            if (other.IsMerging || other.Tier != Tier || other.Serial < Serial)
            {
                return;
            }

            IsMerging = true;
            other.IsMerging = true;
            Partner = other;
            other._claimedBy = this;
        }

        // 몸은 굴러가도 그림과 금액은 바로 선다. 도트도 뭉개지지 않는다
        private void LateUpdate()
        {
            _art.transform.rotation = Quaternion.identity;
        }
    }
}
