using System;
using System.IO;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace StationLab3
{
    public static class StationBuilder
    {
        const string Root = "Assets/_Project/Practicals/PR3";
        static Material steel, floor, stripe;
        static readonly StaticEditorFlags Solid = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic | StaticEditorFlags.OccluderStatic;

        static Material MaterialAsset(string name, Color color)
        {
            string path = Root + "/" + name + ".mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat != null) return mat;
            mat = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            mat.color = color;
            AssetDatabase.CreateAsset(mat,path);
            return mat;
        }

        static GameObject Box(Transform parent, string name, Vector3 pos, Vector3 size, Material mat)
        {
            var obj = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(obj.GetComponent<Collider>());
            obj.name = name;
            obj.transform.SetParent(parent,false);
            obj.transform.localPosition = pos;
            obj.transform.localScale = size;
            obj.GetComponent<MeshRenderer>().sharedMaterial = mat;
            GameObjectUtility.SetStaticEditorFlags(obj,Solid);
            return obj;
        }

        static void Rack(GameObject prefab, Vector3 pos, bool reverse)
        {
            var group = new GameObject("Server rack").AddComponent<LODGroup>();
            group.transform.position = pos;
            group.transform.rotation = Quaternion.Euler(0,reverse ? 180 : 0,0);
            var levels = new LOD[3];
            for(int i=0;i<3;i++)
            {
                var rack = UnityEngine.Object.Instantiate(prefab,group.transform);
                rack.name = "LOD" + i;
                var prefabLod = rack.GetComponent<LODGroup>();
                if (prefabLod != null) UnityEngine.Object.DestroyImmediate(prefabLod);
                var renderers = new List<Renderer>();
                foreach (var renderer in rack.GetComponentsInChildren<MeshRenderer>())
                {
                    bool keep = i==0 || renderer.name=="Body" || (i==1 && renderer.name=="StatusStrip");
                    if (keep)
                    {
                        renderers.Add(renderer);
                        GameObjectUtility.SetStaticEditorFlags(renderer.gameObject,StaticEditorFlags.ContributeGI | StaticEditorFlags.OccludeeStatic);
                    }
                    else UnityEngine.Object.DestroyImmediate(renderer.gameObject);
                }
                levels[i] = new LOD(new[]{.44f,.23f,.008f}[i],renderers.ToArray());
            }
            group.SetLODs(levels);
            group.RecalculateBounds();
        }

        public static void Generate()
        {
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            steel = MaterialAsset("Wall",new Color(.38f,.46f,.49f));
            floor = MaterialAsset("Floor",new Color(.32f,.34f,.34f));
            stripe = MaterialAsset("SafetyYellow",new Color(.95f,.61f,.12f));
            var architecture = new GameObject("Station structure");
            var t=architecture.transform;
            Box(t,"Deck",new Vector3(0,-.1f,9),new Vector3(14,.2f,30),floor);
            Box(t,"End wall",new Vector3(0,2,24),new Vector3(14,4,.25f),steel);
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Project/Prefabs/Furniture/Furn_ServerRack.prefab");
            foreach(int side in new[]{-1,1})
            {
                Box(t,"Wall",new Vector3(side*7,2,9),new Vector3(.3f,4,30),steel);
                Box(t,"Safety line",new Vector3(side*1.35f,.004f,9),new Vector3(.08f,.008f,29.8f),stripe);
                for(int row=0;row<20;row++)
                {
                    float z=-2+row*1.25f;
                    Rack(prefab,new Vector3(side*2.35f,0,z),side>0);
                    Rack(prefab,new Vector3(side*5.7f,0,z),side>0);
                    Box(t,"Deck joint",new Vector3(side*3.5f,.007f,z),new Vector3(6.9f,.01f,.025f),steel);
                }
                for(int i=0;i<4;i++) Box(t,"Bulkhead",new Vector3(side*5.25f,1.9f,2+6*i),new Vector3(3.2f,3.8f,.3f),steel);
            }
            var camera=new GameObject("Survey camera").AddComponent<Camera>();
            camera.tag="MainCamera";
            camera.transform.SetPositionAndRotation(new Vector3(-.6f,1.6f,-3.9f),Quaternion.Euler(3,8,0));
            camera.fieldOfView=65;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.13f,.19f,.22f);
            RenderSettings.ambientMode=AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(.35f,.38f,.4f);
            var trial=camera.gameObject.AddComponent<StationTrial>();
            trial.survey=camera;
            trial.architecture=architecture;
            trial.lamps=new Light[5];
            for(int i=0;i<5;i++)
            {
                var lamp=new GameObject("Station light "+i).AddComponent<Light>();
                lamp.type=i==0 ? LightType.Directional : LightType.Spot;
                lamp.transform.SetPositionAndRotation(new Vector3(0,4,i*6-7),Quaternion.Euler(i==0 ? 48 : 68,i==0 ? -31 : 0,0));
                lamp.color=i%2==0 ? new Color(.83f,.93f,1) : new Color(1,.82f,.62f);
                lamp.range=13; lamp.spotAngle=105;
                lamp.intensity=i==0 ? 1.15f : 13f;
                lamp.shadows=LightShadows.Hard;
                trial.lamps[i]=lamp;
            }
            EditorSceneManager.SaveScene(camera.gameObject.scene,Root+"/StationLive.unity");
            StaticOcclusionCulling.Compute();
            EditorSceneManager.SaveOpenScenes();
            EditorSceneManager.SaveScene(camera.gameObject.scene,Root+"/StationBaked.unity");
            var settings=new LightingSettings();
            settings.bakedGI=true; settings.realtimeGI=false;
            settings.lightmapper=LightingSettings.Lightmapper.ProgressiveCPU;
            settings.lightmapResolution=5; settings.lightmapMaxSize=512;
            settings.directSampleCount=16; settings.indirectSampleCount=16; settings.environmentSampleCount=16;
            string settingsPath=Root+"/Station.lighting";
            if(AssetDatabase.LoadAssetAtPath<LightingSettings>(settingsPath)==null) AssetDatabase.CreateAsset(settings,settingsPath);
            Lightmapping.lightingSettings=AssetDatabase.LoadAssetAtPath<LightingSettings>(settingsPath);
            foreach(var lamp in trial.lamps) lamp.lightmapBakeType=LightmapBakeType.Baked;
            EditorSceneManager.MarkSceneDirty(camera.gameObject.scene);
            EditorSceneManager.SaveOpenScenes();
            if(!Lightmapping.Bake() || LightmapSettings.lightmaps.Length==0) throw new Exception("Lightmap bake failed");
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();
            Build();
        }

        public static void Build()
        {
            string path=Environment.GetEnvironmentVariable("PR3_PLAYER");
            var result=BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes=new[]{Root+"/StationLive.unity",Root+"/StationBaked.unity"}, locationPathName=path,
                target=BuildTarget.StandaloneWindows64, options=BuildOptions.Development });
            if(result.summary.result!=BuildResult.Succeeded) throw new Exception(result.summary.result.ToString());
        }
    }
}