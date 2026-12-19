using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
namespace StationLab3
{
    public static class StationCourseBuild
    {
        [MenuItem("Tools/Практические/Собрать проверочную версию")]
        public static void Build()
        {
            const string root = "Assets/_Project/Practicals/";
            var scenes = new[]{root+"PR3/StationLive.unity",root+"PR3/StationBaked.unity",
                "Assets/_Project/Scenes/Levels/Sector1_Main.unity",root+"PR4/Pathfinding.unity",root+"PR5/MemoryLab.unity"};
            string dir = Path.Combine(Path.GetTempPath(),"MyTestDip-course-rework");
            Directory.CreateDirectory(dir);
            var report = Optimization.PR5.MemoryLabBuild.BuildWithFixtures(new BuildPlayerOptions {scenes=scenes,
                target=BuildTarget.StandaloneWindows64,locationPathName=Path.Combine(dir,"Station.exe"),
                options=BuildOptions.Development});
            File.WriteAllText(Path.Combine(dir,"result.txt"),report.summary.result.ToString());
            if(report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        }
    }
}
