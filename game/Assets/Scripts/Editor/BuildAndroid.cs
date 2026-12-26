using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Hamster.EditorTools
{
    public static class BuildAndroid
    {
        private const string DevelopmentApkPath = "Builds/dev.apk";

        private const string RoomApkPath = "Builds/dev-room.apk";
        private const string AdScene = "Assets/Scenes/AdTest.unity";

        // 광고 시험 장면으로 시작한다
        public static void Development()
        {
            Build(StartingWith(AdScene), DevelopmentApkPath);
        }

        // 하숙집에서 시작하는 게임. 배포 빌드의 장면 순서(Build Settings)는 그대로다
        public static void DevelopmentRoom()
        {
            Build(StartingWith(HouseSceneBuilder.ScenePath), RoomApkPath);
        }

        private static string[] StartingWith(string first)
        {
            string[] scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path)
                .OrderByDescending(path => path == first).ToArray();
            if (scenes.FirstOrDefault() != first)
            {
                throw new InvalidOperationException($"{first} is not enabled in Build Settings.");
            }

            return scenes;
        }

        private static void Build(string[] scenes, string apkPath)
        {
            var options = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = apkPath,
                target = BuildTarget.Android,
                options = BuildOptions.Development,
            };

            // 장면이 하나도 없으면 Unity가 열려 있는 장면을 대신 빌드해 성공해 버린다
            if (options.scenes.Length == 0)
            {
                throw new InvalidOperationException("No enabled scenes in Build Settings.");
            }

            BuildSummary summary = BuildPipeline.BuildPlayer(options).summary;
            if (summary.result != BuildResult.Succeeded)
            {
                throw new InvalidOperationException($"Android build {summary.result}: {summary.totalErrors} error(s).");
            }
        }
    }
}
