#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace SmokeYourHeartOut.Editor
{
    public static class BuildWindows
    {
        [MenuItem("Smoke Your Heart Out/Build Windows (Steam)")]
        public static void Build()
        {
            string folder=Path.GetFullPath(Path.Combine(Application.dataPath,"../Builds/Windows"));Directory.CreateDirectory(folder);
            var options=new BuildPlayerOptions{scenes=new[]{"Assets/Scenes/Main.unity"},locationPathName=Path.Combine(folder,"SmokeYourHeartOut.exe"),target=BuildTarget.StandaloneWindows64,options=BuildOptions.CompressWithLz4HC};
            BuildReport report=BuildPipeline.BuildPlayer(options);
            if(report.summary.result==BuildResult.Succeeded)Debug.Log($"Windows build ready: {options.locationPathName} ({report.summary.totalSize} bytes)");
            else throw new BuildFailedException($"Build failed: {report.summary.result}");
        }
    }
}
#endif
