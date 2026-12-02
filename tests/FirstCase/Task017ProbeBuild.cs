using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class Task017ProbeBuild
{
    public static void PlayInEditor()
    {
        PlayerSettings.companyName = "MangGameQA.Validation";
        PlayerSettings.productName = "FirstCaseEditorProbe";
        FirstCaseBuild.Play();
    }

    [InitializeOnLoadMethod]
    private static void WaitForEditorProbe()
    {
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-task018-editor-probe") < 0)
            return;

        Application.logMessageReceived += (message, _, _) =>
        {
            if (message.StartsWith("[TASK-028] PASS Editor Play", StringComparison.Ordinal))
                EditorApplication.delayCall += () => EditorApplication.Exit(0);
            else if (message.StartsWith("[TASK-026] FAIL", StringComparison.Ordinal))
                EditorApplication.delayCall += () => EditorApplication.Exit(1);
        };
    }

    public static void Build()
    {
        FirstCaseBuild.VerifyScenes();
        string output = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "FirstCaseProbe", "MangGameQA.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string company = PlayerSettings.companyName;
        string product = PlayerSettings.productName;
        try
        {
            PlayerSettings.companyName = "MangGameQA.Validation";
            PlayerSettings.productName = "FirstCaseProbe";
            var report = BuildPipeline.BuildPlayer(
                FirstCaseBuild.ScenePaths, output,
                BuildTarget.StandaloneWindows64, BuildOptions.Development);
            if (report.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException("Unable to build the first-case integration probe.");
        }
        finally
        {
            PlayerSettings.companyName = company;
            PlayerSettings.productName = product;
        }
        Debug.Log("[TASK-017] Windows integration probe built.");
    }
}
