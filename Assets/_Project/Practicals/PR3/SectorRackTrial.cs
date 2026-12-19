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
    // Activated only by the explicit lab-player launch options.
    public sealed class SectorRackTrial : MonoBehaviour
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void SelectExperiment()
        {
            #if UNITY_EDITOR
            if (UnityEditor.SessionState.GetString("StationLabs.Mode", "") == "sector")
            {
                new GameObject("Камера замера серверной").AddComponent<SectorRackTrial>();
                return;
            }
#endif
            var args = Environment.GetCommandLineArgs();
            if (args.Contains("-lab5")) { SceneManager.LoadScene("MemoryLab"); return; }
            if (args.Contains("-lab4")) { SceneManager.LoadScene("Pathfinding"); return; }
            if (!args.Contains("-sector-racks")) return;
            SceneManager.sceneLoaded += OnSectorLoaded;
            SceneManager.LoadScene("Sector1_Main");
        }

        static void OnSectorLoaded(Scene scene, LoadSceneMode mode)
        {
            if (scene.name != "Sector1_Main") return;
            SceneManager.sceneLoaded -= OnSectorLoaded;
            new GameObject("Камера замера серверной").AddComponent<SectorRackTrial>();
        }

        IEnumerator Start()
        {
            yield return null;
            Time.timeScale = 0;
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = -1;
            Application.runInBackground = true;
            foreach (var existing in FindObjectsByType<Camera>(FindObjectsSortMode.None))
                existing.enabled = false;
            foreach (var canvas in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
                canvas.enabled = false;
            var camera = gameObject.AddComponent<Camera>();
            camera.transform.SetPositionAndRotation(new Vector3(37.05f,1.65f,25.2f),Quaternion.Euler(2,48,0));
            camera.fieldOfView = 65;
            var groups = new List<LODGroup>();
            foreach (var rack in FindObjectsByType<Transform>(FindObjectsSortMode.None))
            {
                if (rack.name != "Furn_ServerRack") continue;
                var group = rack.GetComponent<LODGroup>();
                if (!group) throw new InvalidOperationException("На стойке нет группы LOD");
                groups.Add(group);
            }
            if (groups.Count == 0) throw new InvalidOperationException("No racks in scope");
            var strips = groups.SelectMany(group => new[] {
                group.transform.Find("Strip").GetComponent<Renderer>(),
                group.transform.Find("StatusStrip").GetComponent<Renderer>()
            }).ToArray();
            string folder = Environment.GetEnvironmentVariable("SECTOR_RESULTS");
            #if UNITY_EDITOR
            folder = UnityEditor.SessionState.GetString("StationLabs.Output", folder ?? "");
#endif
            if (string.IsNullOrEmpty(folder)) throw new InvalidOperationException("Для замера укажи каталог SECTOR_RESULTS.");
            Directory.CreateDirectory(folder);
            using var calls = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Draw Calls Count");
            using var tris = ProfilerRecorder.StartNew(ProfilerCategory.Render,"Triangles Count");
            using var writer = new StreamWriter(Path.Combine(folder,"sector.csv"));
            writer.WriteLine("repeat,mode,frame,ms,draw_calls,triangles,racks");
            for (int repeat=0;repeat<3;repeat++)
            for (int j=0;j<3;j++)
            {
                int variant = (repeat + j) % 3;
                string mode = variant == 0 ? "full" : variant == 1 ? "strips" : "lod";
                Configure(groups, strips, variant);
                for (int frame=0;frame<180;frame++)
                {
                    yield return null;
                    if (frame>=60) writer.WriteLine(FormattableString.Invariant($"{repeat},{mode},{frame},{Time.unscaledDeltaTime*1000:F5},{calls.LastValue},{tris.LastValue},{groups.Count}"));
                }
                if(repeat==0 && variant != 1)
                {
                    ScreenCapture.CaptureScreenshot(Path.Combine(folder,variant == 0 ? "sector-full.png" : "sector-lod.png"));
                    for(int frame=0;frame<8;frame++) yield return null;
                }
            }
            // Separate from the timed frames: print-quality views of the actual sector.
            var target = RenderTexture.GetTemporary(1600, 900, 24);
            var oldActive = RenderTexture.active;
            var photo = new Texture2D(target.width, target.height, TextureFormat.RGB24, false);

            try
            {
                camera.targetTexture = target;
                camera.aspect = (float)target.width / target.height;
                foreach (bool full in new[] { true, false })
                {
                    Configure(groups, strips, full ? 0 : 2);
                    yield return null;
                    camera.Render();
                    RenderTexture.active = target;
                    photo.ReadPixels(new Rect(0, 0, target.width, target.height), 0, 0);
                    photo.Apply();
                    File.WriteAllBytes(Path.Combine(folder, full ? "server-before.png" : "server-after.png"), photo.EncodeToPNG());
                }
            }
            finally
            {
                camera.targetTexture = null;
                camera.ResetAspect();
                RenderTexture.active = oldActive;
                RenderTexture.ReleaseTemporary(target);
                Destroy(photo);
            }
            writer.Flush();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        static void Configure(List<LODGroup> groups, Renderer[] strips, int variant)
        {
            foreach (var group in groups) group.ForceLOD(variant == 2 ? -1 : 0);
            foreach (var strip in strips)
                strip.shadowCastingMode = variant == 0
                    ? UnityEngine.Rendering.ShadowCastingMode.On
                    : UnityEngine.Rendering.ShadowCastingMode.Off;
        }
    }
}
