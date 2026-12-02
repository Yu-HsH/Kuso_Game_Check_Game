using System;
using System.IO;
using MangGameQA.Platformer;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.SceneManagement;
using UnityEngine;

internal static class M1Build
{
    private const string ScenePath = "Assets/Scenes/M1Platformer.unity";

    public static void VerifyScene()
    {
        var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        var platformer = UnityEngine.Object.FindFirstObjectByType<M1Platformer>();
        if (!scene.IsValid() || platformer == null)
            throw new InvalidOperationException("M1 scene controller or interface font is missing.");
        var platformerAssets = new SerializedObject(platformer);
        if (platformerAssets.FindProperty("interfaceFont").objectReferenceValue == null)
            throw new InvalidOperationException("M1 interface font is missing.");
        foreach (string property in new[] { "albumPrimaryButton", "albumSecondaryButton" })
        {
            if (platformerAssets.FindProperty(property).objectReferenceValue == null)
                throw new InvalidOperationException("Shared album asset is missing: " + property);
        }

        var opening = platformer.GetComponent<M1Opening>();
        if (opening == null)
            throw new InvalidOperationException("M1 opening component is missing.");
        var openingAssets = new SerializedObject(opening);
        foreach (string property in new[] { "artwork", "font", "startNormal", "startHover", "startPressed", "startDisabled" })
        {
            if (openingAssets.FindProperty(property).objectReferenceValue == null)
                throw new InvalidOperationException("M1 opening asset is missing: " + property);
        }

        int sprites = Resources.LoadAll<Sprite>("M1Art").Length;
        if (sprites != 19)
            throw new InvalidOperationException($"Expected 19 M1 sprites, loaded {sprites}.");

        foreach (string path in new[] { "captureArt.whiteFlash", "captureArt.toast" })
            if (platformerAssets.FindProperty(path).objectReferenceValue == null)
                throw new InvalidOperationException("M1 capture art is missing: " + path);

        foreach (string path in new[]
        {
            "captureArt.shutterCorners", "captureArt.sparkleAtlas", "effectsArt.deathStar", "effectsArt.puffAtlas",
            "effectsArt.speedLines"
        })
        {
            var art = platformerAssets.FindProperty(path).objectReferenceValue;
            var texture = art is Sprite sprite ? sprite.texture : art as Texture2D;
            if (texture == null || texture.filterMode != FilterMode.Point)
                throw new InvalidOperationException("M1 pixel FX must use Point filtering: " + path);
        }
        Debug.Log("[Capture FX] M1 feedback and Point-filtered gameplay art verified.");

        Debug.Log($"[M1] Scene and font verified. Imported {sprites} sprites.");
    }

    [MenuItem("MangGameQA/Play M1")]
    public static void Play()
    {
        VerifyScene();
        EditorApplication.EnterPlaymode();
    }



    private const string PlayProofRequested = "MangGameQA.M1PlayProof";

    public static void PlayWithProof()
    {
        SessionState.SetBool(PlayProofRequested, true);
        Play();
    }

    [InitializeOnLoadMethod]
    private static void ListenForProofRequest()
    {
        EditorApplication.playModeStateChanged += state =>
        {
            if (state != PlayModeStateChange.EnteredPlayMode || !SessionState.GetBool(PlayProofRequested, false))
                return;

            SessionState.SetBool(PlayProofRequested, false);
            double captureAt = EditorApplication.timeSinceStartup + 2.0;
            EditorApplication.update += CapturePlayFrame;

            void CapturePlayFrame()
            {
                if (EditorApplication.timeSinceStartup < captureAt)
                    return;

                EditorApplication.update -= CapturePlayFrame;
                if (!EditorApplication.isPlaying)
                    return;

                string path = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Logs", "task015-play-frame.png");
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                ScreenCapture.CaptureScreenshot(path);
                Debug.Log("[M1] Requested a rendered Play frame in Logs/task015-play-frame.png.");
            }
        };
    }

    public static void VerifyAlbum()
    {
        VerifyScene();
        using var album = new M1EvidenceAlbum();
        var run = new M1Run(true);
        run.Step(1, false);
        var moment = new M1EvidenceAlbum.Moment(run);
        for (int i = 0; i < M1EvidenceAlbum.Capacity; i++)
        {
            if (!album.TryAdd(new Texture2D(2, 2), moment))
                throw new InvalidOperationException("Album unexpectedly rejected a valid picture.");
        }

        var extra = new Texture2D(2, 2);
        bool accepted = album.TryAdd(extra, moment);
        if (!accepted)
            UnityEngine.Object.DestroyImmediate(extra);
        album.ToggleSelection(0);
        album.ToggleSelection(1);
        album.ToggleSelection(2);
        var selected = album.Submit();
        if (accepted || selected.Length != 2 || selected[0].Attempt != run.Attempt ||
            selected[0].CaptureTick != 1 || selected[0].RespawnTick != -1 ||
            Mathf.Abs(selected[0].HorizontalSpeed - M1Run.BaseSpeed) > 0.01f)
            throw new InvalidOperationException("Album did not preserve limits or its movement evidence.");

        album.Delete(0);
        if (album.SelectedCount != 1 || !album.TryAdd(new Texture2D(2, 2), moment))
            throw new InvalidOperationException("Album did not free a slot after deletion.");
        album.ClearSelection();
        if (album.SelectedCount != 0 || album.Submit().Length != 0)
            throw new InvalidOperationException("Album did not clear selection for continued inspection.");
        Debug.Log("[M1] Album capacity, selection, deletion, and event metadata verified.");
    }

    public static void BuildWindows()
    {
        VerifyScene();
        string output = Path.Combine(Path.GetDirectoryName(Application.dataPath), "Builds", "M1", "MangGameQA.exe");
        Directory.CreateDirectory(Path.GetDirectoryName(output));
        var report = BuildPipeline.BuildPlayer(new[] { ScenePath }, output,
            BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new InvalidOperationException($"Windows build failed: {report.summary.result}");

        Debug.Log($"[M1] Windows build succeeded: {output}");
    }
}
