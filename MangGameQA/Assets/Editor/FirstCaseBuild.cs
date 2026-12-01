using System;
using System.IO;
using System.Linq;
using MangGameQA.Story;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class FirstCaseBuild
{
    internal const string WorkshopPath = "Assets/Scenes/WorkshopFirstCase.unity";
    internal const string M1Path = "Assets/Scenes/M1Platformer.unity";

    [MenuItem("MangGameQA/Play First Case")]
    public static void Play()
    {
        EditorSceneManager.OpenScene(WorkshopPath, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    public static void VerifyScenes()
    {
        var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (!enabled.SequenceEqual(new[] { WorkshopPath, M1Path }))
            throw new InvalidOperationException("The workshop must start the build and M1 must remain enabled.");

        M1Build.VerifyAlbum();
        EditorSceneManager.OpenScene(WorkshopPath, OpenSceneMode.Single);
        var controller = UnityEngine.Object.FindFirstObjectByType<FirstCaseController>();
        if (controller == null)
            throw new InvalidOperationException("First case controller is missing.");
        var settings = new SerializedObject(controller);
        var script = settings.FindProperty("dialogue").objectReferenceValue as TextAsset;
        var view = settings.FindProperty("workshopPrefab").objectReferenceValue as FirstCaseView;
        if (script == null || view == null || view.GetComponent<Canvas>() == null)
            throw new InvalidOperationException("First case script or Canvas prefab is missing.");

        var story = JsonUtility.FromJson<FirstCaseStory>(script.text);
        if (story.arrival.Length != 7 || story.briefing.Length != 7 || story.success.Length != 6 ||
            story.none.Length != 4 || story.wrong.Length != 4)
            throw new InvalidOperationException("The first case does not contain all approved lines.");
        Debug.Log("[TASK-017] Workshop scene, Canvas prefab, 28 STORY-019 lines and M1 album verified.");
    }

    public static void BuildWindows()
    {
        VerifyScenes();
        string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "FirstCase");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "MangGameQA.exe");
        var report = BuildPipeline.BuildPlayer(new[] { WorkshopPath, M1Path }, path,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"First case Windows build failed: {report.summary.result}");
        Debug.Log($"[TASK-017] Windows first case build succeeded: {path}");
    }
}
