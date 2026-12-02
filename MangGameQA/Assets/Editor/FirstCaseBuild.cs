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
    internal const string M1Path = FirstCaseController.M1ScenePath;
    internal static readonly string[] ScenePaths = { WorkshopPath, M1Path, VnBuild.ScenePath };

    [MenuItem("MangGameQA/Play First Case")]
    public static void Play()
    {
        EditorSceneManager.OpenScene(WorkshopPath, OpenSceneMode.Single);
        EditorApplication.EnterPlaymode();
    }

    public static void VerifyScenes()
    {
        var enabled = EditorBuildSettings.scenes.Where(scene => scene.enabled).Select(scene => scene.path).ToArray();
        if (!enabled.SequenceEqual(ScenePaths))
            throw new InvalidOperationException("The build must start in the workshop and include M1 and the VN.");

        M1Build.VerifyAlbum();
        VnBuild.Verify();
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
        var portraits = new SerializedObject(view);
        var developerB = portraits.FindProperty("developerBPortrait").objectReferenceValue as Texture2D;
        if (developerB == null || new[] { "chief", "inspector", "developer" }
                .Any(field => portraits.FindProperty(field).objectReferenceValue == developerB))
            throw new InvalidOperationException("Developer B needs a dedicated workshop portrait.");
        Debug.Log($"[TASK-036] Developer B portrait: {AssetDatabase.GetAssetPath(developerB)} ({developerB.width}x{developerB.height}).");

        var story = JsonUtility.FromJson<FirstCaseStory>(script.text);
        VerifyDialogue(story.arrival, 7, 2);
        VerifyDialogue(story.briefing, 7, 2);
        VerifyDialogue(story.success, 6, 1);
        VerifyDialogue(story.none, 4, 1);
        VerifyDialogue(story.wrong, 4, 1);
        if (story.second == null)
            throw new InvalidOperationException("The approved second assignment dialogue is missing.");
        VerifyDialogue(story.second.briefing, 8, 1);
        VerifyDialogue(story.second.success, 7, 1);
        VerifyDialogue(story.second.none, 4, 1);
        VerifyDialogue(story.second.wrong, 4, 1);

        string[] spoilers = { "부활", "적·구덩이", "죽어보", "가속", "잔상", "x3", "x5", "×3", "×5" };
        string[] briefing = story.arrival.Concat(story.briefing)
            .SelectMany(line => new[] { line.text, line.thought ?? "" })
            .Append(FirstCaseView.InspectionGuide).ToArray();
        if (briefing.Any(line => spoilers.Any(word => line.IndexOf(word, StringComparison.OrdinalIgnoreCase) >= 0)))
            throw new InvalidOperationException("Pre-inspection copy contains an acceleration clue.");
        Debug.Log("[TASK-028] Workshop, both inspection scenes, and the approved v2.4 company dialogue verified.");
    }

    private static void VerifyDialogue(FirstCaseStory.Line[] lines, int lineCount, int thoughtCount)
    {
        if (lines == null || lines.Length != lineCount ||
            lines.Any(line => line == null || string.IsNullOrWhiteSpace(line.text) ||
                line.speaker is not ("QA" or "A" or "B" or "대표")) ||
            lines.Count(line => !string.IsNullOrEmpty(line.thought)) != thoughtCount ||
            lines.Any(line => !string.IsNullOrEmpty(line.thought) &&
                (!line.thought.StartsWith("(", StringComparison.Ordinal) ||
                 !line.thought.EndsWith(")", StringComparison.Ordinal))))
            throw new InvalidOperationException("A workshop line or its approved thought is missing or malformed.");
    }

    public static void BuildWindows()
    {
        VerifyScenes();
        string folder = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "FirstCase");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, "MangGameQA.exe");
        var report = BuildPipeline.BuildPlayer(ScenePaths, path,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Workshop Windows build failed: {report.summary.result}");
        Debug.Log($"[TASK-028] Windows x64 workshop build succeeded: {path}");
    }
}
