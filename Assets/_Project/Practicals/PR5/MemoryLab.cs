using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;
using UnityEngine.Profiling;
using Stopwatch = System.Diagnostics.Stopwatch;

namespace Optimization.PR5
{
    public sealed class MemoryLab : MonoBehaviour
    {
        public Mesh shardMesh;
        public Material shardMaterial;
        const int Capacity = 512;
        readonly GameObject[] wave = new GameObject[Capacity];
        readonly List<Texture2D> cache = new List<Texture2D>();
        GameObject template;
        Texture2D current;
        StreamWriter waves, textures;
        static long Used => Profiler.GetTotalAllocatedMemoryLong();

        IEnumerator Start()
        {
            string dir = Environment.GetEnvironmentVariable("PR5_DATA");
            #if UNITY_EDITOR
            if (UnityEditor.SessionState.GetString("StationLabs.Mode", "") == "memory")
                dir = Path.GetFullPath(Path.Combine("docs", "optimization", "dec06", "runs", "PR5", DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")));
#endif
            if (string.IsNullOrEmpty(dir)) dir = Path.Combine(Application.persistentDataPath, "PR5");
            Directory.CreateDirectory(dir);
            waves = File.CreateText(Path.Combine(dir, "waves.csv"));
            textures = File.CreateText(Path.Combine(dir, "textures.csv"));
            waves.WriteLine("pair,mode,wave,count,spawn_ms,release_ms,wall_ms,managed_alloc_B,idle_before_B,ready_B,active_B,idle_after_B,gc0,warmup_ms");
            textures.WriteLine("mode,cycle,stage,live_textures,texture_bytes,total_used_B,reserved_B,mono_used_B,format");
            File.WriteAllText(Path.Combine(dir, "device.txt"), Application.unityVersion + "\n" + SystemInfo.operatingSystem + "\n" + SystemInfo.processorType + "\n" + SystemInfo.graphicsDeviceName + "\n" + SystemInfo.graphicsDeviceType + "\n" + Application.platform);
            if (!shardMesh || !shardMaterial) throw new InvalidOperationException("Missing station glass assets");
            template = new GameObject("Образец осколка");
            template.AddComponent<MeshFilter>().sharedMesh = shardMesh;
            template.AddComponent<MeshRenderer>().sharedMaterial = shardMaterial;
            template.AddComponent<BoxCollider>();
            template.SetActive(false);
            for (int pair = 1; pair <= 4; pair++)
            {
                yield return MeasureWaves(pair, pair % 2 == 0);
                yield return MeasureWaves(pair, pair % 2 != 0);
            }
            yield return VerifyPeak(dir);
            foreach (string mode in new[] {"retained", "released", "compressed"})
                yield return MeasureTextures(mode);
            waves.Close();
            textures.Close();
            File.WriteAllText(Path.Combine(dir, "completed.txt"), "32 measured waves per mode; 4 zones per texture mode.");
            #if UNITY_EDITOR
            if (UnityEditor.SessionState.GetString("StationLabs.Mode", "") == "memory")
                UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        IEnumerator VerifyPeak(string directory)
        {
            // A small reserve faces a burst and then returns to its normal size.
            const int reserve = 32;
            var pool = new MarkerPool(template, reserve);
            var active = new GameObject[reserve * 3];
            for (int i = 0; i < active.Length; i++)
                active[i] = pool.Rent(Vector3.right * i);
            var unique = new HashSet<GameObject>(active);
            if (unique.Count != active.Length || pool.AvailableCount != 0)
                throw new InvalidOperationException("Peak wave contains duplicate or missing objects.");
            foreach (var item in active) pool.Return(item);
            yield return null;
            int alive = 0;
            foreach (var item in active) if (item) alive++;
            if (alive != reserve || pool.AvailableCount != reserve)
                throw new InvalidOperationException("Peak reserve did not shrink after frame end.");
            File.WriteAllText(Path.Combine(directory, "peak.csv"),
                $"initial,issued,alive_after_return,destroyed\n{reserve},{unique.Count},{alive},{active.Length-alive}\n");
            pool.Dispose();
            yield return null;
        }

        IEnumerator MeasureWaves(int pair, bool pooled)
        {
            yield return Resources.UnloadUnusedAssets();
            GC.Collect();
            yield return null;
            var timer = new Stopwatch();
            long idleBefore = Used;
            timer.Start();
            var pool = pooled ? new MarkerPool(template, Capacity) : null;
            timer.Stop();
            double setup = timer.Elapsed.TotalMilliseconds;
            for (int n = 0; n <= 8; n++)
            {
                long ready = Used;
                int gc = GC.CollectionCount(0);
                long allocated = GC.GetAllocatedBytesForCurrentThread();
                double wall = Time.realtimeSinceStartupAsDouble;
                timer.Restart();
                for (int i = 0; i < Capacity; i++)
                {
                    Vector3 pos = new Vector3(i % 32, 0, i / 32);
                    if (pooled) wave[i] = pool.Rent(pos);
                    else
                    {
                        wave[i] = Instantiate(template);
                        wave[i].transform.position = pos;
                        wave[i].SetActive(true);
                    }
                }
                timer.Stop();
                double spawn = timer.Elapsed.TotalMilliseconds;
                long bytes = GC.GetAllocatedBytesForCurrentThread() - allocated;
                long active = Used;
                yield return null;
                allocated = GC.GetAllocatedBytesForCurrentThread();
                timer.Restart();
                for (int i = 0; i < Capacity; i++)
                {
                    if (pooled) pool.Return(wave[i]);
                    else Destroy(wave[i]);
                    wave[i] = null;
                }
                timer.Stop();
                bytes += GC.GetAllocatedBytesForCurrentThread() - allocated;
                yield return null; // Destroy is deferred to frame end.
                double elapsed = (Time.realtimeSinceStartupAsDouble - wall) * 1000;
                waves.WriteLine(FormattableString.Invariant($"{pair},{(pooled ? "pool" : "destroy")},{n},{Capacity},{spawn:F4},{timer.Elapsed.TotalMilliseconds:F4},{elapsed:F4},{bytes},{idleBefore},{ready},{active},{Used},{GC.CollectionCount(0)-gc},{setup:F4}"));
            }
            pool?.Dispose();
            yield return null;
        }

        IEnumerator MeasureTextures(string mode)
        {
            yield return Resources.UnloadUnusedAssets();
            Snapshot(mode, 0, "start");
            for (int i = 0; i < 4; i++)
            {
                string folder = mode == "compressed" ? "Packed" : "Raw";
                yield return LoadZone(folder, i);
                // Дать редактору завершить загрузку текстуры на GPU перед чтением памяти.
                for (int frame = 0; frame < 10; frame++) yield return null;
                Snapshot(mode, i + 1, "loaded");
                if (mode == "retained") cache.Add(current);
                current = null;
                yield return Resources.UnloadUnusedAssets();
                GC.Collect();
                yield return null;
                Snapshot(mode, i + 1, "unloaded");
            }
            cache.Clear();
            yield return Resources.UnloadUnusedAssets();
            Snapshot(mode, 4, "cleared");
        }

        IEnumerator LoadZone(string folder, int index)
        {
#if UNITY_EDITOR
            string path = $"Assets/_Project/Practicals/PR5/Fixtures/PR5/{folder}/PR5_zone{index}.jpg";
            // 2800000 — локальный идентификатор основного объекта Texture2D импортированного JPG.
            var request = UnityEditor.AssetDatabase.LoadObjectAsync(path, 2800000);
            yield return request;
            current = (Texture2D)request.LoadedObject;
#else
            var request = Resources.LoadAsync<Texture2D>($"PR5/{folder}/PR5_zone{index}");
            yield return request;
            current = (Texture2D)request.asset;
#endif
            if (!current) throw new InvalidOperationException("Missing PR5 zone " + index);
        }

        void Snapshot(string mode, int cycle, string stage)
        {
            long bytes = 0;
            int count = 0;
            string format = "-";
            foreach (var t in Resources.FindObjectsOfTypeAll<Texture2D>())
            {
                if (!t.name.StartsWith("PR5_zone", StringComparison.Ordinal)) continue;
                bytes += Profiler.GetRuntimeMemorySizeLong(t);
                count++;
                format = t.format.ToString();
            }
            textures.WriteLine(FormattableString.Invariant($"{mode},{cycle},{stage},{count},{bytes},{Used},{Profiler.GetTotalReservedMemoryLong()},{Profiler.GetMonoUsedSizeLong()},{format}"));
        }
    }
}
