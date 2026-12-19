using System;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Optimization.PR5
{
    public static class VerifyMemoryLab
    {
        public static void Check()
        {
            const string root = "Assets/_Project/Practicals/PR5";
            var scene = EditorSceneManager.OpenScene(root + "/MemoryLab.unity");
            if (!scene.IsValid() || scene.GetRootGameObjects().Count(go => go.GetComponent<MemoryLab>() != null) != 1)
                throw new InvalidOperationException("MemoryLab scene or component missing.");
            foreach (string folder in new[] {"Raw", "Packed"})
            {
                for (int i = 0; i < 4; i++)
                {
                    var path = $"{root}/Fixtures/PR5/{folder}/PR5_zone{i}.jpg";
                    var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                    var settings = importer.GetPlatformTextureSettings("Standalone");
                    var expected = folder == "Raw" ? TextureImporterFormat.RGBA32 : TextureImporterFormat.DXT1;
                    if (!settings.overridden || settings.format != expected ||
                        importer.isReadable || importer.mipmapEnabled)
                        throw new InvalidOperationException("Unexpected settings for " + path);
                }
            }
            Debug.Log("PR5_VERIFIED: scene, component and 8 texture import profiles.");
        }
    }
}

