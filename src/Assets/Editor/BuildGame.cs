using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>Builds the Windows application. Used by the menu and by Play.ps1.</summary>
public static class BuildGame
{
    const string Output = "Build/AIDevMeSimulator.exe";

    [MenuItem("AIDevMe Simulator/Build Windows application")]
    public static void Windows()
    {
        var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = new[] { "Assets/Scenes/Main.unity" },
            locationPathName = Output,
            target = BuildTarget.StandaloneWindows64,
        });
        bool succeeded = report.summary.result == BuildResult.Succeeded;
        Debug.Log($"Build {report.summary.result}: {Output}");
        if (Application.isBatchMode) EditorApplication.Exit(succeeded ? 0 : 1);
    }
}
