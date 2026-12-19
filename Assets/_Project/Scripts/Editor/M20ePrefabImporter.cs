using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MyTestDip.Editor
{
    public static class M20ePrefabImporter
    {
        private const string AssetDirectory = "ThirdParty/FabianEspinosa/M20E";
        private const string Folder = "Assets/" + AssetDirectory;
        public const string PrefabPath = Folder + "/M20E.prefab";
        private static readonly string[] Parts = { "Body", "Top", "Magazine" };

        [MenuItem("MyTestDip/Импортировать M20-E")]
        public static void Import()
        {
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
                throw new InvalidOperationException("Для M20-E требуется шейдер Universal Render Pipeline/Lit.");

            Mesh mesh = ImportMesh();
            var materials = new Material[Parts.Length];
            for (int i = 0; i < Parts.Length; i++)
                materials[i] = ImportMaterial(Parts[i], shader);

            var root = new GameObject("M20E", typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                root.GetComponent<MeshFilter>().sharedMesh = mesh;
                root.GetComponent<MeshRenderer>().sharedMaterials = materials;
                GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
                if (prefab == null)
                    throw new InvalidOperationException($"Не удалось сохранить {PrefabPath}.");

                AssetDatabase.SaveAssets();
                Selection.activeObject = prefab;
                Debug.Log($"Префаб M20-E сохранён. Размеры в метрах (X, Y, Z): {mesh.bounds.size.ToString("F4")}.", prefab);
            }
            finally
            {
                UnityEngine.Object.DestroyImmediate(root);
            }
        }

        private static Mesh ImportMesh()
        {
            string objPath = Path.Combine(Application.dataPath, AssetDirectory, "M20E.obj");
            var vertices = new List<Vector3>();
            var normals = new List<Vector3>();
            var uv = new List<Vector2>();
            var triangles = new List<int>[Parts.Length];
            for (int i = 0; i < Parts.Length; i++)
                triangles[i] = new List<int>();
            int part = -1;

            // Читаем формат конвертера напрямую, чтобы импорт OBJ не менял оси и масштаб.
            foreach (string line in File.ReadLines(objPath))
            {
                string[] fields = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (fields.Length == 0)
                    continue;

                switch (fields[0])
                {
                    case "g":
                        part = Array.IndexOf(Parts, fields[1]);
                        if (part < 0)
                            throw new FormatException($"Неизвестная часть M20-E: {fields[1]}.");
                        break;
                    case "v":
                        vertices.Add(ReadVector(fields));
                        break;
                    case "vn":
                        normals.Add(ReadVector(fields));
                        break;
                    case "vt":
                        uv.Add(new Vector2(ReadFloat(fields[1]), ReadFloat(fields[2])));
                        break;
                    case "f":
                        if (part < 0 || fields.Length != 4)
                            throw new FormatException("Ожидался треугольник внутри группы M20-E.");
                        // При зеркальном переходе из OBJ в Unity меняем порядок обхода.
                        triangles[part].Add(ReadIndex(fields[1]));
                        triangles[part].Add(ReadIndex(fields[3]));
                        triangles[part].Add(ReadIndex(fields[2]));
                        break;
                }
            }

            if (vertices.Count == 0 || vertices.Count != normals.Count || vertices.Count != uv.Count ||
                Array.Exists(triangles, indices => indices.Count == 0))
                throw new FormatException("M20E.obj должен содержать три части, нормали и UV для каждой вершины.");

            string meshPath = Folder + "/M20E_Mesh.asset";
            Mesh mesh = AssetDatabase.LoadAssetAtPath<Mesh>(meshPath);
            bool isNew = mesh == null;
            if (isNew)
                mesh = new Mesh { name = "M20E_Mesh" };
            else
                mesh.Clear();

            mesh.indexFormat = vertices.Count > ushort.MaxValue ? IndexFormat.UInt32 : IndexFormat.UInt16;
            mesh.SetVertices(vertices);
            mesh.SetNormals(normals);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = Parts.Length;
            for (int i = 0; i < Parts.Length; i++)
                mesh.SetTriangles(triangles[i], i, false);
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();

            if (isNew)
                AssetDatabase.CreateAsset(mesh, meshPath);
            else
                EditorUtility.SetDirty(mesh);
            return mesh;
        }

        private static float ReadFloat(string field) => float.Parse(field, CultureInfo.InvariantCulture);

        private static Vector3 ReadVector(string[] fields) =>
            new Vector3(-ReadFloat(fields[1]), ReadFloat(fields[2]), ReadFloat(fields[3]));

        private static int ReadIndex(string field)
        {
            // GLB-конвертер пишет один общий индекс для позиции, UV и нормали.
            string[] indices = field.Split('/');
            if (indices.Length != 3 || indices[0] != indices[1] || indices[0] != indices[2])
                throw new FormatException($"Ожидался единый индекс позиции, UV и нормали: {field}.");
            return int.Parse(indices[0], CultureInfo.InvariantCulture) - 1;
        }

        private static Material ImportMaterial(string part, Shader shader)
        {
            string baseExtension = part == "Top" ? ".png" : ".jpg";
            Texture2D baseMap = ImportTexture(part + "_BaseColor" + baseExtension, TextureImporterType.Default, true);
            Texture2D emission = ImportTexture(part + "_Emission.jpg", TextureImporterType.Default, true);
            Texture2D normal = ImportTexture(part + "_Normal.png", TextureImporterType.NormalMap, false);
            Texture2D packed = ImportTexture(part + "_MetallicSmoothness.png", TextureImporterType.Default, false, true);

            string materialPath = Folder + "/" + part + ".mat";
            Material material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            bool isNew = material == null;
            if (isNew)
                material = new Material(shader);
            material.shader = shader;
            material.SetFloat("_WorkflowMode", 1f);
            material.SetColor("_BaseColor", Color.white);
            material.SetTexture("_BaseMap", baseMap);
            material.SetFloat("_Metallic", 1f);
            material.SetTexture("_MetallicGlossMap", packed);
            material.SetFloat("_Smoothness", 1f);
            material.SetFloat("_SmoothnessTextureChannel", 0f);
            material.SetTexture("_BumpMap", normal);
            material.SetFloat("_BumpScale", 1f);
            material.SetTexture("_EmissionMap", emission);
            material.SetColor("_EmissionColor", Color.white);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            material.SetFloat("_Cull", (float)CullMode.Off);
            material.doubleSidedGI = true;
            material.EnableKeyword("_METALLICSPECGLOSSMAP");
            material.EnableKeyword("_NORMALMAP");
            material.EnableKeyword("_EMISSION");

            if (isNew)
                AssetDatabase.CreateAsset(material, materialPath);
            else
                EditorUtility.SetDirty(material);
            return material;
        }

        private static Texture2D ImportTexture(string filename, TextureImporterType type, bool srgb, bool useAlpha = false)
        {
            string path = Folder + "/Textures/" + filename;
            if (AssetImporter.GetAtPath(path) is not TextureImporter importer)
                throw new FileNotFoundException("Сначала выполни Tools/import_m20e.py.", path);

            importer.textureType = type;
            importer.sRGBTexture = srgb;
            importer.alphaSource = useAlpha ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
            importer.alphaIsTransparency = false;
            importer.convertToNormalmap = false;
            importer.flipGreenChannel = false;
            importer.mipmapEnabled = true;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Trilinear;
            importer.textureCompression = TextureImporterCompression.CompressedHQ;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
