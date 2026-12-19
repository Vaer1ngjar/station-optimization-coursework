using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MyTestDip.Editor
{
    // Стены и полы уровня — растянутые кубы. На обычном кубе текстура растягивается вместе с ним,
    // поэтому плитка на стене 20 м выглядит в 20 раз шире, чем на стене 1 м.
    // Инструмент делает каждому выбранному кубу свою сетку, где текстурные координаты (UV)
    // считаются в метрах мира. Размер плитки потом задаётся полем Tiling в материале.
    public static class WorldUvBoxTool
    {
        [MenuItem("MyTestDip/Развёртка в метрах для выбранных кубов")]
        private static void BakeSelected()
        {
            var renderers = new List<MeshFilter>();
            foreach (GameObject go in Selection.gameObjects)
            {
                renderers.AddRange(go.GetComponentsInChildren<MeshFilter>(true));
            }

            int count = 0;
            foreach (MeshFilter filter in renderers)
            {
                if (Bake(filter))
                {
                    count++;
                }
            }

            AssetDatabase.SaveAssets();
            Debug.Log($"Развёртка в метрах: обработано кубов — {count}");
        }

        // Возвращает true, если объект — куб и ему сделана новая сетка.
        public static bool Bake(MeshFilter filter)
        {
            if (!IsBox(filter.sharedMesh))
            {
                return false;
            }

            Mesh mesh = BuildBox(filter.transform);
            mesh.name = "WorldUv_" + filter.gameObject.name;
            SaveIntoContainer(filter.gameObject.scene, mesh);
            Undo.RecordObject(filter, "Развёртка в метрах");
            filter.sharedMesh = mesh;
            return true;
        }

        // Обрабатываем встроенный куб Unity и сетки, которые уже сделал этот инструмент.
        private static bool IsBox(Mesh mesh)
        {
            return mesh != null && (mesh.name == "Cube" || mesh.name.StartsWith("WorldUv_"));
        }

        // Куб 1x1x1, как встроенный, но UV каждой грани — мировые координаты в метрах.
        private static Mesh BuildBox(Transform transform)
        {
            var vertices = new List<Vector3>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            AddFace(transform, Vector3.right, Vector3.forward, Vector3.up, vertices, uvs, triangles);
            AddFace(transform, Vector3.left, Vector3.back, Vector3.up, vertices, uvs, triangles);
            AddFace(transform, Vector3.up, Vector3.right, Vector3.forward, vertices, uvs, triangles);
            AddFace(transform, Vector3.down, Vector3.right, Vector3.back, vertices, uvs, triangles);
            AddFace(transform, Vector3.forward, Vector3.left, Vector3.up, vertices, uvs, triangles);
            AddFace(transform, Vector3.back, Vector3.right, Vector3.up, vertices, uvs, triangles);

            var mesh = new Mesh();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateTangents(); // нужно для карт нормалей
            mesh.RecalculateBounds();
            return mesh;
        }

        // Одна грань куба: normal — куда смотрит грань, right и up — её стороны (в локальных координатах).
        private static void AddFace(Transform transform, Vector3 normal, Vector3 right, Vector3 up,
            List<Vector3> vertices, List<Vector2> uvs, List<int> triangles)
        {
            int start = vertices.Count;
            Vector3 center = normal * 0.5f;
            Vector3[] corners =
            {
                center - right * 0.5f - up * 0.5f,
                center + right * 0.5f - up * 0.5f,
                center + right * 0.5f + up * 0.5f,
                center - right * 0.5f + up * 0.5f
            };

            // Направления сторон грани в мире: по ним выбираем, какие мировые оси брать для UV.
            Vector3 worldRight = transform.TransformDirection(right).normalized;
            Vector3 worldUp = transform.TransformDirection(up).normalized;

            foreach (Vector3 corner in corners)
            {
                Vector3 world = transform.TransformPoint(corner);
                vertices.Add(corner);
                uvs.Add(new Vector2(Vector3.Dot(world, worldRight), Vector3.Dot(world, worldUp)));
            }

            triangles.Add(start);
            triangles.Add(start + 2);
            triangles.Add(start + 1);
            triangles.Add(start);
            triangles.Add(start + 3);
            triangles.Add(start + 2);
        }

        // Все сетки сцены лежат в одном файле рядом с ней: <Сцена>/WorldUvMeshes.asset.
        private static void SaveIntoContainer(Scene scene, Mesh mesh)
        {
            string folder = scene.path.Substring(0, scene.path.Length - ".unity".Length);
            if (!AssetDatabase.IsValidFolder(folder))
            {
                string parent = System.IO.Path.GetDirectoryName(folder).Replace('\\', '/');
                AssetDatabase.CreateFolder(parent, System.IO.Path.GetFileName(folder));
            }

            string path = folder + "/WorldUvMeshes.asset";
            // Главный объект файла — пустая сетка: обычный тип Unity, который работает и в сборке игры.
            var container = AssetDatabase.LoadMainAssetAtPath(path);
            if (container == null)
            {
                container = new Mesh { name = "WorldUvMeshes" };
                AssetDatabase.CreateAsset(container, path);
            }

            // Старую сетку с тем же именем убираем, чтобы файл не рос при повторном запуске.
            foreach (Object old in AssetDatabase.LoadAllAssetsAtPath(path))
            {
                if (old is Mesh && old.name == mesh.name)
                {
                    Object.DestroyImmediate(old, true);
                }
            }

            AssetDatabase.AddObjectToAsset(mesh, container);
        }
    }
}
