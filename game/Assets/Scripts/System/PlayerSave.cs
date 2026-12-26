using Hamster.Rules;
using UniCore.Save;

namespace Hamster.Game
{
    // 열어 둔 저장. 파일을 읽지 못했으면 놀 수는 있지만 아무것도 쓰지 않는다
    public sealed class PlayerSave
    {
        private readonly SaveStore<GameSave> _store;

        public PlayerSave(GameSave data, SaveStore<GameSave> store)
        {
            Data = data;
            _store = store;
        }

        public GameSave Data { get; }
        public bool CanSave => _store != null;

        // 장면이 바뀔 때마다 그 장면의 SaveRunner에 맡긴다
        public void KeepIn(SaveRunner runner)
        {
            runner.Add(_store);
        }

        // 앱이 뒤로 가거나 꺼질 때, 또는 잠시 뒤에 쓴다
        public void MarkDirty()
        {
            _store?.MarkDirty();
        }

        // 지금 바로 쓴다. 쓰지 못했으면 false이고, SaveRunner가 나중에 다시 쓴다
        public bool Write()
        {
            _store?.MarkDirty();
            return _store != null && _store.Flush();
        }
    }
}
