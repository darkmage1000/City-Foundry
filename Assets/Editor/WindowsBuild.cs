using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace CityFoundry.Editor
{
    public static class WindowsBuild
    {
        public const string ScenePath = "Assets/Scenes/Coast.unity";

        [MenuItem("City Foundry/Build Windows playtest")]
        public static void Build()
        {
            string path = Environment.GetEnvironmentVariable("CITY_FOUNDRY_BUILD_PATH");
            if (string.IsNullOrWhiteSpace(path)) path = "Builds/Windows/City Foundry.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            BuildReport report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new BuildFailedException($"Windows build ended with {report.summary.result}");
            Debug.Log($"City Foundry Windows build succeeded: {Path.GetFullPath(path)}");
        }
    }
}
