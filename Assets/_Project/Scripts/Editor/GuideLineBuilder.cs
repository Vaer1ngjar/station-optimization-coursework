using System.Collections.Generic;
using System.IO;
using MyTestDip.Level;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;

namespace MyTestDip.Editor
{
    // Строит меши линий разметки (GuideLine) в открытой сцене.
    // Путь между точками ищется по NavMesh, поэтому линия сама обходит стены и укрытия и идёт по пандусам.
    // Потом каждая точка опускается лучом на пол, и по ним строится полоса со стрелками (GuideRibbon).
    public static class GuideLineBuilder
    {
        private const float Step = 0.4f;        // шаг точек вдоль пути, м
        private const float FloorOffset = 0.03f; // насколько полоса выше пола, чтобы не мерцала

        [MenuItem("MyTestDip/Линии на полу: перестроить")]
        public static void RebuildAll()
        {
            // В Play Mode изменения сцены пропадут при выходе, а меши-ассеты останутся — получится рассинхрон.
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Линии на полу: выйди из Play Mode и запусти команду снова");
                return;
            }
            var lines = Object.FindObjectsByType<GuideLine>();
            foreach (var line in lines) Rebuild(line);
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log("Линии на полу перестроены: " + lines.Length);
        }

        public static void Rebuild(GuideLine line)
        {
            List<Vector3> path = FindPath(line);
            if (path.Count < 2)
            {
                Debug.LogWarning("Линия " + line.name + ": путь не найден, проверь точки и NavMesh", line);
                return;
            }

            List<Vector3> points = GuideRibbon.Resample(path, Step);
            for (int i = 0; i < points.Count; i++) points[i] = DropToFloor(points[i]);

            var vertices = new List<Vector3>();
            var triangles = new List<int>();
            GuideRibbon.Build(points, line.Width, line.ArrowSpacing, vertices, triangles);

            // Меш строим в координатах объекта линии.
            for (int i = 0; i < vertices.Count; i++) vertices[i] = line.transform.InverseTransformPoint(vertices[i]);

            Mesh mesh = LoadOrCreateMesh(line);
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            EditorUtility.SetDirty(mesh);
            AssetDatabase.SaveAssets();

            var filter = line.GetComponent<MeshFilter>();
            if (filter == null) filter = line.gameObject.AddComponent<MeshFilter>();
            var renderer = line.GetComponent<MeshRenderer>();
            if (renderer == null) renderer = line.gameObject.AddComponent<MeshRenderer>();
            filter.sharedMesh = mesh;
            renderer.sharedMaterial = line.Material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
        }

        // Склеивает пути по NavMesh между соседними точками.
        private static List<Vector3> FindPath(GuideLine line)
        {
            var result = new List<Vector3>();
            if (line.Points == null) return result;
            var navPath = new NavMeshPath();
            for (int i = 1; i < line.Points.Length; i++)
            {
                if (line.Points[i - 1] == null || line.Points[i] == null) continue;
                if (!NavMesh.SamplePosition(line.Points[i - 1].position, out NavMeshHit from, 1.5f, NavMesh.AllAreas)) continue;
                if (!NavMesh.SamplePosition(line.Points[i].position, out NavMeshHit to, 1.5f, NavMesh.AllAreas)) continue;
                if (!NavMesh.CalculatePath(from.position, to.position, NavMesh.AllAreas, navPath) || navPath.status != NavMeshPathStatus.PathComplete)
                {
                    Debug.LogWarning("Линия " + line.name + ": нет пути между точками " + (i - 1) + " и " + i, line);
                    continue;
                }
                foreach (Vector3 corner in navPath.corners)
                {
                    if (result.Count == 0 || Vector3.Distance(result[result.Count - 1], corner) > 0.01f) result.Add(corner);
                }
            }
            return result;
        }

        // Опускает точку лучом на ближайший пол под ней (игрок и охранники не считаются).
        private static Vector3 DropToFloor(Vector3 point)
        {
            Vector3 from = point + Vector3.up * 1f;
            RaycastHit[] hits = Physics.RaycastAll(from, Vector3.down, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            float best = float.MaxValue;
            Vector3 result = point + Vector3.up * FloorOffset;
            foreach (var hit in hits)
            {
                if (hit.collider.GetComponentInParent<CharacterController>() != null) continue;
                if (hit.collider.GetComponentInParent<NavMeshAgent>() != null) continue;
                if (hit.distance < best)
                {
                    best = hit.distance;
                    result = hit.point + Vector3.up * FloorOffset;
                }
            }
            return result;
        }

        // Меш хранится ассетом рядом со сценой: <папка сцены>/<имя сцены>/GuideLine_<имя>.asset.
        private static Mesh LoadOrCreateMesh(GuideLine line)
        {
            string scenePath = line.gameObject.scene.path;
            string folder = Path.Combine(Path.GetDirectoryName(scenePath), Path.GetFileNameWithoutExtension(scenePath)).Replace('\\', '/');
            if (!AssetDatabase.IsValidFolder(folder))
            {
                AssetDatabase.CreateFolder(Path.GetDirectoryName(folder).Replace('\\', '/'), Path.GetFileName(folder));
            }
            string meshPath = folder + "/GuideLine_" + line.name + ".asset";
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            if (mesh == null)
            {
                mesh = new Mesh { name = "GuideLine_" + line.name };
                AssetDatabase.CreateAsset(mesh, meshPath);
            }
            return mesh;
        }
    }
}
