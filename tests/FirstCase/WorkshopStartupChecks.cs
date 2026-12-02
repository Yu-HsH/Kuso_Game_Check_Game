using System.Collections;
using System.IO;
using MangGameQA;
using MangGameQA.Platformer;
using MangGameQA.Story;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed partial class Task017WindowsProbe
{
    private static string ProgressPath => Path.Combine(Application.persistentDataPath, "workshop-progress.json");

    private IEnumerator CheckTitleAndSave()
    {
        PlayerPrefs.DeleteAll();
        PlayerPrefs.Save();
        File.Delete(ProgressPath);
        yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
        yield return new WaitUntil(() => GameObject.Find("Title New Game") != null);
        var screen = new WorkshopDisplay();
        yield return new WaitUntil(() => Screen.fullScreenMode == FullScreenMode.FullScreenWindow &&
            Screen.width == screen.DesktopSize.x && Screen.height == screen.DesktopSize.y);
        Require(!ContinueIsAvailable(), "Continue is enabled with no save.");
        Require(GameObject.Find("Workshop Header") == null, "Workshop header is visible over the title.");
        Require(GameObject.Find("Title Artwork")?.GetComponent<RawImage>()?.texture.name ==
            "Title_Approved_MenuZone_Covered_1920x1080" &&
            GameObject.Find("Title New Game")?.GetComponent<Button>()?.image.sprite.name ==
            "UI_MainTitle_ButtonFrame_420x86_RGBA", "Delivered title art or its real button frame is not connected.");
        yield return Screenshot("01-title-default.png");
        Debug.Log($"[TASK-022] PASS default borderless {Screen.width}x{Screen.height}; DPI {Screen.dpi:0}");

        Click("Title Settings");
        Click("Title Display Mode");
        var windowSize = new WorkshopDisplay().WindowSize;
        yield return new WaitUntil(() => Screen.fullScreenMode == FullScreenMode.Windowed &&
            Screen.width == windowSize.x && Screen.height == windowSize.y);
        yield return null;
        Click("Title Window Size");
        var selected = new WorkshopDisplay().WindowSize;
        yield return new WaitUntil(() => Screen.width == selected.x && Screen.height == selected.y);
        var flash = GameObject.Find("Title Flash").GetComponentInChildren<TMP_Text>();
        Require(flash.text.Contains("기본"), "The title does not expose the default flash setting.");
        Click("Title Flash");
        Require(flash.text.Contains("약하게") && Mathf.Approximately(CaptureFlashPreference.Strength, 0.30f),
            "Flash Reduced is not available through settings.");
        Click("Title Flash");
        Require(flash.text.Contains("끄기") && CaptureFlashPreference.Strength == 0f, "Flash Off is not available.");
        yield return Screenshot("02-window-settings.png");
        Click("Title Flash");
        Click("Title Close Settings");
        Debug.Log($"[TASK-022] PASS settings windowed {selected.x}x{selected.y}");

        float fadeStart = Time.unscaledTime;
        Click("Title New Game");
        Require(ScreenFade.GetOrCreate().Busy && GameObject.Find("Title New Game") != null,
            "A new game replaced the title before fade-out.");
        Click("Title New Game");
        Require(GameObject.Find("Title Confirm New") == null, "A duplicate new-game click passed during the fade.");
        yield return CheckBlackFrame("title");
        yield return FadeComplete();
        float fadeDuration = Time.unscaledTime - fadeStart;
        Require(fadeDuration >= 0.59f, "The visible scene transition fell below the selected fade tempo.");
        Debug.Log($"[TASK-026] PASS title fade out/in elapsed {fadeDuration:F3} seconds");
        ExpectDialogue("왔구나! 우리 회사의 마지막 희망!");
        var save = new WorkshopSave(Application.persistentDataPath);
        Require(save.Read(out var arrival) == WorkshopSaveStatus.Ready &&
            arrival.checkpoint == WorkshopCheckpoint.Arrival, "New Game did not save Day 1 arrival.");
        yield return AdvanceDialogue(7, null, (1, "(그렇게 급한 회사였어?)"), (5, "(신입 교육 같은 건 없는 건가?)"));
        Click("Open First Assignment");
        yield return FadeComplete();
        Require(save.Read(out var before) == WorkshopSaveStatus.Ready &&
            before.checkpoint == WorkshopCheckpoint.BeforeInspection, "Briefing checkpoint not saved.");

        // Simulate a reload from a supported checkpoint while leaving the file on disk.
        yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
        yield return new WaitUntil(() => GameObject.Find("Title New Game") != null);
        Require(ContinueIsAvailable(), "Continue did not recognize the briefing checkpoint.");
        string saved = File.ReadAllText(ProgressPath);
        Click("Title New Game");
        Click("Title Cancel New");
        Require(File.ReadAllText(ProgressPath) == saved, "Cancelling New Game overwrote the checkpoint.");
        using (File.Open(ProgressPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            Click("Title New Game");
            Click("Title Confirm New");
            Require(GameObject.Find("Title Save Error").GetComponent<TMP_Text>().text.Length > 0 &&
                File.ReadAllText(ProgressPath) == saved, "A failed save silently replaced an existing checkpoint.");
        }
        Click("Title Continue");
        yield return FadeComplete();
        ExpectDialogue("쯧쯧. 자네가 새 QA인가? 요즘 것들은 게임 하나도 설명이 필요하지.");

        File.WriteAllText(ProgressPath, "{invalid");
        yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
        yield return new WaitUntil(() => GameObject.Find("Title New Game") != null);
        Require(!ContinueIsAvailable() && save.Read(out _) == WorkshopSaveStatus.Damaged,
            "A damaged save was offered as a playable checkpoint.");
        Click("Title New Game");
        Click("Title Cancel New");
        Require(File.ReadAllText(ProgressPath) == "{invalid", "Damaged data was removed without confirmation.");
        Click("Title New Game");
        Click("Title Confirm New");
        yield return FadeComplete();
        ExpectDialogue("왔구나! 우리 회사의 마지막 희망!");
        Require(save.Read(out arrival) == WorkshopSaveStatus.Ready && arrival.checkpoint == WorkshopCheckpoint.Arrival,
            "A confirmed New Game did not replace the damaged save.");
        const string legacy = "{\"schemaVersion\":1,\"day\":1,\"checkpoint\":3,\"outcome\":\"Wrong\"}";
        File.WriteAllText(ProgressPath, legacy);
        yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
        yield return new WaitUntil(() => ContinueIsAvailable());
        Click("Title Continue");
        yield return FadeComplete();
        Require(GameObject.Find("Open Second Assignment") != null &&
            GameObject.Find("First Assignment Result").GetComponent<TMP_Text>().text == "증거 불일치" &&
            File.ReadAllText(ProgressPath) == legacy, "Legacy v1 completion did not unlock assignment B.");
        Debug.Log("[TASK-028] PASS legacy v1 save loads without rewriting the file");
        Debug.Log("[TASK-022] PASS missing, before-inspection resume, cancel, file lock, and damaged JSON");
    }

    private IEnumerator CheckRelaunch()
    {
        yield return new WaitUntil(() => GameObject.Find("Title New Game") != null);
        var display = new WorkshopDisplay();
        var selected = display.WindowSize;
        Require(display.Windowed, "Window mode did not survive process restart.");
        yield return new WaitUntil(() => Screen.fullScreenMode == FullScreenMode.Windowed &&
            Screen.width == selected.x && Screen.height == selected.y);
        Require(ContinueIsAvailable(), "The finished checkpoint did not survive process restart.");
        Click("Title Continue");
        yield return FadeComplete();
        Require(GameObject.Find("First Assignment Status")?.GetComponent<TMP_Text>().text == "검수 완료" &&
            GameObject.Find("Open First Assignment") == null, "Continue did not restore the completed desk.");
        Require(GameObject.Find("Second Assignment Status")?.GetComponent<TMP_Text>().text == "검수 완료" &&
            GameObject.Find("First Assignment Result")?.GetComponent<TMP_Text>().text == "발견 성공" &&
            GameObject.Find("Second Assignment Result")?.GetComponent<TMP_Text>().text == "미확인" &&
            GameObject.Find("Open Second Assignment") == null, "Relaunch lost one of the two results or reopened B.");
        yield return Screenshot("09-relaunch-completed-workshop.png");
        Click("Return to Title");
        yield return FadeComplete();
        Require(ContinueIsAvailable(), "Returning to the title lost the save.");
        Debug.Log("[TASK-022] PASS actual process relaunch and completed-checkpoint restore");
    }

    private IEnumerator CheckM1LifeTransitions(M1Platformer player, M1Run run, M1EvidenceAlbum album)
    {
        int readyAttempt = run.Attempt;
        yield return new WaitForSecondsRealtime(0.10f);
        player.ApplyHudAction(M1Hud.Action.OpenReview);
        yield return InvokePlayer(player, "Capture") as IEnumerator;
        Require(run.ElapsedTicks == 0 && run.Attempt == readyAttempt && album.Photos.Count == 0 &&
            GetField(player, "inspection").ToString() == "Active", "The ready screen allowed gameplay or capture.");
        var button = GameObject.Find("M1 Game Start")?.GetComponent<Button>();
        var image = GameObject.Find("M1 Opening Artwork")?.GetComponent<RawImage>();
        Require(image?.texture.name == "M1_Opening_NoButton_1920x1080" && button != null &&
            button.spriteState.pressedSprite != null && button.spriteState.disabledSprite != null,
            "The delivered opening art, input or button states are missing.");
        yield return Screenshot($"03-m1-opening-{Screen.height}.png");
        Click("M1 Game Start");
        Require(ScreenFade.GetOrCreate().Busy && !(bool)GetField(player, "started"), "M1 changed before fade-out.");
        yield return CheckBlackFrame("M1");
        Require(run.ElapsedTicks == 0, "The M1 simulation advanced before the fade completed.");
        yield return FadeComplete();

        for (int deaths = 1; deaths <= 3; deaths++)
        {
            ReachEnemyThroughController(player, run);
            Require(run.Lives == 3 - deaths, "One collision did not decrement exactly one life.");
            int count = album.Photos.Count;
            player.ApplyHudAction(M1Hud.Action.OpenReview);
            yield return InvokePlayer(player, "Capture") as IEnumerator;
            Require(album.Photos.Count == count && GetField(player, "inspection").ToString() == "Active",
                "An input during the life-loss card affected the album.");
            if (deaths == 1)
            {
                yield return Screenshot($"04-m1-life-lost-{Screen.height}.png");
                Require(PixelFxVisible("M1 Death Star"), "The first real death did not display a pixel impact.");
            }
            if (deaths < 3)
            {
                yield return new WaitUntil(() => run.Phase == RunPhase.Playing);
                Require(Mathf.Approximately(run.X, M1Course.StartX) && run.SpeedMultiplier == 1 + 2 * deaths,
                    "Respawn changed its spawn point or acceleration.");
                if (deaths == 1)
                {
                    yield return new WaitForSecondsRealtime(0.11f);
                    yield return Screenshot($"04-m1-respawn-puff-{Screen.height}.png");
                    Require(PixelFxVisible("M1 Respawn Puff"), "Respawn smoke did not play.");
                    float x = run.X;
                    typeof(M1Platformer).GetField("direction", PrivateInstance).SetValue(player, 1);
                    InvokePlayer(player, "FixedUpdate");
                    InvokePlayer(player, "LateUpdate");
                    Require(run.X > x && PixelFxVisible("M1 Foot Dust") && PixelFxVisible("M1 Speed Lines"),
                        "The accelerated simulation or its visual trail is missing.");
                    yield return Screenshot($"04-m1-speed-lines-{Screen.height}.png");
                }
            }
        }

        Require(run.Phase == RunPhase.GameOver && run.SpeedMultiplier == 5, "Third death did not end the game.");
        yield return new WaitForSecondsRealtime(M1Run.RespawnDelaySeconds);
        player.ApplyHudAction(M1Hud.Action.OpenReview);
        yield return FadeComplete();
        Require(GetField(player, "inspection").ToString() == "Review", "Game Over could not open the album.");
        player.ApplyHudAction(M1Hud.Action.Resume);
        yield return FadeComplete();
        Require((bool)GetField(player, "started") && run.Lives == 3 && run.SpeedMultiplier == 1,
            "GameOver retry did not reset directly to the run.");
        InvokePlayer(player, "Restart");
        Require((bool)GetField(player, "started") && run.Attempt == readyAttempt + 2 && run.Lives == 3,
            "R reset replayed preparation or did not restart the run.");
        Debug.Log("[TASK-023] PASS ready gate, 3→2→1→0, x1/x3/x5, death capture lock and direct retry");
        Debug.Log($"[Capture FX] PASS impact, puff and speed effects followed the unchanged M1 run {Screen.width}x{Screen.height}");
    }

    private static bool PixelFxVisible(string name) => GameObject.Find(name).GetComponent<SpriteRenderer>().enabled;

    private IEnumerator CheckBlackFrame(string context)
    {
        yield return new WaitUntil(() => ScreenFade.GetOrCreate().Opacity >= 0.999f);
        yield return new WaitForEndOfFrame();
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        Require(frame != null, "The fade could not be captured.");
        try
        {
            float lowerLeft = frame.GetPixel(20, 20).maxColorComponent;
            float center = frame.GetPixel(frame.width / 2, frame.height / 2).maxColorComponent;
            float upperRight = frame.GetPixel(frame.width - 21, frame.height - 21).maxColorComponent;
            Require(Mathf.Max(lowerLeft, center, upperRight) < 0.04f,
                $"The {context} fade did not cover the scene ({lowerLeft:F3}, {center:F3}, {upperRight:F3}).");
        }
        finally
        {
            Destroy(frame);
        }
        Debug.Log($"[TASK-018] PASS rendered black fade over {context}");
    }

    private IEnumerator CheckEditorPlay()
    {
        Require(Application.companyName == "MangGameQA.Validation" && Application.productName == "FirstCaseEditorProbe",
            "Editor Play must use the isolated test profile.");
        yield return new WaitUntil(() => GameObject.Find("Title New Game") != null);
        var save = new WorkshopSave(Application.persistentDataPath);
        Require(save.Write(WorkshopProgress.At(WorkshopCheckpoint.Arrival)), "Editor fixture could not save.");
        Click("Title New Game");
        Click("Title Confirm New");
        yield return FadeComplete();
        ExpectDialogue("왔구나! 우리 회사의 마지막 희망!");
        yield return AdvanceDialogue(7, null, (1, "(그렇게 급한 회사였어?)"), (5, "(신입 교육 같은 건 없는 건가?)"));
        Click("Open First Assignment");
        yield return FadeComplete();
        yield return AdvanceDialogue(7, null, (1, "(와, 첫날부터 혼나네.)"), (6, "(그럼 저는 사진 찍는 쪽으로 할게요…)"));
        var player = FindFirstObjectByType<M1Platformer>();
        Require(player != null && !(bool)GetField(player, "started"), "Editor Play did not enter the M1 title.");
        Click("M1 Game Start");
        yield return FadeComplete();
        player.ApplyHudAction(M1Hud.Action.OpenReview);
        yield return FadeComplete();
        Click("M1 Album Unconfirmed");
        yield return FadeComplete();
        ExpectDialogue("음… 이번엔 찍어둔 게 없네요.");
        yield return AdvanceDialogue(4, null, (2, "(뭔가 좀 걸리긴 하는데… 찍어둔 것도 없으니.)"));
        Require(!SceneManager.GetSceneByPath(M1Path).isLoaded && GameObject.Find("First Assignment Status") != null,
            "Editor Play did not return to the workshop.");
        yield return CheckSecondAssignment(FirstCaseOutcome.None, FirstCaseOutcome.None);
        Debug.Log("[TASK-028] PASS Editor Play M1 → M2, shared album, both reactions and workshop return");
    }

    private static bool ContinueIsAvailable() => GameObject.Find("Title Continue")?.GetComponent<Button>().IsInteractable() == true;

    private static object InvokePlayer(M1Platformer player, string method) =>
        typeof(M1Platformer).GetMethod(method, PrivateInstance).Invoke(player, null);

    private static void ReachEnemyThroughController(M1Platformer player, M1Run run)
    {
        var update = typeof(M1Platformer).GetMethod("FixedUpdate", PrivateInstance);
        var direction = typeof(M1Platformer).GetField("direction", PrivateInstance);
        var jump = typeof(M1Platformer).GetField("jumpQueued", PrivateInstance);
        var view = (M1StageView)GetField(player, "view");
        float jumpThreshold = 23f - (0.35f + M1Run.BaseSpeed * run.SpeedMultiplier * M1Run.StepSeconds);
        for (int i = 0; i < 850 && run.Phase == RunPhase.Playing; i++)
        {
            direction.SetValue(player, 1);
            jump.SetValue(player, run.Grounded && run.X >= jumpThreshold && run.X < 23f);
            update.Invoke(player, null);
            view.Follow(run, M1Run.StepSeconds);
        }
        Require(run.Phase is RunPhase.Respawning or RunPhase.GameOver && run.X >= 39f && run.X < 53f,
            "Failed to collide with a real enemy at the expected spot.");
    }
}
