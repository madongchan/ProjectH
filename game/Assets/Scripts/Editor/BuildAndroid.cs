using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Hamster.EditorTools
{
    public static class BuildAndroid
    {
        private const string DevelopmentApkPath = "Builds/dev.apk";

        public static void Development()
        {
            var options = new BuildPlayerOptions
            {
                scenes = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray(),
                locationPathName = DevelopmentApkPath,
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
