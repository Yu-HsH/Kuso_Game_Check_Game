using System;
using System.IO;
using MangGameQA.Platformer;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class VnBuild
{
    internal const string ScenePath = "Assets/Scenes/ComputingClubVn.unity";

    [MenuItem("MangGameQA/Play Computing Club VN")]
    public static void Play()
    {
        Verify();
        EditorApplication.EnterPlaymode();
    }

    public static void Verify()
    {
        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var controller = UnityEngine.Object.FindFirstObjectByType<VnController>();
        if (controller == null || controller.GetComponent<VnView>() == null)
            throw new InvalidOperationException("VN controller or view is missing.");
        var dialogue = new SerializedObject(controller).FindProperty("dialogue").objectReferenceValue as TextAsset;
        if (dialogue == null || dialogue.name != "M2-STORY-023-028")
            throw new InvalidOperationException("The approved VN dialogue asset is missing.");

        var view = new SerializedObject(controller.GetComponent<VnView>());
        foreach (string field in new[]
        {
            "campus", "normalPortrait", "rememberedPortrait", "acceptCg", "declineCg",
            "dialoguePaper", "chapterCard", "primaryButton", "secondaryButton", "font"
        })
        {
            if (view.FindProperty(field).objectReferenceValue == null)
                throw new InvalidOperationException("VN asset is missing: " + field);
        }
        Debug.Log("[TASK-027] Standalone VN scene, story and art bindings verified.");
    }

    public static void BuildWindows()
    {
        Verify();
        string directory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "ComputingClubVn");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "ComputingClubVn.exe");
        var build = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (build.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Standalone VN Windows build failed: {build.summary.result}");
        Debug.Log($"[TASK-027] Windows x64 build succeeded: {path}");
    }
}
