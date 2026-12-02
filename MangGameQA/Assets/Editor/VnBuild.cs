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

    [MenuItem("MangGameQA/Play First Love VN")]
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
        if (dialogue == null || dialogue.name != "M2-STORY-040-v1.6")
            throw new InvalidOperationException("The approved VN dialogue asset is missing.");

        var view = new SerializedObject(controller.GetComponent<VnView>());
        foreach (string field in new[]
        {
            "campus", "titleLogo", "normalPortrait", "rememberedPortrait", "pocketCamera", "trashPhoto",
            "blossomPhoto", "photoTag", "photoFlash", "acceptCg", "declineCg",
            "dialoguePaper", "chapterCard", "nameplate", "primaryButton", "secondaryButton", "font"
        })
        {
            if (view.FindProperty(field).objectReferenceValue == null)
                throw new InvalidOperationException("VN asset is missing: " + field);
        }
        var normal = (Texture2D)view.FindProperty("normalPortrait").objectReferenceValue;
        var remembered = (Texture2D)view.FindProperty("rememberedPortrait").objectReferenceValue;
        if (normal == remembered || normal.width != 887 || normal.height != 887 ||
            remembered.width != normal.width || remembered.height != normal.height)
            throw new InvalidOperationException("Oriyu's normal and memory portraits must share the 887×887 frame.");
        Debug.Log("[TASK-034] Standalone VN scene, STORY-040 and delivered art bindings verified.");
    }

    public static void BuildWindows()
    {
        Verify();
        string directory = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "FirstLoveVn");
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "FirstLoveVn.exe");
        var build = BuildPipeline.BuildPlayer(new[] { ScenePath }, path, BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (build.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Standalone VN Windows build failed: {build.summary.result}");
        Debug.Log($"[TASK-034] Windows x64 build succeeded: {path}");
    }
}
