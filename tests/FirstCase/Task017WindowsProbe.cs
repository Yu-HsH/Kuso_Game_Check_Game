using System;
using System.Collections;
using System.IO;
using System.Reflection;
using MangGameQA.Platformer;
using MangGameQA.Story;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed partial class Task017WindowsProbe : MonoBehaviour
{
    private const BindingFlags PrivateInstance = BindingFlags.Instance | BindingFlags.NonPublic;
    private const string M1Path = "Assets/Scenes/M1Platformer.unity";
    private string proofDirectory;
    private float deadline;
    private bool relaunch;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-task017-proof");
        if (index < 0)
            return;

        bool relaunch = Array.IndexOf(args, "-task022-relaunch") >= 0;
        var probe = new GameObject("First Case Integration Probe").AddComponent<Task017WindowsProbe>();
        probe.proofDirectory = args[index + 1];
        probe.relaunch = relaunch;
        DontDestroyOnLoad(probe.gameObject);
    }

    private IEnumerator Start()
    {
        Application.runInBackground = true;
        Directory.CreateDirectory(proofDirectory);
        deadline = Time.realtimeSinceStartup + 90f;
        Require(Application.companyName == "MangGameQA.Validation" && Application.productName == "FirstCaseProbe",
            "Validation must use a dedicated save and preferences directory.");
        if (relaunch)
        {
            yield return CheckRelaunch();
            Application.Quit(0);
            yield break;
        }

        yield return CheckTitleAndSave();
        yield return CheckCase("NONE", 1280, 720, "이번에는 제출할 사진이 없습니다.", 4);
        yield return CheckCase("WRONG", 1920, 1080, "이 장면이 수상해서 제출했습니다.", 4);
        yield return CheckCase("SUCCESS", 1280, 720, "부활한 뒤 움직임이 달라졌습니다. 사진을 확인해 주세요.", 6);
        Debug.Log("[TASK-017] PASS all first-case branches");
        Application.Quit(0);
    }

    private void Update()
    {
        Require(Time.realtimeSinceStartup < deadline, "Integration playthrough timed out.");
    }

    private IEnumerator CheckCase(string outcome, int width, int height, string firstReaction, int reactionCount)
    {
        yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
        yield return new WaitUntil(() => GameObject.Find("Title New Game") != null);
        yield return null;
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
        yield return new WaitUntil(() => Screen.width == width && Screen.height == height);
        Click("Title New Game");
        Click("Title Confirm New");
        ExpectDialogue("왔구나! 우리 회사의 마지막 희망!");
        if (outcome == "NONE")
            yield return Screenshot("01-arrival-720.png");
        AdvanceDialogue(7);

        Require(GameObject.Find("Second Assignment") != null, "The second assignment is absent.");
        Require(GameObject.Find("Second Assignment").GetComponentInChildren<Button>() == null,
            "The second assignment has an active button.");
        Click("Open First Assignment");
        ExpectDialogue("쯧쯧. 자네가 새 QA인가? 요즘 것들은 게임 하나도 설명이 필요하지.");
        Require(GameObject.Find("Briefing Checklist") != null, "The briefing checklist is hidden.");
        if (outcome == "WRONG")
            yield return Screenshot("02-briefing-1080.png");
        AdvanceDialogue(7);

        yield return new WaitUntil(() => SceneManager.GetActiveScene().path == M1Path);
        var player = FindFirstObjectByType<M1Platformer>();
        Require(player != null, "The original M1 controller did not load.");
        Require(FindObjectsByType<Camera>(FindObjectsSortMode.None).Length == 1, "Workshop camera leaked into M1.");
        Require(EventSystem.current == null, "Workshop mouse input remained enabled in M1.");
        var run = (M1Run)GetField(player, "run");
        var album = (M1EvidenceAlbum)GetField(player, "album");
        Require(run.Lives == 3 && run.SpeedMultiplier == 1 && album.Photos.Count == 0,
            "A new story inspection retained previous state.");
        if (outcome == "NONE")
            yield return CheckM1LifeTransitions(player, run, album);
        else
            InvokePlayer(player, "StartRun");

        if (outcome != "NONE")
        {
            // Drive the original simulation, then run the same end-of-frame capture used by C.
            player.enabled = false;
            var view = (M1StageView)GetField(player, "view");
            if (outcome == "SUCCESS")
                ReachFirstRespawn(run, view);

            for (int i = 0; i < 20; i++)
            {
                run.Step(1, false);
                view.UpdateActors(run, 1, false);
                view.Follow(run, M1Run.StepSeconds);
            }

            var capture = typeof(M1Platformer).GetMethod("Capture", PrivateInstance);
            yield return (IEnumerator)capture.Invoke(player, null);
            player.enabled = true;
            Require(album.Photos.Count == 1, "The actual capture did not produce a photo.");
            var moment = album.Photos[0].Evidence;
            Require(moment.SpeedMultiplier == (outcome == "SUCCESS" ? 3 : 1), "Photo metadata has the wrong speed.");
            Require(moment.HorizontalSpeed > 0f, "The photo did not record movement.");
        }

        player.ApplyHudAction(M1Hud.Action.OpenReview);
        if (outcome == "NONE")
        {
            player.ApplyHudAction(M1Hud.Action.Unconfirmed);
        }
        else
        {
            album.ToggleSelection(0);
            int attempt = run.Attempt;
            player.ApplyHudAction(M1Hud.Action.Resume);
            Require(SceneManager.GetActiveScene().path == M1Path && run.Attempt == attempt &&
                album.Photos.Count == 1 && album.SelectedCount == 0,
                "Additional inspection ended the case or lost the photo.");
            player.ApplyHudAction(M1Hud.Action.OpenReview);
            album.ToggleSelection(0);
            player.ApplyHudAction(M1Hud.Action.Submit);
        }

        yield return new WaitUntil(() => GameObject.Find("Continue Dialogue") != null);
        Require(!SceneManager.GetSceneByPath(M1Path).isLoaded && FindFirstObjectByType<M1Platformer>() == null,
            "Returning from the inspection did not unload M1.");
        ExpectDialogue(firstReaction);
        yield return Screenshot($"03-{outcome.ToLowerInvariant()}-{height}.png");
        AdvanceDialogue(reactionCount);

        Require(GameObject.Find("First Assignment Status")?.GetComponent<TMP_Text>().text == "검수 완료",
            "The first assignment is missing its completion state.");
        Require(GameObject.Find("Open First Assignment") == null, "The completed case can start twice.");
        Require(GameObject.Find("Second Assignment") != null, "The workshop has no next assignment preview.");
        Require(new WorkshopSave(Application.persistentDataPath).Read(out var progress) == WorkshopSaveStatus.Ready &&
            progress.checkpoint == WorkshopCheckpoint.Finished && progress.outcome.ToUpperInvariant() == outcome,
            "The completed checkpoint did not record the result.");
        if (outcome == "SUCCESS")
            yield return Screenshot("04-return-720.png");
        Debug.Log($"[TASK-017] PASS {outcome} {Screen.width}x{Screen.height}");
    }

    private static void ReachFirstRespawn(M1Run run, M1StageView view)
    {
        for (int i = 0; i < 800 && run.Phase == RunPhase.Playing; i++)
        {
            bool jump = run.Grounded && run.X >= 22.58f && run.X < 23f;
            run.Step(1, jump);
        }

        Require(run.Phase == RunPhase.Respawning, "Could not reach a real enemy contact.");
        for (int i = 0; i < 31 && run.Phase == RunPhase.Respawning; i++)
            run.Step(0, false);
        Require(run.SpeedMultiplier == 3 && run.Lives == 2, "The first respawn did not activate acceleration.");
        view.UpdateActors(run, 0, true);
    }

    private static void AdvanceDialogue(int count)
    {
        for (int i = 0; i < count; i++)
        {
            Canvas.ForceUpdateCanvases();
            var text = GameObject.Find("Dialogue Text")?.GetComponent<TMP_Text>();
            Require(text != null, "Premature end of dialogue.");
            text.ForceMeshUpdate();
            Require(!text.isTextOverflowing, "Overflowing line: " + text.text);
            Click("Continue Dialogue");
        }

        Require(GameObject.Find("Continue Dialogue") == null, "The approved final line did not advance.");
    }

    private static void ExpectDialogue(string expected)
    {
        var text = GameObject.Find("Dialogue Text")?.GetComponent<TMP_Text>();
        Require(text?.text == expected, "Unexpected line: " + text?.text);
        Require(GameObject.Find("Assignments") == null, "The desk is covering a dialogue screen.");
    }

    private static void Click(string name)
    {
        Canvas.ForceUpdateCanvases();
        var button = GameObject.Find(name)?.GetComponent<Button>();
        Require(button != null && button.IsInteractable() && EventSystem.current != null, "Unavailable button: " + name);
        var corners = new Vector3[4];
        ((RectTransform)button.transform).GetWorldCorners(corners);
        foreach (Vector3 corner in corners)
        {
            var point = RectTransformUtility.WorldToScreenPoint(null, corner);
            Require(point.x >= -1f && point.y >= -1f && point.x <= Screen.width + 1 && point.y <= Screen.height + 1,
                "Off-screen button: " + name);
        }
        var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(button.gameObject, click, ExecuteEvents.pointerClickHandler);
    }

    private IEnumerator Screenshot(string name)
    {
        string path = Path.Combine(proofDirectory, name);
        float timeout = Time.realtimeSinceStartup + 2f;
        while (Time.realtimeSinceStartup < timeout)
        {
            yield return new WaitForEndOfFrame();
            var frame = ScreenCapture.CaptureScreenshotAsTexture();
            if (frame != null)
            {
                try
                {
                    if (frame.GetPixel(20, 20).maxColorComponent > 0.05f)
                    {
                        File.WriteAllBytes(path, frame.EncodeToPNG());
                        yield break;
                    }
                }
                finally
                {
                    Destroy(frame);
                }
            }
            yield return new WaitForSecondsRealtime(0.1f);
        }
        Require(false, "The validation screenshot is blank.");
    }

    private static object GetField(M1Platformer player, string name)
        => typeof(M1Platformer).GetField(name, PrivateInstance).GetValue(player);

    private static void Require(bool condition, string message)
    {
        if (condition)
            return;
        Debug.LogError("[TASK-017] FAIL " + message);
        Application.Quit(1);
        throw new InvalidOperationException(message);
    }
}
