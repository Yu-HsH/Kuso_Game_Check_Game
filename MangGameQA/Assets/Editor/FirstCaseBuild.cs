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
        if (script == null || script.name != "STORY-023-v2.4" || view == null || view.GetComponent<Canvas>() == null)
            throw new InvalidOperationException("Approved v2.4 script or workshop Canvas prefab is missing.");
        if (view.TitleArtwork == null || view.TitleButtonArtwork == null)
            throw new InvalidOperationException("The delivered title artwork or its button sprite is missing.");

        var story = JsonUtility.FromJson<FirstCaseStory>(script.text);
        VerifyDialogue(story.arrival, 7, 2);
        VerifyDialogue(story.briefing, 7, 2);
        VerifyDialogue(story.success, 6, 1);
        VerifyDialogue(story.none, 4, 1);
        VerifyDialogue(story.wrong, 4, 1);

        string[] spoilers = { "부활", "적·구덩이", "죽어보", "가속", "잔상", "x3", "x5", "×3", "×5" };
        string[] briefing = story.arrival.Concat(story.briefing)
            .SelectMany(line => new[] { line.text, line.thought ?? "" })
            .Append(FirstCaseView.InspectionGuide).ToArray();
        if (briefing.Any(line => spoilers.Any(word => line.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)))
            throw new InvalidOperationException("Pre-inspection copy contains an acceleration clue.");
        Debug.Log("[TASK-026] Workshop, approved title and M1 opening art, 28 dialogue lines, seven thoughts and M1 album verified.");
    }

    private static void VerifyDialogue(FirstCaseStory.Line[] lines, int lineCount, int thoughtCount)
    {
        if (lines == null || lines.Length != lineCount ||
            lines.Any(line => line == null || string.IsNullOrWhiteSpace(line.text) ||
                line.speaker is not ("QA" or "A" or "대표")) ||
            lines.Count(line => !string.IsNullOrEmpty(line.thought)) != thoughtCount ||
            lines.Any(line => !string.IsNullOrEmpty(line.thought) &&
                (!line.thought.StartsWith("(", StringComparison.Ordinal) ||
                 !line.thought.EndsWith(")", StringComparison.Ordinal))))
            throw new InvalidOperationException("A first-case dialogue or its approved thought is missing or malformed.");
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
        Debug.Log($"[TASK-026] Windows first case build succeeded: {path}");
    }
}
