using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
namespace StationLab3
{
    [InitializeOnLoad]
    public static class StationPlayTrial
    {
        const string Key = "StationLabs.Mode";
        const string Previous = "StationLabs.StartScene";
        static StationPlayTrial() { EditorApplication.playModeStateChanged += Restore; }

        [MenuItem("Tools/Практические/3 - Стойки основной сцены")]
        public static void Sector() => Run("sector", "Scenes/Levels/Sector1_Main");
        [MenuItem("Tools/Практические/3 - Освещение от входа")]
        public static void Front() => Run("front", "Practicals/PR3/StationLive");
        [MenuItem("Tools/Практические/3 - Освещение из центра")]
        public static void Rear() => Run("rear", "Practicals/PR3/StationLive");
        [MenuItem("Tools/Практические/5 - Память объектов и текстур")]
        public static void Memory() => Run("memory", "Practicals/PR5/MemoryLab");

        static void Run(string mode, string scene)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || SceneManager.GetActiveScene().isDirty)
                throw new InvalidOperationException("Сначала сохрани сцену и выйди из Play Mode.");
            var old = EditorSceneManager.playModeStartScene;
            SessionState.SetString(Previous, old ? AssetDatabase.GetAssetPath(old) : "");
            var target = AssetDatabase.LoadAssetAtPath<SceneAsset>("Assets/_Project/" + scene + ".unity");
            if (!target) throw new InvalidOperationException(scene);
            if (mode != "memory")
            {
                string run = DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + "-" + mode;
                SessionState.SetString("StationLabs.Output", Path.GetFullPath(
                    Path.Combine("docs", "optimization", "dec06", "runs", "PR3", run)));
            }
            SessionState.SetString(Key, mode);
            EditorSceneManager.playModeStartScene = target;
            EditorApplication.isPlaying = true;
        }

        static void Restore(PlayModeStateChange state)
        {
            if (state != PlayModeStateChange.EnteredEditMode || SessionState.GetString(Key, "") == "") return;
            string previous = SessionState.GetString(Previous, "");
            EditorSceneManager.playModeStartScene = previous == "" ? null : AssetDatabase.LoadAssetAtPath<SceneAsset>(previous);
            SessionState.EraseString(Previous);
            SessionState.EraseString(Key);
            SessionState.EraseString("StationLabs.Output");
        }
    }
}
