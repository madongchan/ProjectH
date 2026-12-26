using UniCore.Transition;
using UnityEngine;

namespace Hamster.Game
{
    // 화면을 덮고 다른 장면으로 간다. 덮개는 장면과 함께 없어지지 않게 따로 두고, 다 열리면 지운다
    public static class SceneChange
    {
        public const string House = "House";
        public const string Merge = "Merge";

        private static ScreenTransition _cover;

        public static async void Go(ScreenTransition coverPrefab, string scene)
        {
            if (_cover != null)
            {
                return;
            }

            ScreenTransition cover = _cover = Object.Instantiate(coverPrefab);
            Object.DontDestroyOnLoad(cover.gameObject);
            await cover.TryLoadAsync(scene);
            if (cover != null)
            {
                Object.Destroy(cover.gameObject);
            }
        }
    }
}
