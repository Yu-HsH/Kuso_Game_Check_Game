using System;
using System.Collections;
using System.IO;
using System.Reflection;
using MangGameQA;
using MangGameQA.Platformer;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

internal sealed class VnProbe : MonoBehaviour
{
    private const string Accept = "VN Accept";
    private const string Decline = "VN Decline";
    private const string AcceptNormal = "정말? 잘됐다! 그럼 조별과제 발표도 같이하자. 발표는 네가 맡아줘! 약속이야!";
    private const string DeclineNormal = "아쉽다. 알겠어. 그럼 난 먼저 과제하러 갈게. 마감이 내일이거든.";
    private const string AcceptMemory = "……아까는 싫다고 했잖아.";
    private const string DeclineMemory = "……아까는 같이 간다고 했잖아.";
    private const string AcceptRecap = "둘은 돌아가는 길에 수업 이야기와 별것 아닌 농담을 주고받으며 몇 번이나 웃었다. 아직 할 일은 잔뜩 남았지만, 오늘만큼은 헤어지는 게 조금 아쉬웠다.";
    private const string DeclineRecap = "제안을 거절한 뒤 두 사람은 각자 집으로 향했다. 둘 다 밀린 과제를 하다 보니, 어느새 밤이 깊었다.";
    private string evidence;
    private bool relaunch;
    private float deadline;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-task027-proof");
        if (index < 0 && Array.IndexOf(args, "-task027-editor-probe") < 0)
            return;
        var probe = new GameObject("TASK-027 Probe").AddComponent<VnProbe>();
        probe.evidence = index < 0 ? null : args[index + 1];
        probe.relaunch = Array.IndexOf(args, "-task027-relaunch") >= 0;
    }

    private IEnumerator Start()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 90f;
        yield return new WaitUntil(() => GameObject.Find("VN Start") != null);
        if (evidence != null)
        {
            Directory.CreateDirectory(evidence);
            yield return Resolution(1280, 720);
        }
        yield return Choose("VN Start", Accept);
        if (relaunch)
        {
            ExpectLine(AcceptNormal);
            Debug.Log("[TASK-027] PASS fresh Windows process does not remember the preceding run");
            Application.Quit(0);
            yield break;
        }

        if (evidence != null)
        {
            RevealForProof();
            yield return Screenshot("normal-accept-720.png");
        }
        yield return Ending(AcceptNormal, true, null);
        yield return Finish();
        yield return Choose("VN Start", Decline);
        yield return Ending(DeclineNormal, false, null);
        Debug.Log("[TASK-027] PASS first accept and decline, finish without replay, new session reset");

        if (evidence != null)
            yield return Resolution(1920, 1080);
        yield return Choose("VN Replay", Accept);
        yield return Ending(AcceptMemory, true, "decline-to-accept");
        yield return Choose("VN Replay", Decline);
        yield return Ending(DeclineMemory, false, "accept-to-decline");
        Debug.Log("[TASK-027] PASS both opposite-choice memory lines and current-choice CG/recap");

        yield return Choose("VN Replay", Decline);
        yield return Ending(DeclineNormal, false, null);
        yield return Choose("VN Replay", Accept);
        yield return Ending(AcceptMemory, true, null);
        yield return Choose("VN Replay", Accept);
        yield return Ending(AcceptNormal, true, null);
        Debug.Log("[TASK-027] PASS repeated decline and accept both normal");

        var controller = FindFirstObjectByType<VnController>();
        typeof(VnController).GetField("memoryBugEnabled", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(controller, false);
        yield return Choose("VN Replay", Decline);
        yield return Ending(DeclineNormal, false, null);
        Debug.Log("[TASK-027] PASS bug OFF opposite-choice replay is normal");

        if (evidence == null)
            Debug.Log("[TASK-027] PASS Unity Editor Play full standalone VN matrix");
        else
        {
            Debug.Log("[TASK-027] PASS Windows standalone VN matrix at 720p and 1080p");
            Application.Quit(0);
        }
    }

    private void Update()
    {
        Require(deadline == 0f || Time.realtimeSinceStartup < deadline, "VN integration took too long.");
    }

    private static IEnumerator Choose(string entry, string choice)
    {
        Click(entry);
        yield return Fade();
        ExpectLine("안녕! 오늘 수업 끝나고 시간 있어?");
        yield return Advance("VN Next", "VN Line");
        ExpectLine("괜찮으면 나랑 같이 갈래?");
        yield return Advance("VN Next", "VN Line");
        Require(GameObject.Find("VN Accept") != null && GameObject.Find("VN Decline") != null,
            "The two approved choices are missing.");
        Click(choice);
        yield return null;
        Require(GameObject.Find("VN Accept") == null && GameObject.Find("VN Decline") == null,
            "The result still allows an additional choice.");
    }

    private IEnumerator Ending(string firstLine, bool accepted, string proof)
    {
        ExpectLine(firstLine);
        bool memory = firstLine == AcceptMemory || firstLine == DeclineMemory;
        Require(TextureName("VN Portrait").StartsWith(memory ? "NPC_05" : "NPC_01", StringComparison.Ordinal),
            "The reaction portrait does not match the memory event.");
        if (memory)
        {
            // Reveal the text but leave the reaction onscreen until the next player action.
            var line = Label("VN Line");
            if (line.maxVisibleCharacters < line.textInfo.characterCount)
                Click("VN Next");
            yield return new WaitForSecondsRealtime(0.15f);
            ExpectLine(firstLine);
            if (proof != null && evidence != null)
                yield return Screenshot(proof + "-memory.png");
            yield return Advance("VN Next", "VN Line");
            ExpectLine(accepted ? "그래도 좋아. 이번엔 같이 가자." : "아, 아무것도 아니야. 다음에 보자.");
            Require(TextureName("VN Portrait").StartsWith("NPC_01", StringComparison.Ordinal),
                "The reaction did not return to the normal portrait.");
        }

        yield return Advance("VN Next", "VN Line");
        yield return Fade();
        Require(TextureName("VN Background") == (accepted ? "CG_ACCEPT_1920x1080" : "CG_DECLINE_1920x1080"),
            "Ending CG is based on the previous choice.");
        Require(!GameObject.Find("VN Portrait").GetComponent<RawImage>().enabled, "Portrait covers the ending CG.");
        ExpectLine(accepted ? "발표는 네가 맡았으니까, 자료 준비는 내가 할게. 그 정도면 꽤 괜찮은 팀이지?" :
            "그럼 내일 보자! 과제는… 우리 둘 다 무사히 끝내자.");
        if (proof != null && evidence != null)
        {
            RevealForProof();
            yield return Screenshot(proof + "-cg.png");
        }
        yield return Advance("VN Next", "VN Line");
        ExpectLine(accepted ? "아까는 전부 나한테 맡기는 줄 알았는데?" : "그러게. 내일 보자.");
        Require(Label("VN Speaker").text == "미연시 주인공", "The VN protagonist is attributed to the QA.");
        if (accepted)
        {
            yield return Advance("VN Next", "VN Line");
            ExpectLine("에이, 설마! 그보다 지금은 과제 얘기 그만하고 같이 걷자.");
        }
        yield return Advance("VN Next", "VN Line");
        Require(ScreenFade.GetOrCreate().Busy, "Ending did not go through a fade.");
        yield return Fade();
        Require(!GameObject.Find("VN Background").GetComponent<RawImage>().enabled &&
            GameObject.Find("VN Line") == null && GameObject.Find("VN Chapter Title") == null,
            "CG, spoken dialogue, or chapter controls leaked into the recap.");
        Require(Label("VN Recap Text").text == (accepted ? AcceptRecap : DeclineRecap), "Wrong ending recap.");
        yield return Advance("VN Recap Next", "VN Recap Text");
        Require(Label("VN Chapter Title").text == "챕터 1 클리어" && GameObject.Find("VN Replay") != null &&
            GameObject.Find("VN Finish") != null, "The approved chapter end controls are missing.");
        if (proof != null && evidence != null)
            yield return Screenshot(proof + "-clear.png");
    }

    private static IEnumerator Finish()
    {
        Click("VN Finish");
        yield return Fade();
        Require(GameObject.Find("VN Start") != null, "Finishing did not return the standalone VN to its title.");
    }

    private static IEnumerator Advance(string button, string labelName)
    {
        var line = Label(labelName);
        line.ForceMeshUpdate();
        Require(!line.isTextOverflowing, "VN text overflow.");
        if (line.maxVisibleCharacters < line.textInfo.characterCount)
        {
            string text = line.text;
            Click(button);
            Require(line.text == text && line.maxVisibleCharacters == line.textInfo.characterCount,
                "The first click skipped the line.");
            yield return null;
        }
        Click(button);
        yield return null;
    }

    private static IEnumerator Resolution(int width, int height)
    {
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
        yield return new WaitUntil(() => Screen.width == width && Screen.height == height);
        yield return null;
    }

    private IEnumerator Screenshot(string name)
    {
        yield return new WaitForEndOfFrame();
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        Require(frame != null && frame.GetPixel(frame.width / 2, frame.height / 2).maxColorComponent > 0.05f,
            "The evidence frame is blank.");
        File.WriteAllBytes(Path.Combine(evidence, name), frame.EncodeToPNG());
        Destroy(frame);
        yield return null;
    }

    private static WaitUntil Fade() => new WaitUntil(() => !ScreenFade.GetOrCreate().Busy);
    private static TMP_Text Label(string name) => GameObject.Find(name)?.GetComponent<TMP_Text>();
    private static string TextureName(string name) => GameObject.Find(name).GetComponent<RawImage>().texture.name;
    private static void ExpectLine(string text) => Require(Label("VN Line")?.text == text, "Unexpected VN line: " + Label("VN Line")?.text);

    private static void RevealForProof()
    {
        var line = Label("VN Line");
        if (line.maxVisibleCharacters < line.textInfo.characterCount)
            Click("VN Next");
    }

    private static void Click(string name)
    {
        Canvas.ForceUpdateCanvases();
        var button = GameObject.Find(name)?.GetComponent<Button>();
        Require(button != null && button.IsInteractable() && EventSystem.current != null, "Button not available: " + name);
        if (!Application.isBatchMode)
        {
            var corners = new Vector3[4];
            ((RectTransform)button.transform).GetWorldCorners(corners);
            foreach (Vector3 corner in corners)
                Require(corner.x >= -1 && corner.y >= -1 && corner.x <= Screen.width + 1 &&
                    corner.y <= Screen.height + 1, "Offscreen button: " + name);
        }
        var click = new PointerEventData(EventSystem.current) { button = PointerEventData.InputButton.Left };
        ExecuteEvents.Execute(button.gameObject, click, ExecuteEvents.pointerClickHandler);
    }

    private static void Require(bool condition, string message)
    {
        if (condition)
            return;
        Debug.LogError("[TASK-027] FAIL " + message);
        Application.Quit(1);
        throw new InvalidOperationException(message);
    }
}
