using System;
using UnityEditor;
using UnityEditor.Build.Reporting;

namespace Optimization.PR5
{
    public static class MemoryLabBuild
    {
        const string Root = "Assets/_Project/Practicals/PR5";

        public static void Build()
        {
            string target = Environment.GetEnvironmentVariable("PR5_PLAYER");
            if (string.IsNullOrEmpty(target))
                throw new InvalidOperationException("Задай путь к сборке в PR5_PLAYER.");
            BuildWithFixtures(new BuildPlayerOptions {
                scenes = new[] { Root + "/MemoryLab.unity" },
                locationPathName = target,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.Development
            });
        }

        public static BuildReport BuildWithFixtures(BuildPlayerOptions options)
        {
            // Только отдельная лабораторная сборка включает контрольные текстуры в Resources.
            string guid = AssetDatabase.CreateFolder("Assets", "StationMemoryBuild_" + Guid.NewGuid().ToString("N"));
            string temporary = AssetDatabase.GUIDToAssetPath(guid);
            if (string.IsNullOrEmpty(temporary)) throw new InvalidOperationException("Не создана папка сборки.");
            try
            {
                if (!AssetDatabase.CopyAsset(Root + "/Fixtures", temporary + "/Resources"))
                    throw new InvalidOperationException("Не удалось скопировать тестовые текстуры.");
                var result = BuildPipeline.BuildPlayer(options);
                if (result.summary.result != BuildResult.Succeeded)
                    throw new InvalidOperationException(result.summary.result.ToString());
                return result;
            }
            finally
            {
                AssetDatabase.DeleteAsset(temporary);
            }
        }
    }
}
