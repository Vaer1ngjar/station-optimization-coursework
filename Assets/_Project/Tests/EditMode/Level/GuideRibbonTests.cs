using System.Collections.Generic;
using MyTestDip.Level;
using NUnit.Framework;
using UnityEngine;

namespace MyTestDip.Tests.EditMode.Level
{
    public class GuideRibbonTests
    {
        [Test]
        public void Resample_KeepsEnds_AndStepIsNotLonger()
        {
            var path = new List<Vector3> { Vector3.zero, new Vector3(0, 0, 5), new Vector3(3, 0, 5) };
            List<Vector3> points = GuideRibbon.Resample(path, 0.4f);

            Assert.AreEqual(path[0], points[0]);
            Assert.AreEqual(path[2], points[points.Count - 1]);
            for (int i = 1; i < points.Count; i++)
                Assert.LessOrEqual(Vector3.Distance(points[i - 1], points[i]), 0.4f + 0.0001f);
        }

        [Test]
        public void Resample_EmptyPath_GivesNothing()
        {
            Assert.AreEqual(0, GuideRibbon.Resample(new List<Vector3>(), 0.4f).Count);
        }

        [Test]
        public void Build_StripHasWidthAcrossDirection()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(0, 0, 1) };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            GuideRibbon.Build(points, 0.2f, 0f, vertices, triangles);

            // 2 точки × 2 вершины, 2 треугольника; при движении по +z полоса раздвинута по x.
            Assert.AreEqual(4, vertices.Count);
            Assert.AreEqual(6, triangles.Count);
            Assert.AreEqual(0.2f, Vector3.Distance(vertices[0], vertices[1]), 0.0001f);
            Assert.AreEqual(0f, vertices[0].z, 0.0001f);
        }

        [Test]
        public void Build_TrianglesFaceUp()
        {
            var points = new List<Vector3> { Vector3.zero, new Vector3(2, 0, 0), new Vector3(2, 0, 3) };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            GuideRibbon.Build(points, 0.12f, 1f, vertices, triangles);

            for (int t = 0; t < triangles.Count; t += 3)
            {
                Vector3 a = vertices[triangles[t]], b = vertices[triangles[t + 1]], c = vertices[triangles[t + 2]];
                // В Unity лицевая сторона — обход по часовой; нормаль Cross(b-a, c-a) должна смотреть вверх.
                Assert.Greater(Vector3.Cross(b - a, c - a).y, 0f);
            }
        }

        [Test]
        public void Build_ArrowsEverySpacing()
        {
            // Путь 10 м, стрелки через 3 м начиная с 1.5 м: на 1.5, 4.5, 7.5 — три стрелки.
            var points = new List<Vector3> { Vector3.zero, new Vector3(0, 0, 10) };
            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            GuideRibbon.Build(points, 0.12f, 3f, vertices, triangles);

            int ribbonTriangles = 2;
            Assert.AreEqual(ribbonTriangles + 3, triangles.Count / 3);
        }
    }
}
