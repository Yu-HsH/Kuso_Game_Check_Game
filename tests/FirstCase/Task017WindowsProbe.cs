using System;
using System.Collections;
using System.IO;
using System.Linq;
using System.Reflection;
using MangGameQA;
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
    private bool editorProbe;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-task017-proof");
        bool editorProbe = Application.isEditor && Array.IndexOf(args, "-task018-editor-probe") >= 0;
        if (index < 0 && !editorProbe)
            return;

        bool relaunch = Array.IndexOf(args, "-task022-relaunch") >= 0;
        var probe = new GameObject("First Case Integration Probe").AddComponent<Task017WindowsProbe>();
        probe.proofDirectory = index < 0 ? null : args[index + 1];
        probe.relaunch = relaunch;
        probe.editorProbe = editorProbe;
        DontDestroyOnLoad(probe.gameObject);
    }

    private IEnumerator Start()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 210f;
        if (editorProbe)
        {
            yield return CheckEditorPlay();
            yield break;
        }

        Directory.CreateDirectory(proofDirectory);
        Require(Application.companyName == "MangGameQA.Validation" && Application.productName == "FirstCaseProbe",
            "Validation must use a dedicated save and preferences directory.");
        if (relaunch)
        {
            yield return CheckRelaunch();
            Application.Quit(0);
            yield break;
        }

        bool swapResolutions = Array.IndexOf(Environment.GetCommandLineArgs(), "-task036-swap-resolutions") >= 0;
        var firstSize = swapResolutions ? new Vector2Int(1920, 1080) : new Vector2Int(1280, 720);
        var secondSize = swapResolutions ? new Vector2Int(1280, 720) : new Vector2Int(1920, 1080);
        yield return CheckTitleAndSave();
        yield return CheckCase("NONE", firstSize.x, firstSize.y, "음… 이번엔 찍어둔 게 없네요.", 4,
            "(뭔가 좀 걸리긴 하는데… 찍어둔 것도 없으니.)");
        yield return CheckCase("WRONG", secondSize.x, secondSize.y, "어? 이거 이상한 것 같아서 찍었는데요…", 4,
            "(사진만 보면 진짜 이상해 보였는데…)");
        yield return CheckCase("SUCCESS", firstSize.x, firstSize.y, "잠깐, 이거 좀 봐주세요! 다시 해봤더니 갑자기 엄청 빨라져요.", 6,
            "(이분은 직접 해보셔야 믿겠는데…)");
        Debug.Log("[TASK-026] PASS all v2.4 branches, separate typewritten thoughts and spoiler-free briefing");
        Debug.Log("[TASK-028] PASS both assignments and all three results at 720p and 1080p");
        Application.Quit(0);
    }

    private void Update()
    {
        Require(Time.realtimeSinceStartup < deadline, "Integration playthrough timed out.");
    }

    private IEnumerator CheckCase(string outcome, int width, int height, string firstReaction,
        int reactionCount, string reactionThought)
    {
        yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
        yield return new WaitUntil(() => GameObject.Find("Title New Game") != null);
        yield return null;
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
        yield return new WaitUntil(() => Screen.width == width && Screen.height == height);
        if (outcome is "NONE" or "WRONG")
            yield return Screenshot($"01-title-art-{height}.png");
        Click("Title New Game");
        Click("Title Confirm New");
        yield return FadeComplete();
        ExpectDialogue("왔구나! 우리 회사의 마지막 희망!");
        if (outcome == "NONE")
        {
            var typing = GameObject.Find("Dialogue Text").GetComponent<TMP_Text>();
            yield return new WaitUntil(() => typing.maxVisibleCharacters > 0);
            Require(typing.maxVisibleCharacters < typing.textInfo.characterCount,
                "Dialogue appeared in full instead of typing over multiple frames.");
            yield return Screenshot($"01-typewriter-{height}.png");
            Debug.Log("[TASK-026] PASS natural typing, skip and same-frame duplicate protection");
        }
        yield return AdvanceDialogue(7, outcome == "NONE" ? $"01-arrival-thought-{height}.png" : null,
            (1, "(그렇게 급한 회사였어?)"), (5, "(신입 교육 같은 건 없는 건가?)"));

        Require(GameObject.Find("Second Assignment") != null, "The second assignment is absent.");
        Require(GameObject.Find("Second Assignment").GetComponentInChildren<Button>() == null,
            "The second assignment has an active button.");
        Click("Open First Assignment");
        yield return FadeComplete();
        ExpectDialogue("쯧쯧. 자네가 새 QA인가? 요즘 것들은 게임 하나도 설명이 필요하지.");
        var memo = GameObject.Find("Inspection Guide")?.GetComponent<TMP_Text>();
        Require(memo != null && GameObject.Find("Checklist Items") == null &&
            memo.text == "게임을 플레이하며 이상한 부분이 있는지 살펴보세요. 수상한 장면은 C 키로 찍어두세요.",
            "The old checklist or a different briefing note is visible.");
        CheckTextLayout(memo);
        yield return AdvanceDialogue(7, outcome == "WRONG" ? $"02-briefing-thought-{height}.png" : null,
            (1, "(와, 첫날부터 혼나네.)"), (6, "(그럼 저는 사진 찍는 쪽으로 할게요…)"));

        yield return new WaitUntil(() => SceneManager.GetActiveScene().path == M1Path);
        yield return FadeComplete();
        var player = FindFirstObjectByType<M1Platformer>();
        Require(player != null, "The original M1 controller did not load.");
        Require(FindObjectsByType<Camera>(FindObjectsSortMode.None).Length == 1, "Workshop camera leaked into M1.");
        Require(EventSystem.current != null && EventSystem.current.name == "M1 Opening Input",
            "M1 opening does not own the active mouse event system.");
        Require(GameObject.Find("QA Thought") == null && GameObject.Find("Dialogue Text") == null,
            "Story dialogue or thoughts are visible inside M1.");
        var run = (M1Run)GetField(player, "run");
        var album = (M1EvidenceAlbum)GetField(player, "album");
        Require(run.Lives == 3 && run.SpeedMultiplier == 1 && album.Photos.Count == 0,
            "A new story inspection retained previous state.");
        if (outcome is "NONE" or "WRONG")
            yield return CheckM1LifeTransitions(player, run, album);
        else
        {
            Click("M1 Game Start");
            yield return FadeComplete();
        }
        Require(GameObject.Find("M1 Game Start") == null && EventSystem.current == null,
            "M1 opening input did not leave after starting the map.");

        if (outcome != "SUCCESS")
            yield return CheckCaptureFeedback(player, run, album);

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
        Require(GameObject.Find("Fade Shade") != null && GetField(player, "inspection").ToString() == "Active",
            "The album did not start to fade out from the live screen.");
        player.ApplyHudAction(M1Hud.Action.Unconfirmed);
        int ticks = run.ElapsedTicks;
        int photos = album.Photos.Count;
        yield return InvokePlayer(player, "Capture") as IEnumerator;
        Require(run.ElapsedTicks == ticks && album.Photos.Count == photos && SceneManager.GetActiveScene().path == M1Path,
            "During a fade, gameplay, capture or a second action passed through.");
        yield return FadeComplete();
        Require(GetField(player, "inspection").ToString() == "Review", "Album did not finish opening.");
        Require(EventSystem.current?.name == "M1 Album Input" &&
            GameObject.Find("M1 Album Preview") != null, "The shared album did not start with its own mouse input.");
        if (outcome == "NONE")
        {
            Click("M1 Album Unconfirmed");
        }
        else
        {
            Click("M1 Album Photo 1");
            Require(GameObject.Find("M1 Album Preview").GetComponent<RawImage>().texture == album.Photos[0].Image,
                "The M1 preview did not show its selected evidence.");
            yield return Screenshot($"05-shared-m1-album-{height}.png");
            int attempt = run.Attempt;
            Click("M1 Album Resume");
            yield return FadeComplete();
            Require(SceneManager.GetActiveScene().path == M1Path && run.Attempt == attempt &&
                album.Photos.Count == 1 && album.SelectedCount == 0,
                "Additional inspection ended the case or lost the photo.");
            player.ApplyHudAction(M1Hud.Action.OpenReview);
            yield return FadeComplete();
            Click("M1 Album Photo 1");
            Click("M1 Album Submit");
        }

        yield return new WaitUntil(() => GameObject.Find("Continue Dialogue") != null);
        yield return FadeComplete();
        Require(!SceneManager.GetSceneByPath(M1Path).isLoaded && FindFirstObjectByType<M1Platformer>() == null,
            "Returning from the inspection did not unload M1.");
        ExpectDialogue(firstReaction);
        yield return AdvanceDialogue(reactionCount, $"03-{outcome.ToLowerInvariant()}-thought-{height}.png",
            (2, reactionThought));

        Require(GameObject.Find("First Assignment Status")?.GetComponent<TMP_Text>().text == "검수 완료",
            "The first assignment is missing its completion state.");
        Require(GameObject.Find("Open First Assignment") == null, "The completed case can start twice.");
        Require(GameObject.Find("Second Assignment") != null, "The workshop has no next assignment preview.");
        Require(new WorkshopSave(Application.persistentDataPath).Read(out var progress) == WorkshopSaveStatus.Ready &&
            progress.checkpoint == WorkshopCheckpoint.Finished && progress.outcome.ToUpperInvariant() == outcome,
            "The completed checkpoint did not record the result.");
        if (outcome == "SUCCESS")
            yield return Screenshot($"04-return-{height}.png");
        Debug.Log($"[TASK-026] PASS {outcome} {Screen.width}x{Screen.height}");
        var second = outcome switch
        {
            "NONE" => FirstCaseOutcome.Wrong,
            "WRONG" => FirstCaseOutcome.Success,
            _ => FirstCaseOutcome.None
        };
        yield return CheckSecondAssignment(progress.FirstResult.Value, second);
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

    private IEnumerator AdvanceDialogue(int count, string screenshot,
        params (int index, string text)[] thoughts)
    {
        bool savedBPortrait = false;
        for (int i = 0; i < count; i++)
        {
            var text = GameObject.Find("Dialogue Text")?.GetComponent<TMP_Text>();
            Require(text != null, "Premature end of dialogue.");
            CheckTextLayout(text);
            string spoken = text.text;
            var speaker = GameObject.Find("Speaker Name")?.GetComponent<TMP_Text>();
            string expected = thoughts.SingleOrDefault(line => line.index == i).text;
            Require(speaker != null && speaker.text != "QA 속마음" &&
                GameObject.Find("QA Thought") == null && text.text != expected, "Thought overlaps a spoken line.");
            var portraitTexture = CheckCompanyPortrait(speaker.text);
            yield return CompleteTyping(text);
            if (!savedBPortrait && screenshot != null && speaker.text == "개발자 B" &&
                portraitTexture != null && portraitTexture != portraitFixture)
            {
                yield return Screenshot(screenshot.Replace("-thought-", "-b-portrait-"));
                savedBPortrait = true;
            }
            if (expected != null)
            {
                if (screenshot != null && i == thoughts[^1].index)
                    yield return Screenshot(screenshot.Replace("-thought-", "-spoken-"));
                Click("Continue Dialogue");
                yield return null;
                Require(speaker.text == "QA 속마음" && text.text == expected && text.text != spoken &&
                    GameObject.Find("QA Thought") == null, "The separate thought has the wrong text or speaker.");
                CheckCompanyPortrait(speaker.text);
                CheckTextLayout(text);
                yield return CompleteTyping(text);
                if (screenshot != null && i == thoughts[^1].index)
                    yield return Screenshot(screenshot);
            }
            Click("Continue Dialogue");
            yield return null;
        }

        yield return FadeComplete();
        Require(GameObject.Find("Continue Dialogue") == null, "The approved final line did not advance.");
    }

    private static IEnumerator CompleteTyping(TMP_Text text)
    {
        if (text.maxVisibleCharacters >= text.textInfo.characterCount)
            yield break;

        string current = text.text;
        var speaker = GameObject.Find("Speaker Name").GetComponent<TMP_Text>();
        string currentSpeaker = speaker.text;
        Click("Continue Dialogue");
        Require(text.text == current && text.maxVisibleCharacters == text.textInfo.characterCount,
            "Clicking while typing skipped the sentence instead of completing it.");
        Click("Continue Dialogue");
        Require(text.text == current && speaker.text == currentSpeaker,
            "A repeated click in the same frame advanced past the completed sentence.");
        yield return null;
    }

    private static WaitUntil FadeComplete() => new WaitUntil(() => !ScreenFade.GetOrCreate().Busy);

    private static void CheckTextLayout(TMP_Text text)
    {
        Canvas.ForceUpdateCanvases();
        text.ForceMeshUpdate();
        Require(!text.isTextOverflowing, "Overflowing line: " + text.text);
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
        if (!Application.isBatchMode)
        {
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
            {
                var point = RectTransformUtility.WorldToScreenPoint(null, corner);
                Require(point.x >= -1f && point.y >= -1f && point.x <= Screen.width + 1 && point.y <= Screen.height + 1,
                    "Off-screen button: " + name);
            }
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
                    if (frame.GetPixel(frame.width / 2, frame.height / 2).maxColorComponent > 0.05f ||
                        frame.GetPixel(frame.width / 4, frame.height * 3 / 4).maxColorComponent > 0.05f)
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
        Require(false, "The validation screenshot is blank: " + name);
    }

    private static object GetField(M1Platformer player, string name)
        => typeof(M1Platformer).GetField(name, PrivateInstance).GetValue(player);

    private static void Require(bool condition, string message)
    {
        if (condition)
            return;
        Debug.LogError("[TASK-026] FAIL " + message);
        Application.Quit(1);
        throw new InvalidOperationException(message);
    }
}
