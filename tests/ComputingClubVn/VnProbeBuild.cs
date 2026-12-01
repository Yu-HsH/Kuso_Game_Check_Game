using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class VnProbeBuild
{
    public static void Build()
    {
        string directory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "ComputingClubVnProbe");
        Directory.CreateDirectory(directory);
        var build = BuildPipeline.BuildPlayer(new[] { VnBuild.ScenePath }, Path.Combine(directory, "ComputingClubVn.exe"),
            BuildTarget.StandaloneWindows64, BuildOptions.Development);
        if (build.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException("VN probe build failed.");
    }

    public static void Play() => VnBuild.Play();

    [InitializeOnLoadMethod]
    private static void WatchEditor()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-task027-editor-probe") < 0)
            return;
        Application.logMessageReceived += (message, _, _) =>
        {
            if (message == "[TASK-027] PASS Unity Editor Play full standalone VN matrix")
                EditorApplication.delayCall += () => EditorApplication.Exit(0);
            else if (message.StartsWith("[TASK-027] FAIL", StringComparison.Ordinal))
                EditorApplication.delayCall += () => EditorApplication.Exit(1);
        };
    }
}
