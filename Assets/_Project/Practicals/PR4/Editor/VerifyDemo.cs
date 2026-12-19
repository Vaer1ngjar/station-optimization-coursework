using System.IO;
using System.Collections.Generic;
using System.Globalization;
using MyTestDip.AI.Behaviors;
using UnityEditor;
using UnityEngine;

namespace Practicals.PR4.Editor
{
    public static class VerifyDemo
    {
        [MenuItem("Tools/Практические/4 - Проверить путь до хранилища")]
        public static void Run()
        {
            var obj = new GameObject("Проверка маршрута") { hideFlags = HideFlags.HideAndDontSave };
            try
            {
                var demo = obj.AddComponent<RouteDemo>();
                demo.ResetDemo();
                int length = demo.Steps;
                if (length <= 0) throw new System.Exception("Цель недоступна");
                Directory.CreateDirectory("docs/optimization/dec06/04-data");
                File.WriteAllBytes("docs/optimization/dec06/04-data/prototype.png", demo.Board.EncodeToPNG());
                demo.Advance();
                if (demo.SetGoal(demo.Goal)) throw new System.Exception("Повторная цель вызвала пересчёт");
                for (int i = 1; i < length; i++) demo.Advance();
                if (demo.Cell != demo.Goal) throw new System.Exception("Цель не достигнута");
                MeasureSearchPoints();
                Debug.Log($"ПР 4: проверено в Unity, длина пути {length} шагов.");
            }
            finally { Object.DestroyImmediate(obj); }
        }

        // Измеряем только фильтр точек обыска, отдельно от NavMesh и отображения уровня.
        private static void MeasureSearchPoints()
        {
            var points = new List<Vector3> { Vector3.zero, Vector3.right * 4f, Vector3.forward * 6f, Vector3.left * 3f };
            var candidates = new[] { Vector3.zero, Vector3.one * 8f, Vector3.right, Vector3.forward * 6.5f };
            const float radius = 1f;
            foreach (Vector3 candidate in candidates)
            {
                if (PreviousFilter(points, candidate, radius) != GuardRoute.HasNearbyPoint(points, candidate, radius))
                    throw new System.Exception("Изменился выбор точки обыска");
            }
            const int count = 20000;
            var rows = new List<string> { "round,mode,checks,near,elapsed_ms,allocated_B" };
            for (int round = -1; round < 7; round++)
            {
                for (int variant = 0; variant < 2; variant++)
                {
                    bool previous = ((round + variant) & 1) == 0;
                    int near = 0;
                    var watch = new System.Diagnostics.Stopwatch();
                    long bytes = System.GC.GetAllocatedBytesForCurrentThread();
                    watch.Start();
                    for (int i = 0; i < count; i++)
                    {
                        Vector3 candidate = candidates[i % candidates.Length];
                        if (previous ? PreviousFilter(points, candidate, radius) : GuardRoute.HasNearbyPoint(points, candidate, radius))
                            near++;
                    }
                    watch.Stop();
                    long allocated = System.GC.GetAllocatedBytesForCurrentThread() - bytes;
                    if (near != count / 2) throw new System.Exception("Не совпало число близких точек");
                    if (round >= 0)
                        rows.Add(string.Format(CultureInfo.InvariantCulture, "{0},{1},{2},{3},{4:F6},{5}",
                            round, previous ? "predicate" : "loop", count, near, watch.Elapsed.TotalMilliseconds, allocated));
                }
            }
            File.WriteAllLines("docs/optimization/dec06/04-data/guard.csv", rows);
        }

        private static bool PreviousFilter(List<Vector3> points, Vector3 end, float radius)
        {
            return points.Exists(point => Vector3.Distance(point, end) < radius);
        }
    }
}
