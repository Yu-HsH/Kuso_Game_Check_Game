using System;
using System.Collections.Generic;
using System.IO;
using MangGameQA.Platformer;
using MangGameQA.Story;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class VnBuild
{
    internal const string ScenePath = FirstCaseController.VnScenePath;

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
        var settings = new SerializedObject(controller);
        var dialogue = settings.FindProperty("dialogue").objectReferenceValue as TextAsset;
        if (dialogue == null || dialogue.name != "M2-STORY-040-v1.6")
            throw new InvalidOperationException("The approved VN dialogue asset is missing.");
        var captureArt = settings.FindProperty("captureArt");
        foreach (string field in new[] { "whiteFlash", "shutterCorners", "sparkleAtlas", "toast" })
        {
            if (captureArt.FindPropertyRelative(field).objectReferenceValue == null)
                throw new InvalidOperationException("VN capture feedback art is missing: " + field);
        }
        if (settings.FindProperty("captureFont").objectReferenceValue == null)
            throw new InvalidOperationException("VN capture feedback font is missing.");

        var view = new SerializedObject(controller.GetComponent<VnView>());
        foreach (string field in new[]
        {
            "campus", "titleLogo", "pocketCamera", "trashPhoto",
            "blossomPhoto", "photoTag", "photoFlash", "acceptCg", "declineCg",
            "dialoguePaper", "chapterCard", "nameplate", "primaryButton", "secondaryButton", "font"
        })
        {
            if (view.FindProperty(field).objectReferenceValue == null)
                throw new InvalidOperationException("VN asset is missing: " + field);
        }
        var portraits = new HashSet<Sprite>();
        foreach (string field in new[]
        {
            "normalPortrait", "brightSmilePortrait", "surprisedPortrait", "awkwardPortrait", "shyPortrait",
            "rememberedPortrait"
        })
        {
            var sprite = view.FindProperty(field).objectReferenceValue as Sprite;
            if (sprite == null || sprite.rect.size != new Vector2(887, 887) ||
                sprite.texture.filterMode != FilterMode.Bilinear || !portraits.Add(sprite) ||
                !AssetDatabase.GetAssetPath(sprite).StartsWith("Assets/Art/ComputingClubVn/Expressions/",
                    StringComparison.Ordinal))
                throw new InvalidOperationException("Oriyu expression is missing, misaligned, or outside the new set: " + field);
        }
        Debug.Log("[Expression FX] Six 887×887 Oriyu sprites verified.");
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
