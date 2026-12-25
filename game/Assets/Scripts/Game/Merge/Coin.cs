using UnityEngine;

namespace Hamster.Game
{
    public sealed class Coin : MonoBehaviour
    {
        // 꽉 찬 더미의 동전은 눌려서 계속 꿈틀거려, 기준이 낮으면 선 위의 시간이 쌓이지 않는다.
        // 떨어지는 동전은 0.1초면 이 속도를 넘는다
        private const float SettledSpeed = 1f;
        // 튀어나올 때의 처음 크기와 넘치는 정도
        private const float PopFrom = 0.6f;
        private const float PopOvershoot = 3f;

        [SerializeField] private Rigidbody2D _body;
        [SerializeField] private CircleCollider2D _collider;
        [SerializeField] private SpriteRenderer _art;

        private bool _touched;
        private Coin _claimedBy;
        private float _mergeWait;
        private float _restGravity;
        private float _landedDrag;
        private float _rollDamping;
        private float _stopDamping;
        private float _popSeconds;
        private float _popAge;

        public int Tier { get; private set; }
        public bool IsMerging { get; private set; }
        public bool IsSettled => _touched && _body.linearVelocity.sqrMagnitude < SettledSpeed * SettledSpeed;
        public float SecondsAboveLine { get; set; }
        public float Radius => _collider.radius;
        public Vector2 Position => _body.position;
        public float Angle => _body.rotation;

        // 먼저 꺼낸 동전일수록 작다. 한 쌍을 한쪽만 등록하는 데 쓴다
        internal int Serial { get; private set; }

        // 짝의 두 동전 중 번호가 작은 쪽에만 있다
        internal Coin Partner { get; private set; }

        // 풀에서 꺼낼 때마다 앞에 쓰던 값을 남기지 않는다
        internal void Setup(int tier, MergeConfigAsset config, Vector2 position, int serial)
        {
            Tier = tier;
            Serial = serial;
            _collider.radius = config.RadiusOf(tier);
            _art.sprite = config.SpriteOf(tier);
            _art.transform.localScale = Vector3.one;
            _body.gravityScale = config.FallGravity;
            _restGravity = config.RestGravity;
            _landedDrag = config.LandedDrag;
            _body.linearDamping = 0f;
            _rollDamping = config.RollDamping;
            _stopDamping = config.StopDamping;
            _body.angularDamping = _rollDamping;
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
            _mergeWait = 0f;
            _popSeconds = 0f;
            _popAge = 0f;
        }

        // 그림만 커진다. 몸은 처음부터 제 크기라 이웃을 튕겨 내지 않는다
        internal void Pop(float popSeconds, float mergeWait)
        {
            Land();
            _mergeWait = mergeWait;
            _popSeconds = popSeconds;
            if (popSeconds > 0f)
            {
                _art.transform.localScale = new Vector3(PopFrom, PopFrom, 1f);
            }
        }

        internal void Push(Vector2 velocity)
        {
            _body.linearVelocity += velocity;
        }

        // 합쳐 생긴 동전은 아래쪽 짝의 각도를 이어받아 그림이 튀지 않는다
        internal void Turn(float degrees)
        {
            _body.rotation = degrees;
            transform.rotation = Quaternion.Euler(0f, 0f, degrees);
        }

        // 처음 떨어질 때의 빠른 중력은 여기서 끝난다
        private void Land()
        {
            _body.gravityScale = _restGravity;
            _body.linearDamping = _landedDrag;
        }

        internal void Tick(float deltaTime)
        {
            _mergeWait -= deltaTime;
            bool slow = _touched && _body.linearVelocity.sqrMagnitude < SettledSpeed * SettledSpeed;
            _body.angularDamping = slow ? _stopDamping : _rollDamping;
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
            Land();
            Claim(collision);
        }

        private void OnCollisionStay2D(Collision2D collision)
        {
            Claim(collision);
        }

        // 물리 계산 중에는 표시만 하고, 합치기는 MergeBoard가 뒤에 한다
        private void Claim(Collision2D collision)
        {
            if (IsMerging || _mergeWait > 0.0001f || !collision.collider.TryGetComponent(out Coin other))
            {
                return;
            }

            if (other.IsMerging || other._mergeWait > 0.0001f || other.Tier != Tier || other.Serial < Serial)
            {
                return;
            }

            IsMerging = true;
            other.IsMerging = true;
            Partner = other;
            other._claimedBy = this;
        }

        private void LateUpdate()
        {
            if (_popAge >= _popSeconds)
            {
                return;
            }

            _popAge += Time.deltaTime;
            float left = Mathf.Clamp01(_popAge / _popSeconds) - 1f;
            float eased = 1f + (PopOvershoot + 1f) * left * left * left + PopOvershoot * left * left;
            float scale = Mathf.LerpUnclamped(PopFrom, 1f, eased);
            _art.transform.localScale = new Vector3(scale, scale, 1f);
        }
    }
}
