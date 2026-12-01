using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

internal static class Task017ProbeBuild
{
    public static void Build()
    {
        string output = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "FirstCaseProbe", "MangGameQA.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        string company = PlayerSettings.companyName;
        string product = PlayerSettings.productName;
        try
        {
            PlayerSettings.companyName = "MangGameQA.Validation";
            PlayerSettings.productName = "FirstCaseProbe";
            var report = BuildPipeline.BuildPlayer(
                new[] { FirstCaseBuild.WorkshopPath, FirstCaseBuild.M1Path }, output,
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
