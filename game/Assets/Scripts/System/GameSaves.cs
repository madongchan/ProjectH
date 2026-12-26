using System;
using System.IO;
using Hamster.Rules;
using UniCore.Save;
using UnityEngine;

namespace Hamster.Game
{
    // 저장 파일을 여는 곳은 여기 하나다. 한 번 열면 장면이 바뀌어도 이어 쓰므로, 쓰지 못한 돈도 남아 있다
    public static class GameSaves
    {
        private const string FileName = "save.json";

        // 판 도중에 앱이 갑자기 죽어도 이만큼만 잃는다. 자주 쓰면 화면이 끊길 수 있다
        private const double WriteEverySeconds = 30;

        private static PlayerSave _opened;

        // 시험이 실제 저장을 건드리지 않게 다른 폴더를 넣는다. 비어 있으면 앱의 저장 폴더
        public static string Folder { get; set; }

        // 다음 Open이 파일을 다시 읽게 한다
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void Close()
        {
            _opened = null;
        }

        public static PlayerSave Open(SaveRunner runner)
        {
            if (_opened != null)
            {
                _opened.KeepIn(runner);
                return _opened;
            }

            SaveStore<GameSave> store = SaveStores.Create<GameSave>(FileName, options =>
            {
                options.Folder = Folder ?? options.Folder;
                options.IsValid = GameSave.IsValid;
                options.DelaySeconds = WriteEverySeconds;
            });

            SaveLoadStatus status;
            try
            {
                status = store.Load();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogException(exception);
                return new PlayerSave(new GameSave(), null);
            }

            if (store.LoadError != null)
            {
                Debug.LogWarning($"저장을 불러온 결과 {status}: {store.LoadError}");
            }

            // 더 새 버전의 파일과 읽지 못한 파일은 그대로 두고 덮어쓰지 않는다
            if (status == SaveLoadStatus.TooNew || status == SaveLoadStatus.Unreadable)
            {
                return new PlayerSave(store.Data, null);
            }

            _opened = new PlayerSave(store.Data, store);
            _opened.KeepIn(runner);
            return _opened;
        }
    }
}
