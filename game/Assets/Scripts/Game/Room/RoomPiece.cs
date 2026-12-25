using UnityEngine;

namespace Hamster.Game
{
    // 외곽선이 같은 순위의 물건끼리도 가를 수 있게 렌더러마다 다른 번호를 준다.
    // 번호는 렌더러 값이라 SRP Batcher가 그대로 묶는다
    [ExecuteAlways]
    [RequireComponent(typeof(MeshRenderer))]
    public sealed class RoomPiece : MonoBehaviour
    {
        // 셰이더가 8비트로 담으므로 1~254. 그보다 많이 놓으면 번호가 겹친다
        private const int MaxId = 254;

        private static readonly bool[] Used = new bool[MaxId + 1];

        private int _id;

        public int Id => _id;

        private void OnEnable()
        {
            _id = 1;
            while (_id < MaxId && Used[_id])
            {
                _id++;
            }
            Used[_id] = true;
            GetComponent<MeshRenderer>().SetShaderUserValue((uint)_id);
        }

        private void OnDisable()
        {
            Used[_id] = false;
        }
    }
}
