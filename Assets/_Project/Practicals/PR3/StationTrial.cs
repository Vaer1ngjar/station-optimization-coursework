using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace StationLab3
{
    public sealed class StationTrial : MonoBehaviour
    {
        public Camera survey;
        public GameObject architecture;
        public Light[] lamps;
        static readonly string[] Modes = { "full", "lod", "fixed", "baked", "batch", "occlusion" };
        static int step;
        static readonly FrameTiming[] timing = new FrameTiming[1];

        IEnumerator Start()
        {
            var args = Environment.GetCommandLineArgs();
            #if UNITY_EDITOR
            string trial = UnityEditor.SessionState.GetString("StationLabs.Mode", "");
            if (trial == "front" || trial == "rear")
            {
                string output = UnityEditor.SessionState.GetString("StationLabs.Output", "");
                args = trial == "rear" ? new[] { "-pr3output", output, "-pr3rear" } : new[] { "-pr3output", output };
            }
#endif
            int arg = Array.IndexOf(args, "-pr3output");
            if (arg < 0 || arg + 1 >= args.Length) yield break;
            string folder = args[arg + 1];
            Directory.CreateDirectory(folder);
            Application.runInBackground = true;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            string mode = Modes[step % Modes.Length];
            int repeat = step / Modes.Length;
            bool baked = mode == "baked";
            bool moving = mode == "full" || mode == "lod";
            survey.useOcclusionCulling = mode == "occlusion";
            foreach (var group in FindObjectsByType<LODGroup>(FindObjectsSortMode.None))
                group.ForceLOD(mode == "full" ? 0 : -1);
            foreach (var lamp in lamps) lamp.enabled = !baked;
            if (mode == "batch" || mode == "occlusion") StaticBatchingUtility.Combine(architecture);
            Vector3 origin = lamps[1].transform.position;
            int view = args.Contains("-pr3rear") ? 1 : 0;
            if (view == 1) survey.transform.SetPositionAndRotation(new Vector3(2.6f,1.8f,10f),Quaternion.Euler(4,168,0));
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Draw Calls Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render, "Triangles Count");
            var csv = new List<string>();
            var gpuStamps = new HashSet<ulong>();
            #if UNITY_EDITOR
            // Render the configured view before accepting frames: first use can compile shaders.
            int readyFrames = 0;
            while (readyFrames < 15)
            {
                yield return null;
                readyFrames = UnityEditor.ShaderUtil.anythingCompiling ? 0 : readyFrames + 1;
            }
#endif
            for (int i = 0; i < 180; ++i)
            {
                if (moving) lamps[1].transform.position = origin + Vector3.right * Mathf.Sin(i * .05f);
                FrameTimingManager.CaptureFrameTimings();
                yield return null;
                if (i < 60) continue;
                bool valid = FrameTimingManager.GetLatestTimings(1,timing)>0 && timing[0].gpuFrameTime>0 && gpuStamps.Add(timing[0].frameStartTimestamp);
                csv.Add(FormattableString.Invariant($"{repeat},{view},{mode},{i},{Time.unscaledDeltaTime*1000:F5},{(valid ? timing[0].gpuFrameTime.ToString("F5", CultureInfo.InvariantCulture) : "")},{calls.LastValue},{tris.LastValue},{Texture.currentTextureMemory}"));
            }
            if (repeat == 2)
            {
                ScreenCapture.CaptureScreenshot(Path.Combine(folder,$"view{view}-{mode}.png"));
                for(int i=0;i<5;i++) yield return null;
            }
            string file = Path.Combine(folder,"frames.csv");
            if (!File.Exists(file)) File.WriteAllText(file,"repeat,view,mode,frame,frame_ms,gpu_ms,draw_calls,triangles,texture_bytes\n");
            File.AppendAllLines(file,csv);
            File.WriteAllText(Path.Combine(folder,"device.txt"), $"{SystemInfo.graphicsDeviceName}\n{SystemInfo.graphicsDeviceVersion}\n{SystemInfo.processorType}\n{Screen.width} x {Screen.height}\n{Application.unityVersion}\nLOD bias {QualitySettings.lodBias}");
            if (++step == Modes.Length * 3)
            {
                step = 0;
#if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
#else
                Application.Quit();
#endif
                yield break;
            }
            string next = Modes[step % Modes.Length] == "baked" ? "StationBaked" : "StationLive";
#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                "Assets/_Project/Practicals/PR3/" + next + ".unity", new LoadSceneParameters(LoadSceneMode.Single));
#else
            SceneManager.LoadScene(next);
#endif
        }
    }
}