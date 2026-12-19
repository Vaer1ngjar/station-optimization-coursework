using System.IO;
using UnityEditor;
using UnityEngine;

namespace MyTestDip.Editor
{
    // Материалы для набора Quaternius Modular Sci-Fi MegaKit под URP.
    // Unity при импорте FBX подбирает текстуры к материалам неточно, поэтому делаем свои материалы
    // с теми же именами, что внутри моделей, и подменяем ими встроенные (remap).
    // Запускать один раз после скачивания набора: меню MyTestDip → MegaKit: материалы URP.
    public static class MegaKitMaterialTool
    {
        private const string KitRoot = "Assets/ThirdParty/Quaternius/SciFiMegaKit";
        private const string TexRoot = KitRoot + "/Textures";
        private const string MatRoot = "Assets/_Project/Art/Materials/SciFi";

        [MenuItem("MyTestDip/MegaKit: материалы URP")]
        public static void Build()
        {
            if (!AssetDatabase.IsValidFolder(MatRoot))
            {
                AssetDatabase.CreateFolder("Assets/_Project/Art/Materials", "SciFi");
            }

            // Карты ORM переводим в формат URP (см. ConvertOrm).
            Texture2D ms1 = ConvertOrm("T_Trim_01_ORM");
            Texture2D ms2 = ConvertOrm("T_Trim_02_ORM");
            Texture2D ms3 = ConvertOrm("T_Trim_03_ORM");
            Texture2D msPad = ConvertOrm("T_PaddedWall_ORM");

            Texture2D n1 = Normal("T_Trim_01_Normal");
            Texture2D n2 = Normal("T_Trim_02_Normal");
            Texture2D n3 = Normal("T_Trim_03_Normal");
            Texture2D nPad = Normal("T_PaddedWall_Normal");

            Color glow = new Color(0.6f, 0.85f, 1f) * 2.5f; // холодный свет полосок на панелях

            // Трим-листы: одна большая текстура на много моделей.
            Lit("MI_Trim_01", Tex("T_Trim_01_BaseColor"), n1, ms1, Tex("T_Trim_01_Emissive"), glow, Color.white);
            Lit("MI_Trim_01_Floor", Tex("T_Trim_01_BaseColor"), n1, ms1, null, Color.black, Color.white);
            Lit("MI_Trim_01_Stairs", Tex("T_Trim_01_BaseColor"), n1, ms1, null, Color.black, Color.white);
            Lit("MI_Trim_02", Tex("T_Trim_02_BaseColor"), n2, ms2, null, Color.black, Color.white);
            Lit("MI_Trim_02_Floor", Tex("T_Trim_02_BaseColor"), n2, ms2, null, Color.black, Color.white);
            Lit("MI_Trim_02_Rails", Tex("T_Trim_02_BaseColor"), n2, ms2, null, Color.black, Color.white);
            Lit("MI_Trim_02_Variation", Tex("T_Trim_02_BaseColor_Blue"), n2, ms2, null, Color.black, Color.white);
            Lit("MI_Trim_03", Tex("T_Trim_03_BaseColor"), n3, ms3, null, Color.black, Color.white);
            Lit("MI_Trim_03_Dark", Tex("T_Trim_03_BaseColor"), n3, ms3, null, Color.black, new Color(0.3f, 0.3f, 0.32f));
            Lit("MI_Trim_03_Cables", Tex("T_Trim_03_Cables"), n3, ms3, null, Color.black, Color.white);
            Lit("MI_Trim_03_Cables_Blue", Tex("T_Trim_03_Cables"), n3, ms3, null, Color.black, new Color(0.45f, 0.6f, 1f));
            Lit("MI_PaddedWall", Tex("T_PaddedWall_BaseColor"), nPad, msPad, Tex("T_PaddingWall_Emissive"), glow, Color.white);

            // Наклейки (разметка, надписи): белые фигуры на прозрачном фоне, обрезаем по альфе.
            Decal("M_Decal_White", Color.white);
            Decal("MI_Decal_Grey", new Color(0.5f, 0.5f, 0.5f));
            Decal("MI_Decal_Red", new Color(0.8f, 0.1f, 0.08f));
            Decal("MI_Decal_Line", new Color(0.9f, 0.75f, 0.1f));
            Decal("M_Decal_Screen", new Color(0.2f, 0.9f, 1f), new Color(0.2f, 0.9f, 1f) * 1.5f);

            // Простые материалы без текстур.
            Lit("M_Black", null, null, null, null, Color.black, new Color(0.02f, 0.02f, 0.02f));
            Lit("M_Light", null, null, null, null, new Color(1f, 0.95f, 0.85f) * 4f, Color.white);
            Lit("M_LightFade_Red", null, null, null, null, new Color(1f, 0.1f, 0.05f) * 3f, new Color(1f, 0.2f, 0.1f));
            Glass("M_Glass");

            AssetDatabase.SaveAssets();
            int remapped = RemapModels(KitRoot);
            Debug.Log($"MegaKit: материалы готовы, моделей перенастроено — {remapped}");
        }


        // Набор Quaternius Sci-Fi Essentials Kit: трим-листы у него те же, что у MegaKit (файлы совпадают),
        // поэтому материалы MI_Trim_* общие; свои нужны только предметам, роботам и оружию.
        private const string EssentialsRoot = "Assets/ThirdParty/Quaternius/SciFiEssentials";

        [MenuItem("MyTestDip/Sci-Fi Essentials: материалы URP")]
        public static void BuildEssentials()
        {
            string tex = EssentialsRoot + "/Textures";
            string[] sheets = { "Props_Batch1", "Props_Batch2", "Props_Crates", "Enemies", "Enemies_Large", "Guns_Batch1", "Guns_Batch2" };
            foreach (string sheet in sheets)
            {
                Texture2D emissive = Tex("T_" + sheet + "_Emissive", tex);
                Lit("MI_" + sheet, Tex("T_" + sheet + "_BaseColor", tex), Normal("T_" + sheet + "_Normal", tex),
                    ConvertOrm("T_" + sheet + "_ORM", tex), emissive, emissive != null ? Color.white * 2f : Color.black, Color.white);
            }

            AssetDatabase.SaveAssets();
            int remapped = RemapModels(EssentialsRoot);
            Debug.Log($"Sci-Fi Essentials: материалы готовы, моделей перенастроено — {remapped}");
        }

        // ORM: R — затенение (AO), G — шероховатость, B — металличность.
        // URP Lit ждёт: карта металла — R металличность, A гладкость (= 1 - шероховатость);
        // карта затенения читает канал G. Делаем одну текстуру, подходящую для обеих ролей.
        private static Texture2D ConvertOrm(string ormName, string texRoot = TexRoot)
        {
            string outPath = texRoot + "/Converted/" + ormName.Replace("_ORM", "_MetalSmoothAO") + ".png";
            if (!File.Exists(outPath))
            {
                Directory.CreateDirectory(texRoot + "/Converted");
                var source = new Texture2D(2, 2);
                source.LoadImage(File.ReadAllBytes(texRoot + "/" + ormName + ".png"));
                Color32[] pixels = source.GetPixels32();
                for (int i = 0; i < pixels.Length; i++)
                {
                    Color32 p = pixels[i];
                    pixels[i] = new Color32(p.b, p.r, 0, (byte)(255 - p.g));
                }

                var result = new Texture2D(source.width, source.height, TextureFormat.RGBA32, false);
                result.SetPixels32(pixels);
                File.WriteAllBytes(outPath, result.EncodeToPNG());
                Object.DestroyImmediate(source);
                Object.DestroyImmediate(result);
                AssetDatabase.ImportAsset(outPath);
            }

            var importer = (TextureImporter)AssetImporter.GetAtPath(outPath);
            if (importer.sRGBTexture)
            {
                importer.sRGBTexture = false; // это данные, а не цвет
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(outPath);
        }

        private static Texture2D Tex(string name, string texRoot = TexRoot)
        {
            return AssetDatabase.LoadAssetAtPath<Texture2D>(texRoot + "/" + name + ".png");
        }

        private static Texture2D Normal(string name, string texRoot = TexRoot)
        {
            string path = texRoot + "/" + name + ".png";
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            if (importer.textureType != TextureImporterType.NormalMap)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }

        private static Material GetOrCreate(string name)
        {
            string path = MatRoot + "/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            return material;
        }

        private static void Lit(string name, Texture2D baseMap, Texture2D normal, Texture2D metalSmoothAo,
            Texture2D emissionMap, Color emission, Color tint)
        {
            Material m = GetOrCreate(name);
            m.SetTexture("_BaseMap", baseMap);
            m.SetColor("_BaseColor", tint);
            m.SetTexture("_BumpMap", normal);
            SetKeyword(m, "_NORMALMAP", normal != null);

            m.SetTexture("_MetallicGlossMap", metalSmoothAo);
            m.SetTexture("_OcclusionMap", metalSmoothAo);
            SetKeyword(m, "_METALLICSPECGLOSSMAP", metalSmoothAo != null);
            SetKeyword(m, "_OCCLUSIONMAP", metalSmoothAo != null);
            m.SetFloat("_Metallic", metalSmoothAo != null ? 1f : 0f);
            m.SetFloat("_Smoothness", metalSmoothAo != null ? 1f : 0.4f);

            bool glows = emission.maxColorComponent > 0f;
            m.SetTexture("_EmissionMap", emissionMap);
            m.SetColor("_EmissionColor", emission);
            SetKeyword(m, "_EMISSION", glows);
            m.globalIlluminationFlags = glows ? MaterialGlobalIlluminationFlags.RealtimeEmissive : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
            EditorUtility.SetDirty(m);
        }

        private static void Decal(string name, Color tint, Color emission = default)
        {
            Lit(name, Tex("T_Decals"), null, null, emission.maxColorComponent > 0f ? Tex("T_Decals") : null, emission, tint);
            Material m = GetOrCreate(name);
            m.SetFloat("_AlphaClip", 1f);
            m.SetFloat("_Cutoff", 0.5f);
            SetKeyword(m, "_ALPHATEST_ON", true);
            EditorUtility.SetDirty(m);
        }

        private static void Glass(string name)
        {
            Material m = GetOrCreate(name);
            m.SetColor("_BaseColor", new Color(0.15f, 0.25f, 0.3f, 0.35f));
            m.SetFloat("_Smoothness", 0.95f);
            m.SetFloat("_Surface", 1f); // прозрачный
            m.SetFloat("_Blend", 0f);
            m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
            m.SetFloat("_DstBlend", (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            m.SetFloat("_ZWrite", 0f);
            SetKeyword(m, "_SURFACE_TYPE_TRANSPARENT", true);
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            m.SetOverrideTag("RenderType", "Transparent");
            EditorUtility.SetDirty(m);
        }

        private static void SetKeyword(Material m, string keyword, bool on)
        {
            if (on)
            {
                m.EnableKeyword(keyword);
            }
            else
            {
                m.DisableKeyword(keyword);
            }
        }

        // Во всех моделях набора заменяем встроенные материалы нашими (по имени).
        private static int RemapModels(string kitRoot)
        {
            int count = 0;
            foreach (string guid in AssetDatabase.FindAssets("t:Model", new[] { kitRoot + "/FBX" }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var importer = (ModelImporter)AssetImporter.GetAtPath(path);
                bool changed = false;
                foreach (Object embedded in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (!(embedded is Material))
                    {
                        continue;
                    }

                    var ours = AssetDatabase.LoadAssetAtPath<Material>(MatRoot + "/" + embedded.name + ".mat");
                    if (ours != null)
                    {
                        importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embedded.name), ours);
                        changed = true;
                    }
                }

                if (changed)
                {
                    importer.SaveAndReimport();
                    count++;
                }
            }

            return count;
        }
    }
}
