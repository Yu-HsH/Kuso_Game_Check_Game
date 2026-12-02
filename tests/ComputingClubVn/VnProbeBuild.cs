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
        string company = PlayerSettings.companyName;
        string product = PlayerSettings.productName;
        try
        {
            PlayerSettings.companyName = "MangGameQA.Validation";
            PlayerSettings.productName = "FirstLoveVnProbe";
            var build = BuildPipeline.BuildPlayer(new[] { VnBuild.ScenePath }, Path.Combine(directory, "ComputingClubVn.exe"),
                BuildTarget.StandaloneWindows64, BuildOptions.None);
            if (build.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("VN probe build failed.");
        }
        finally
        {
            PlayerSettings.companyName = company;
            PlayerSettings.productName = product;
        }
    }

    public static void Play() => VnBuild.Play();

    [InitializeOnLoadMethod]
    private static void WatchEditor()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-task034-editor-probe") < 0)
            return;
        Application.logMessageReceived += (message, _, _) =>
        {
            if (message == "[TASK-034] PASS Unity Editor Play standalone VN flow")
                EditorApplication.delayCall += () => EditorApplication.Exit(0);
            else if (message.StartsWith("[TASK-034] FAIL", StringComparison.Ordinal))
                EditorApplication.delayCall += () => EditorApplication.Exit(1);
        };
    }
}
