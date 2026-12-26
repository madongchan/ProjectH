using System.IO;
using Hamster.Game;
using NUnit.Framework;
using UniCore.Save;
using UnityEngine;

namespace Hamster.PlayTests
{
    // 장면 시험이 실제 저장을 건드리지 않게 모든 시험을 임시 폴더에서 돌린다
    [SetUpFixture]
    public sealed class SaveFolder
    {
        [OneTimeSetUp]
        public void Use()
        {
            GameSaves.Folder = Path.Combine(Application.temporaryCachePath, "save-tests");
            Clear();
        }

        [OneTimeTearDown]
        public void Restore()
        {
            Clear();
            GameSaves.Folder = null;
        }

        public static void Clear()
        {
            GameSaves.Close();
            if (Directory.Exists(GameSaves.Folder))
            {
                Directory.Delete(GameSaves.Folder, true);
            }
        }

        // 돈을 가진 저장을 미리 만든다
        public static void Start(long money)
        {
            Clear();
            var runner = new GameObject("Runner").AddComponent<SaveRunner>();
            PlayerSave save = GameSaves.Open(runner);
            save.Data.Money = money;
            save.Write();
            Object.DestroyImmediate(runner.gameObject);
        }

        // 파일에 실제로 쓰인 것을 읽는다
        public static Rules.GameSave Read()
        {
            GameSaves.Close();
            var runner = new GameObject("Runner").AddComponent<SaveRunner>();
            PlayerSave save = GameSaves.Open(runner);
            Object.DestroyImmediate(runner.gameObject);
            return save.Data;
        }
    }
}
