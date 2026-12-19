using System.Collections.Generic;
using UnityEngine;

namespace MyTestDip.Level
{
    // Геометрия линии разметки: из ломаной (точки пути) делает плоскую полосу и стрелки.
    // Чистый класс без MonoBehaviour — его проверяют тесты EditMode.
    public static class GuideRibbon
    {
        // Расставляет точки вдоль ломаной через равный шаг (первая и последняя точки сохраняются).
        // Нужно, чтобы на пандусах полоса шла по уклону, а не напрямую сквозь пол.
        public static List<Vector3> Resample(IList<Vector3> path, float step)
        {
            var result = new List<Vector3>();
            if (path == null || path.Count == 0) return result;
            result.Add(path[0]);
            for (int i = 1; i < path.Count; i++)
            {
                Vector3 a = path[i - 1];
                Vector3 b = path[i];
                float length = Vector3.Distance(a, b);
                int parts = Mathf.Max(1, Mathf.CeilToInt(length / step));
                for (int k = 1; k <= parts; k++) result.Add(Vector3.Lerp(a, b, (float)k / parts));
            }
            return result;
        }

        // Строит полосу шириной width вдоль точек и стрелки через arrowSpacing метров.
        // Вершины и треугольники дописываются в переданные списки.
        public static void Build(IList<Vector3> points, float width, float arrowSpacing, List<Vector3> vertices, List<int> triangles)
        {
            if (points == null || points.Count < 2) return;
            float half = width * 0.5f;

            // Полоса: у каждой точки две вершины — слева и справа от направления движения.
            int start = vertices.Count;
            for (int i = 0; i < points.Count; i++)
            {
                Vector3 side = SideAt(points, i) * half;
                vertices.Add(points[i] - side);
                vertices.Add(points[i] + side);
            }
            for (int i = 0; i < points.Count - 1; i++)
            {
                int v = start + i * 2;
                // Треугольники смотрят вверх (обход по часовой, если смотреть сверху).
                triangles.Add(v); triangles.Add(v + 2); triangles.Add(v + 1);
                triangles.Add(v + 1); triangles.Add(v + 2); triangles.Add(v + 3);
            }

            // Стрелки: треугольник остриём по ходу движения, чуть выше полосы, чтобы не мерцал.
            if (arrowSpacing <= 0f) return;
            float walked = 0f;
            float nextArrow = arrowSpacing * 0.5f;
            for (int i = 1; i < points.Count; i++)
            {
                Vector3 a = points[i - 1];
                Vector3 b = points[i];
                float length = Vector3.Distance(a, b);
                while (length > 0f && nextArrow <= walked + length)
                {
                    Vector3 at = Vector3.Lerp(a, b, (nextArrow - walked) / length);
                    AddArrow(at, (b - a).normalized, width, vertices, triangles);
                    nextArrow += arrowSpacing;
                }
                walked += length;
            }
        }

        private static Vector3 SideAt(IList<Vector3> points, int i)
        {
            Vector3 from = points[Mathf.Max(0, i - 1)];
            Vector3 to = points[Mathf.Min(points.Count - 1, i + 1)];
            Vector3 forward = to - from;
            forward.y = 0f;
            if (forward.sqrMagnitude < 0.0001f) forward = Vector3.forward;
            return Vector3.Cross(Vector3.up, forward.normalized);
        }

        private static void AddArrow(Vector3 at, Vector3 forward, float width, List<Vector3> vertices, List<int> triangles)
        {
            Vector3 flat = new Vector3(forward.x, 0f, forward.z).normalized;
            Vector3 side = Vector3.Cross(Vector3.up, flat);
            Vector3 lift = new Vector3(0f, 0.005f, 0f);
            float halfBase = width * 1.8f;
            float length = width * 2.5f;
            int v = vertices.Count;
            // Высоту берём с наклона пути, чтобы стрелка на пандусе лежала на полу.
            vertices.Add(at + forward * (length * 0.5f) + lift);
            vertices.Add(at - forward * (length * 0.5f) + side * halfBase + lift);
            vertices.Add(at - forward * (length * 0.5f) - side * halfBase + lift);
            triangles.Add(v); triangles.Add(v + 1); triangles.Add(v + 2);
        }
    }
}
