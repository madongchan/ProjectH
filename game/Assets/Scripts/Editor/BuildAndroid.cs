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
        private const string RoomScene = "Assets/Scenes/RoomTest.unity";

        // 광고 시험 장면으로 시작한다
        public static void Development()
        {
            Build(EnabledScenes(), DevelopmentApkPath);
        }

        // 방 장면으로 시작한다. 배포 빌드의 장면 순서(Build Settings)는 그대로다
        public static void DevelopmentRoom()
        {
            string[] scenes = EnabledScenes().OrderByDescending(path => path == RoomScene).ToArray();
            if (scenes.FirstOrDefault() != RoomScene)
            {
                throw new InvalidOperationException($"{RoomScene} is not enabled in Build Settings.");
            }

            Build(scenes, RoomApkPath);
        }

        private static string[] EnabledScenes()
        {
            return EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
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
