using System.Collections;
using MangGameQA;
using MangGameQA.Platformer;
using MangGameQA.Story;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public sealed partial class Task017WindowsProbe
{
    private const string SecondBriefing = "어? 이번엔 연애게임이에요?";

    private IEnumerator CheckSecondAssignment(FirstCaseOutcome firstResult, FirstCaseOutcome secondResult)
    {
        var save = new WorkshopSave(Application.persistentDataPath);
        Click("Open Second Assignment");
        yield return FadeComplete();
        ExpectDialogue(SecondBriefing);
        Require(save.Read(out var pending) == WorkshopSaveStatus.Ready &&
            pending.checkpoint == WorkshopCheckpoint.BeforeInspection &&
            pending.assignment == WorkshopAssignment.Second &&
            pending.FirstResult == firstResult && pending.SecondResult == null,
            "Starting B failed to save the checkpoint without changing the A result.");

        if (secondResult == FirstCaseOutcome.Wrong)
        {
            int width = Screen.width;
            int height = Screen.height;
            yield return SceneManager.LoadSceneAsync(0, LoadSceneMode.Single);
            yield return new WaitUntil(() => ContinueIsAvailable());
            Click("Title Continue");
            yield return FadeComplete();
            Screen.SetResolution(width, height, FullScreenMode.Windowed);
            yield return new WaitUntil(() => Screen.width == width && Screen.height == height);
            ExpectDialogue(SecondBriefing);
            Debug.Log("[TASK-028] PASS second briefing resume keeps the first assignment result");
        }

        string portraitSource = PrepareDeveloperBPortrait();
        CheckCompanyPortrait("QA");
        yield return CompleteTyping(GameObject.Find("Dialogue Text").GetComponent<TMP_Text>());
        Click("Continue Dialogue");
        yield return null;
        ExpectDialogue("아… 네. 흐흐, 제가 좀… 좋아하는 장르라서요.");
        Require(GameObject.Find("Speaker Name").GetComponent<TMP_Text>().text == "개발자 B",
            "The second briefing used another speaker.");
        yield return AdvanceDialogue(7, editorProbe ? null : $"06-b-briefing-thought-{Screen.height}.png",
            (3, "(왜 이렇게 기대하시는 거지?)"));

        var vn = FindFirstObjectByType<VnController>();
        Require(vn != null && SceneManager.GetActiveScene().path == FirstCaseController.VnScenePath &&
            EventSystem.current?.name == "VN Input" && GameObject.Find("VN Title") != null &&
            GameObject.Find("Dialogue Text") == null && GameObject.Find("Speaker Portrait") == null &&
            FindObjectsByType<Camera>(FindObjectsSortMode.None).Length <= 1,
            "The company VN did not start alone on the original title.");
        var titlePortrait = GameObject.Find("VN Title Portrait")?.GetComponent<Image>();
        Require(titlePortrait?.sprite?.texture.name == "Oriyu_Normal_887x887",
            "The VN title did not keep the existing Oriyu portrait.");
        var album = (EvidenceAlbum<VnController.CaptureMoment>)typeof(VnController).GetField("album", PrivateInstance)
            .GetValue(vn);
        Require(album.Photos.Count == 0, "The VN reused another assignment's album.");
        Click("VN Start");
        yield return AdvanceVnTo("VN Accept");
        Click("VN Accept");
        if (secondResult != FirstCaseOutcome.None)
        {
            yield return TakeVnPhoto(vn);
            Require(album.Photos.Count == 1 && !album.Photos[0].Evidence.IsValidEvidence,
                "A normal first choice was stored as valid VN evidence.");
        }
        yield return AdvanceVnTo("VN Finish");

        if (secondResult == FirstCaseOutcome.Success)
        {
            Click("VN Replay");
            yield return AdvanceVnTo("VN Decline");
            Click("VN Decline");
            yield return null;
            var memoryLine = GameObject.Find("VN Line").GetComponent<TMP_Text>();
            Require(memoryLine.text == "……아까는 같이 간다고 했잖아.", "The opposite choice did not fire the VN bug.");
            Click("VN Next");
            var next = GameObject.Find("VN Next").GetComponent<Button>();
            Require(!next.IsInteractable() && next.GetComponentInChildren<TMP_Text>().text == "다음",
                "The remembered line did not hold its advance button.");
            yield return TakeVnPhoto(vn);
            Require(album.Photos.Count == 2 && album.Photos[1].Evidence.IsValidEvidence &&
                album.Photos[1].Evidence.PreviousChoice == "Accept" && album.Photos[1].Evidence.CurrentChoice == "Decline",
                "The C path did not record the rendered, fully visible memory line and choices.");
            Require(!next.IsInteractable(), "Capture lifted the memory hold.");
            yield return new WaitUntil(next.IsInteractable);
            yield return AdvanceVnTo("VN Finish");
        }

        Click("VN Finish");
        yield return VnReady();
        Require(GameObject.Find("VN Album Preview") != null, "The VN did not open the shared preview.");
        if (secondResult == FirstCaseOutcome.None)
        {
            Click("VN Album Unconfirmed");
        }
        else
        {
            if (secondResult == FirstCaseOutcome.Success)
            {
                Click("VN Album Photo 1");
                Click("VN Album Delete");
                Require(album.Photos.Count == 1 && album.Photos[0].Evidence.IsValidEvidence,
                    "Deleting the ordinary shot removed or altered the memory shot.");
                Click("VN Album Photo 1");
                Click("VN Album Resume");
                yield return VnReady();
                Require(album.Photos.Count == 1 && album.SelectedCount == 0 &&
                    GameObject.Find("VN Capture Count").GetComponent<TMP_Text>().text.Contains("1/5"),
                    "Additional inspection did not preserve evidence, clear selection, and update the HUD.");
                yield return AdvanceVnTo("VN Decline");
                Click("VN Decline");
                Require(GameObject.Find("VN Line").GetComponent<TMP_Text>().text.StartsWith("아쉽다."),
                    "Additional inspection retained the previous choice.");
                yield return AdvanceVnTo("VN Finish");
                Click("VN Finish");
                yield return VnReady();
            }
            Click("VN Album Photo 1");
            Require(GameObject.Find("VN Album Preview").GetComponent<RawImage>().texture == album.Photos[0].Image,
                "The VN preview did not show the selected photo.");
            yield return Screenshot($"07-shared-vn-album-{Screen.height}.png");
            Click("VN Album Submit");
        }

        if (!editorProbe)
            yield return CheckBlackFrame("VN album → company dialogue");
        yield return FadeComplete();
        Require(!SceneManager.GetSceneByPath(FirstCaseController.VnScenePath).isLoaded &&
            GameObject.Find("VN Review Result") == null, "Company submission showed a standalone result or left VN loaded.");
        var (firstLine, count, thoughtIndex, thought) = secondResult switch
        {
            FirstCaseOutcome.Success => ("잠깐만요, 이거 진짜 이상해요! 처음부터 했는데 아까 고른 답을 기억한다니까요?",
                7, 4, "(설마 게임이 혼자 대사를 바꾸는 건 아니겠지…)"),
            FirstCaseOutcome.Wrong => ("어, 이거 좀 이상하지 않아요? 제가 잘못 본 건가요?",
                4, 3, "(꼼꼼한 게 아니라 헛다리 짚은 것 같은데…)"),
            _ => ("음… 이번엔 따로 찍어둔 게 없어요.",
                4, 2, "(기분 탓인가? 뭔가 찜찜한데.)")
        };
        ExpectDialogue(firstLine);
        Require(save.Read(out pending) == WorkshopSaveStatus.Ready &&
            pending.checkpoint == WorkshopCheckpoint.BeforeInspection && pending.SecondResult == null,
            "The assignment was marked complete before the result conversation ended.");
        yield return AdvanceDialogue(count,
            editorProbe ? null : $"08-b-{secondResult.ToString().ToLowerInvariant()}-thought-{Screen.height}.png",
            (thoughtIndex, thought));
        Require(GameObject.Find("Second Assignment Status")?.GetComponent<TMP_Text>().text == "검수 완료" &&
            GameObject.Find("Open Second Assignment") == null, "The closed second assignment could be reopened.");
        Require(save.Read(out var finished) == WorkshopSaveStatus.Ready &&
            finished.checkpoint == WorkshopCheckpoint.Finished && finished.assignment == WorkshopAssignment.Second &&
            finished.FirstResult == firstResult && finished.SecondResult == secondResult,
            "The two outcomes were not independently retained in JSON.");
        if (!editorProbe)
            yield return Screenshot($"09-workshop-b-{secondResult.ToString().ToLowerInvariant()}-{Screen.height}.png");
        Debug.Log($"[TASK-036] PASS B briefing and {secondResult} portrait routing ({portraitSource}, {Screen.width}x{Screen.height}, DPI {Screen.dpi:0})");
        Debug.Log($"[TASK-028] PASS B {secondResult} with A {firstResult} ({Screen.width}x{Screen.height})");
    }

    private static IEnumerator AdvanceVnTo(string target)
    {
        // Each line may take one click to reveal and another to advance.
        for (int i = 0; i < 80; i++)
        {
            yield return VnReady();
            if (GameObject.Find(target) != null)
                yield break;
            Click(GameObject.Find("VN Recap Next") != null ? "VN Recap Next" : "VN Next");
            yield return null;
        }
        Require(false, "The VN did not reach " + target);
    }

    private static WaitUntil VnReady() =>
        new WaitUntil(() => !GameObject.Find("VN Canvas").GetComponent<ScreenFade>().Busy);

    private static IEnumerator TakeVnPhoto(VnController vn)
    {
        var pending = typeof(VnController).GetField("capturePending", PrivateInstance);
        vn.RequestCapture();
        vn.RequestCapture();
        Require((bool)pending.GetValue(vn), "The VN C path rejected a valid capture.");
        yield return new WaitUntil(() => !(bool)pending.GetValue(vn));
    }
}
