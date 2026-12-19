using UnityEngine;
using UnityEngine.UI;

namespace MyTestDip.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class TabletSurface : MaskableGraphic
    {
        public float Radius { get; set; }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Rect rect = GetPixelAdjustedRect();
            float radius = Mathf.Min(Radius, Mathf.Min(rect.width, rect.height) * 0.5f);
            Vector2[] corners =
            {
                new Vector2(rect.xMax - radius, rect.yMax - radius),
                new Vector2(rect.xMin + radius, rect.yMax - radius),
                new Vector2(rect.xMin + radius, rect.yMin + radius),
                new Vector2(rect.xMax - radius, rect.yMin + radius)
            };

            mesh.AddVert(rect.center, color, Vector2.zero);
            const int segments = 8;
            for (int corner = 0; corner < corners.Length; corner++)
            {
                for (int step = 0; step <= segments; step++)
                {
                    float angle = (corner * 90f + step * 90f / segments) * Mathf.Deg2Rad;
                    Vector2 point = corners[corner] + radius * new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(point, color, Vector2.zero);
                }
            }

            int perimeter = corners.Length * (segments + 1);
            for (int i = 0; i < perimeter; i++)
                mesh.AddTriangle(0, (i + 1) % perimeter + 1, i + 1);
        }
    }
}
