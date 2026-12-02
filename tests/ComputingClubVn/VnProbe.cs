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

internal sealed partial class VnProbe : MonoBehaviour
{
    private const string Accept = "VN Accept";
    private const string Decline = "VN Decline";
    private const string AcceptNormal = "정말? 잘됐다. 돌아가는 길에 아까 사진도 보여줄게.";
    private const string DeclineNormal = "아쉽다. 알겠어. 그럼 난 먼저 과제하러 갈게. 마감이 내일이거든.";
    private const string AcceptMemory = "……아까는 싫다고 했잖아.";
    private const string DeclineMemory = "……아까는 같이 간다고 했잖아.";
    private const string BeforeClass = "다음 강의 시간이 다가와 둘은 인사를 나누고 헤어졌다.";
    private const string AfterClass = "마지막 수업을 마치고 정문으로 향하던 순간, 뒤에서 익숙한 목소리가 들렸다.";
    private const string AcceptRecap = "둘은 돌아가는 길에 수업 이야기와 별것 아닌 농담을 주고받으며 몇 번이나 웃었다. 아직 할 일은 잔뜩 남았지만, 오늘만큼은 헤어지는 게 조금 아쉬웠다.";
    private const string DeclineRecap = "제안을 거절한 뒤 두 사람은 각자 집으로 향했다. 둘 다 밀린 과제를 하다 보니, 어느새 밤이 깊었다.";
    private string evidence;
    private bool relaunch;
    private float deadline;

    [Serializable]
    private sealed class Prologue
    {
        public Line[] prologue;
    }

    [Serializable]
    private sealed class Line
    {
        public string id;
        public string speaker;
        public string text;
        public string visual;
        public bool flash;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        string[] args = Environment.GetCommandLineArgs();
        int index = Array.IndexOf(args, "-task034-proof");
        if (index < 0 && Array.IndexOf(args, "-task034-editor-probe") < 0)
            return;
        var probe = new GameObject("TASK-034 Probe").AddComponent<VnProbe>();
        probe.evidence = index < 0 ? null : args[index + 1];
        probe.relaunch = Array.IndexOf(args, "-task034-relaunch") >= 0;
    }

    private IEnumerator Start()
    {
        Application.runInBackground = true;
        deadline = Time.realtimeSinceStartup + 120f;
        yield return new WaitUntil(() => GameObject.Find("VN Start") != null);
        FindFirstObjectByType<VnController>().RequestCapture();
        Require(Book().Photos.Count == 0, "Title accepted an evidence photo.");
        if (evidence != null)
        {
            Directory.CreateDirectory(evidence);
            yield return Resolution(1280, 720);
        }
        var titleLogo = GameObject.Find("VN Title Logo").GetComponent<RawImage>();
        var titlePortrait = GameObject.Find("VN Title Portrait").GetComponent<Image>();
        Require(titleLogo.texture.name == "VN_Logo_FirstLove_v16_1000x390" &&
            titlePortrait.sprite.name == "Oriyu_Normal_887x887" &&
            titlePortrait.rectTransform.rect.width <= 683f, "The delivered title and portrait are not connected.");
        if (evidence != null)
            yield return Screenshot("title-720.png");
        yield return Choose("VN Start", Accept);
        if (relaunch)
        {
            ExpectLine(AcceptNormal);
            yield return Ending(AcceptNormal, true, null);
            yield return Finish();
            Debug.Log("[TASK-034] PASS fresh Windows process shows the prologue and forgets the preceding run");
            Application.Quit(0);
            yield break;
        }

        if (evidence != null)
        {
            RevealForProof();
            yield return Screenshot("normal-accept-720.png");
            yield return VerifyNormalPhotos();
        }
        yield return Ending(AcceptNormal, true, null);
        yield return Finish();
        if (evidence != null)
        {
            yield return Resolution(1920, 1080);
            yield return Screenshot("title-1080.png");
        }
        yield return Choose("VN Start", Decline);
        yield return Ending(DeclineNormal, false, null);
        Debug.Log("[TASK-034] PASS first accept and decline, finish without replay, new session reset");

        yield return Choose("VN Replay", Accept);
        yield return Ending(AcceptMemory, true, "decline-to-accept");
        yield return Choose("VN Replay", Decline);
        yield return Ending(DeclineMemory, false, "accept-to-decline");
        Debug.Log("[TASK-034] PASS both opposite-choice memory lines, replay skip and current-choice CG/recap");

        yield return Choose("VN Replay", Decline);
        yield return Ending(DeclineNormal, false, null);
        yield return Choose("VN Replay", Accept);
        yield return Ending(AcceptMemory, true, null);
        yield return Choose("VN Replay", Accept);
        yield return Ending(AcceptNormal, true, null);
        Debug.Log("[TASK-034] PASS repeated decline and accept both normal");

        if (evidence != null)
            yield return VerifyAdditionalInspection();
        var controller = FindFirstObjectByType<VnController>();
        typeof(VnController).GetField("memoryBugEnabled", BindingFlags.Instance | BindingFlags.NonPublic)
            .SetValue(controller, false);
        bool acceptWithBugOff = evidence != null;
        yield return Choose("VN Replay", acceptWithBugOff ? Accept : Decline);
        yield return Ending(acceptWithBugOff ? AcceptNormal : DeclineNormal, acceptWithBugOff, null);
        Debug.Log("[TASK-034] PASS bug OFF opposite-choice replay is normal");
        if (evidence != null)
            yield return VerifyValidSubmission();
        Debug.Log("[Expression FX] PASS six expression states, four portrait motions, and local scene transitions");
        Debug.Log("[VN Transition] PASS fade-out, covered screen swap, and fade-in on both chapter routes");

        if (evidence == null)
            Debug.Log("[TASK-034] PASS Unity Editor Play standalone VN flow");
        else
        {
            Debug.Log("[TASK-034] PASS Windows standalone VN flow at 720p and 1080p");
            Application.Quit(0);
        }
    }

    private void Update()
    {
        Require(deadline == 0f || Time.realtimeSinceStartup < deadline, "VN integration took too long.");
    }

    private IEnumerator Choose(string entry, string choice)
    {
        Click(entry);
        yield return VerifySceneFade(entry, "VN Line", expectBlackHold: entry == "VN Start");
        yield return ReadThroughChoice(choice, firstVisit: entry == "VN Start");
    }

    private IEnumerator ReadThroughChoice(string choice, bool firstVisit)
    {
        if (firstVisit)
        {
            yield return VerifyPrologue();
            ExpectLine(AfterClass);
            Require(Label("VN Speaker").text == "내레이션" && !Portrait().enabled,
                "The post-class narration and unseen voice did not precede the reunion.");
            if (evidence != null)
            {
                RevealForProof();
                yield return Screenshot($"reunion-after-class-{Screen.height}.png");
            }
            yield return Advance("VN Next", "VN Line");
            Require(Portrait().enabled, "Oriyu did not appear at the first reunion greeting.");
        }
        ExpectLine("안녕! 오늘 수업 끝나고 시간 있어?");
        Require(Label("VN Speaker").text == "오리유", "The heroine nameplate is wrong.");
        yield return Advance("VN Next", "VN Line");
        if (firstVisit)
        {
            foreach (var line in new[]
            {
                "응, 방금 끝났어. 무슨 일인데?",
                "아까 찍은 사진을 골랐는데, 네가 같이 있던 날이니까 네 의견도 듣고 싶어서.",
                "쓰레기통 사진은 후보에서 빼줘.", "그건 두고 보자. 오늘 사진 같이 좀 봐줄래?"
            })
            {
                ExpectLine(line);
                yield return Advance("VN Next", "VN Line");
            }
        }
        ExpectLine("괜찮으면 나랑 같이 갈래?");
        yield return Advance("VN Next", "VN Line");
        Require(GameObject.Find("VN Accept") != null && GameObject.Find("VN Decline") != null,
            "The two approved choices are missing.");
        Click(choice);
        yield return null;
        Require(GameObject.Find("VN Accept") == null && GameObject.Find("VN Decline") == null,
            "The result still allows an additional choice.");
    }

    private IEnumerator VerifyPrologue()
    {
        var controller = FindFirstObjectByType<VnController>();
        var source = (TextAsset)typeof(VnController).GetField("dialogue", BindingFlags.Instance | BindingFlags.NonPublic)
            .GetValue(controller);
        var lines = JsonUtility.FromJson<Prologue>(source.text).prologue;
        Require(lines.Length == 26 && lines[0].id == "VN-P00-01" && lines[25].id == "VN-P04-06" &&
            lines[25].text == BeforeClass,
            "The approved first-visit prologue is incomplete.");
        Require(lines[8].text == "매일 한 장씩? 그렇게 찍을 게 많아?" &&
            lines[11].text == "응! 저 벤치 뒤로 벚꽃이 딱 보이잖아. 이번엔 꽤 괜찮은 사진이 나올 것 같아!",
            "VN-P02 is not the approved v1.6 revision.");
        int index = 0;
        var portrait = Portrait();
        var anchor = (RectTransform)portrait.transform.parent;
        Vector2 placement = anchor.anchoredPosition;
        foreach (var line in lines)
        {
            ExpectLine(line.text);
            Require(Label("VN Speaker").text == line.speaker && !line.speaker.Contains("QA"),
                "Wrong prologue speaker at " + line.id);
            var camera = GameObject.Find("VN Story Camera").GetComponent<RawImage>();
            var photo = GameObject.Find("VN Story Photo").GetComponent<RawImage>();
            var flash = GameObject.Find("VN Story Flash").GetComponent<RawImage>();
            Require(camera.enabled == (line.visual == "camera") && camera.texture.name == "Oriyu_PocketCamera_620x570",
                "Wrong camera cue at " + line.id);
            Require(photo.enabled == (line.visual == "trash" || line.visual == "blossom"),
                "Wrong photo cut-in cue at " + line.id);
            Require(flash.enabled == (line.flash && CaptureFlashPreference.Strength > 0f) && !flash.raycastTarget,
                "Wrong story photo flash at " + line.id);
            if (photo.enabled)
            {
                Require(photo.texture.name.Contains(line.visual == "trash" ? "_Trash_" : "_Blossom_"),
                    "Wrong photo texture at " + line.id);
                Require(Label("VN Story Photo Label")?.text == "오리유의 사진",
                    "The prop photo is missing its in-game label.");
            }

            string expected = line.id switch
            {
                "VN-P01-01" or "VN-P01-05" or "VN-P02-04" or "VN-P03-02" or "VN-P03-08" => "BrightSmile",
                "VN-P03-05" => "Surprised",
                "VN-P03-06" => "Awkward",
                "VN-P04-03" or "VN-P04-05" => "Shy",
                _ => "Normal"
            };
            Require(portrait == Portrait() && portrait.sprite.name == $"Oriyu_{expected}_887x887" &&
                portrait.enabled == (index >= 2) && anchor.anchoredPosition == placement &&
                anchor.sizeDelta == new Vector2(767f, 767f) && anchor.localScale == Vector3.one,
                "Expression changed the original portrait anchor at " + line.id);
            if (line.id == "VN-P00-03")
                Require(portrait.color.a < 1f && camera.color.a < 1f, "The staged portrait entrance did not play.");
            if (line.id is "VN-P03-05" or "VN-P03-08")
            {
                var layer = photo.GetComponentInParent<CanvasGroup>();
                Require(layer.alpha < 1f && !layer.blocksRaycasts, "The local photo transition is missing.");
            }

            if (line.id is "VN-P01-01" or "VN-P03-05" or "VN-P03-06" or "VN-P04-03")
                yield return VerifyMotion(line, portrait.rectTransform);
            else
                Require(Neutral(portrait.rectTransform), "An ordinary line replayed a portrait motion.");

            if (evidence != null && (index == 2 || index == 16 || index == 19))
            {
                RevealForProof();
                if (line.flash)
                    yield return new WaitUntil(() => !flash.enabled);
                yield return Screenshot("prologue-" + line.id + "-" + Screen.height + ".png");
            }
            if (evidence != null && line.id == "VN-P04-06")
            {
                RevealForProof();
                yield return Screenshot($"parting-before-class-{Screen.height}.png");
            }
            index++;
            // Observe the reunion fade in the same frame as the click that starts it.
            var reunionFade = index == lines.Length
                ? VerifySceneFade(() => Label("VN Line")?.text == BeforeClass,
                    () => Label("VN Line")?.text == AfterClass, "parting to reunion", expectBlackHold: true)
                : null;
            yield return Advance("VN Next", "VN Line", reunionFade);
        }
        Debug.Log("[TASK-034] PASS 26 first-visit prologue lines and separate post-class narration after the fade");
    }

    private IEnumerator VerifyMotion(Line line, RectTransform pose)
    {
        float limit = Time.unscaledTime + 0.13f;
        while (Neutral(pose) && Time.unscaledTime < limit)
            yield return null;
        Require(!Neutral(pose), "No portrait motion at " + line.id);
        Require(pose.sizeDelta == new Vector2(767f, 767f) && pose.localScale.x <= 1.034f &&
            pose.anchoredPosition.sqrMagnitude < 90f, "The portrait moved beyond the approved small reaction.");

        if (evidence != null)
            yield return Screenshot($"reaction-{line.id}-{Screen.height}.png");

        if (line.id == "VN-P01-01")
        {
            RevealForProof();
            Click("VN Next");
            Require(Neutral(pose) && Label("VN Line").text == line.text,
                "Fast reveal or duplicate click changed the line or left its tween running.");
            yield return null;
            Require(Neutral(pose), "The completed line restarted its tween.");
        }
        if (line.id == "VN-P04-03")
        {
            yield return new WaitForSecondsRealtime(0.39f);
            Require(Neutral(pose), "The tilt did not naturally return to the original pose.");
        }
    }

    private IEnumerator Ending(string firstLine, bool accepted, string proof)
    {
        ExpectLine(firstLine);
        bool memory = firstLine == AcceptMemory || firstLine == DeclineMemory;
        Require(Portrait().sprite.name == (memory ? "Oriyu_MemoryBlank_887x887" :
                accepted ? "Oriyu_BrightSmile_887x887" : "Oriyu_Normal_887x887"),
            "The reaction portrait does not match the memory event.");
        if (memory)
        {
            // Observe the untouched memory state before revealing the text. A click could otherwise mask a stray tween.
            yield return new WaitForSecondsRealtime(0.09f);
            Require(Neutral(Portrait().rectTransform) &&
                TextureName("VN Background") == "BG_Campus_Spring_1920x1080" &&
                !GameObject.Find("VN Story Flash").GetComponent<RawImage>().enabled &&
                !GameObject.Find("VN Story Photo").GetComponent<RawImage>().enabled,
                "The memory reaction moved, flashed or replaced the campus.");
            yield return VerifyMemoryHold(firstLine, accepted, proof);
            var portrait = Portrait();
            Vector2 position = portrait.rectTransform.anchoredPosition;
            Vector2 size = portrait.rectTransform.sizeDelta;
            yield return Advance("VN Next", "VN Line");
            ExpectLine(accepted ? "그래도 좋아. 이번엔 같이 가자." : "아, 아무것도 아니야. 다음에 보자.");
            Require(portrait.sprite.name == "Oriyu_Normal_887x887" && Neutral(portrait.rectTransform) &&
                portrait.rectTransform.anchoredPosition == position && portrait.rectTransform.sizeDelta == size,
                "The reaction did not return to the normal portrait.");
        }
        else if (accepted)
        {
            yield return Advance("VN Next", "VN Line");
            ExpectLine("우리 그냥 정문으로 가는 거지?");
            yield return Advance("VN Next", "VN Line");
            ExpectLine("응. 근데 벚꽃길로 조금 돌아가도 돼? …사진은 핑계고, 더 얘기하고 싶어서.");
        }

        yield return Advance("VN Next", "VN Line");
        yield return Fade();
        Require(TextureName("VN Background") == (accepted ? "CG_ACCEPT_1920x1080" : "CG_DECLINE_1920x1080"),
            "Ending CG is based on the previous choice.");
        Require(!Portrait().enabled, "Portrait covers the ending CG.");
        ExpectLine(accepted ? "오늘 찍은 사진 보내줄게. 쓰레기통 사진도." :
            "그럼 내일 보자! 과제는… 우리 둘 다 무사히 끝내자.");
        if (proof != null && evidence != null)
        {
            RevealForProof();
            yield return Screenshot(proof + "-cg.png");
        }
        yield return Advance("VN Next", "VN Line");
        ExpectLine(accepted ? "그건 왜 보내는 건데?" : "그러게. 내일 보자.");
        Require(Label("VN Speaker").text == "미연시 주인공", "The VN protagonist is attributed to the QA.");
        if (accepted)
        {
            yield return Advance("VN Next", "VN Line");
            ExpectLine("오늘 제일 많이 웃은 사진이잖아. 그런 건 남겨둬야지.");
        }
        yield return Advance("VN Next", "VN Line");
        yield return VerifySceneFade("VN Line", "VN Recap Text");
        Require(!GameObject.Find("VN Background").GetComponent<RawImage>().enabled &&
            GameObject.Find("VN Line") == null && GameObject.Find("VN Chapter Title") == null,
            "CG, spoken dialogue, or chapter controls leaked into the recap.");
        Require(Label("VN Recap Text").text == (accepted ? AcceptRecap : DeclineRecap), "Wrong ending recap.");
        yield return Advance("VN Recap Next", "VN Recap Text");
        yield return VerifySceneFade("VN Recap Text", "VN Chapter Title");
        Require(Label("VN Chapter Title").text == "챕터 1 클리어" && GameObject.Find("VN Replay") != null &&
            GameObject.Find("VN Finish") != null, "The approved chapter end controls are missing.");
        if (proof != null && evidence != null)
            yield return Screenshot(proof + "-clear.png");
    }

    private IEnumerator VerifyMemoryHold(string firstLine, bool revealManually, string proof)
    {
        var line = Label("VN Line");
        var next = GameObject.Find("VN Next").GetComponent<Button>();
        var nextLabel = Label("VN Next Text");
        Require(next.IsInteractable() && line.maxVisibleCharacters < line.textInfo.characterCount,
            "The memory line was locked before the full text could be revealed.");
        if (revealManually)
            Click("VN Next");
        else
            yield return new WaitUntil(() => line.maxVisibleCharacters >= line.textInfo.characterCount);

        double revealedAt = Time.unscaledTimeAsDouble;
        Require(!next.IsInteractable() && nextLabel.text == "다음",
            "The memory hold did not disable the regular next button at text completion.");
        Click("VN Next", expectInteractable: false);
        if (proof != null && evidence != null)
        {
            yield return Screenshot(proof + "-memory.png");
            yield return VerifyMemoryPhoto(revealManually);
        }

        while (Time.unscaledTimeAsDouble < revealedAt + 5.8d)
        {
            Require(!next.IsInteractable() && nextLabel.text == "다음" && line.text == firstLine &&
                Neutral(Portrait().rectTransform), "The held memory line, button, or portrait changed early.");
            yield return null;
        }
        Click("VN Next", expectInteractable: false);
        yield return new WaitUntil(next.IsInteractable);
        double elapsed = Time.unscaledTimeAsDouble - revealedAt;
        Require(elapsed >= 5.95d && elapsed < 6.5d && nextLabel.text == "다음",
            $"The memory advance returned at {elapsed:F3}s with the wrong timing or label.");
        yield return null;
        ExpectLine(firstLine);
        Debug.Log($"[VN Transition] PASS memory advance unlocked after {elapsed:F3}s ({(revealManually ? "reveal click" : "natural typing")}); no automatic advance");
    }

    private IEnumerator VerifySceneFade(string before, string after, bool expectBlackHold = false) =>
        VerifySceneFade(() => GameObject.Find(before) != null, () => GameObject.Find(after) != null,
            before + " to " + after, expectBlackHold);

    private IEnumerator VerifySceneFade(Func<bool> outgoing, Func<bool> incoming, string transition,
        bool expectBlackHold)
    {
        var fade = VnFade();
        var shade = fade.transform.Find("Fade Shade")?.GetComponent<Image>();
        Require(fade.Busy && shade != null && shade.gameObject.activeInHierarchy && shade.raycastTarget,
            $"No input-blocking fade for {transition}.");
        bool dimmed = false;
        bool switched = false;
        bool brightened = false;
        double startedAt = Time.unscaledTimeAsDouble;
        double? blackAt = null;
        double? fadeInAt = null;
        bool verifyRenderedBlack = expectBlackHold && evidence != null;
        Texture2D blackFrame = null;
        while (fade.Busy)
        {
            float alpha = shade.color.a;
            bool partial = alpha > 0.03f && alpha < 0.97f;
            if (alpha >= 0.999f)
                blackAt ??= Time.unscaledTimeAsDouble;
            else if (blackAt.HasValue)
                fadeInAt ??= Time.unscaledTimeAsDouble;
            Require(shade.color.maxColorComponent == 0f && Mathf.Approximately(alpha, fade.Opacity),
                "The VN fade shade has the wrong color or opacity.");
            if (!incoming())
            {
                Require(!switched && outgoing(), "Fade removed the outgoing screen too early.");
                dimmed |= partial;
            }
            else if (!switched)
            {
                Require(!outgoing() && alpha >= 0.999f,
                    "The VN screen changed while the previous screen was still visible.");
                switched = true;
            }
            else
            {
                brightened |= partial;
            }
            if (expectBlackHold && switched)
                Require(Label("VN Line").maxVisibleCharacters == 0, "Typing began before the fade-in finished.");
            if (verifyRenderedBlack && blackFrame == null && switched && alpha == 1f &&
                Time.unscaledTimeAsDouble >= blackAt.Value + 0.25d)
            {
                yield return new WaitForEndOfFrame();
                Require(fade.Busy && fade.Opacity == 1f, "The framebuffer sample missed the blackout.");
                blackFrame = ScreenCapture.CaptureScreenshotAsTexture();
                Require(blackFrame != null && blackFrame.width == Screen.width && blackFrame.height == Screen.height,
                    "The blackout framebuffer is missing or cropped.");
            }
            yield return null;
        }
        Require(dimmed && switched && brightened && !shade.gameObject.activeSelf,
            $"The fade for {transition} was incomplete.");
        if (expectBlackHold)
        {
            Require(blackAt.HasValue && fadeInAt.HasValue, $"No full black interval for {transition}.");
            double fadeOut = blackAt.Value - startedAt;
            double blackHold = fadeInAt.Value - blackAt.Value;
            double fadeIn = Time.unscaledTimeAsDouble - fadeInAt.Value;
            Require(Math.Abs(fadeOut - 0.5d) < 0.15d && Math.Abs(blackHold - 1d) < 0.15d &&
                Math.Abs(fadeIn - 0.5d) < 0.15d,
                $"Wrong timing for {transition}: {fadeOut:F3}s / {blackHold:F3}s / {fadeIn:F3}s.");
            Debug.Log($"[VN Transition] PASS {transition} fade out / black / fade in: {fadeOut:F3}s / {blackHold:F3}s / {fadeIn:F3}s");
        }
        if (verifyRenderedBlack)
        {
            Require(blackFrame != null, $"No rendered blackout sample for {transition}.");
            int maxRgb = 0;
            int visiblePixels = 0;
            var pixels = blackFrame.GetPixels32();
            foreach (var pixel in pixels)
            {
                int rgb = Math.Max(pixel.r, Math.Max(pixel.g, pixel.b));
                maxRgb = Math.Max(maxRgb, rgb);
                if (rgb != 0)
                    visiblePixels++;
            }
            string frameFile = $"blackout-{transition.Replace(' ', '-').ToLowerInvariant()}-{blackFrame.height}.png";
            File.WriteAllBytes(Path.Combine(evidence, frameFile), blackFrame.EncodeToPNG());
            Destroy(blackFrame);
            Require(visiblePixels == 0,
                $"{transition} framebuffer still has {visiblePixels}/{pixels.Length} visible pixels (max RGB {maxRgb}).");
            Debug.Log($"[VN Transition] PASS {transition} fully black over {pixels.Length} pixels (max RGB {maxRgb})");
            yield return null;
        }
    }

    private static IEnumerator Advance(string button, string labelName, IEnumerator afterClick = null)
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
        yield return afterClick;
    }

    private static IEnumerator Resolution(int width, int height)
    {
        Screen.SetResolution(width, height, FullScreenMode.Windowed);
        yield return new WaitUntil(() => Screen.width == width && Screen.height == height);
        yield return new WaitForSecondsRealtime(0.25f);
    }

    private IEnumerator Screenshot(string name)
    {
        yield return new WaitForEndOfFrame();
        var frame = ScreenCapture.CaptureScreenshotAsTexture();
        Require(frame != null && (frame.GetPixel(frame.width / 2, frame.height / 2).maxColorComponent > 0.05f ||
            frame.GetPixel(frame.width / 4, frame.height / 2).maxColorComponent > 0.05f),
            "The evidence frame is blank: " + name);
        File.WriteAllBytes(Path.Combine(evidence, name), frame.EncodeToPNG());
        Destroy(frame);
        yield return null;
    }

    private static ScreenFade VnFade() => GameObject.Find("VN Canvas").GetComponent<ScreenFade>();
    private static WaitUntil Fade() => new WaitUntil(() => !VnFade().Busy);
    private static TMP_Text Label(string name) => GameObject.Find(name)?.GetComponent<TMP_Text>();
    private static Image Portrait() => GameObject.Find("VN Portrait").GetComponent<Image>();
    private static bool Neutral(RectTransform pose) => pose.anchoredPosition == Vector2.zero &&
        pose.localScale == Vector3.one && Quaternion.Angle(pose.localRotation, Quaternion.identity) < 0.01f;
    private static string TextureName(string name) => GameObject.Find(name).GetComponent<RawImage>().texture.name;
    private static void ExpectLine(string text) => Require(Label("VN Line")?.text == text, "Unexpected VN line: " + Label("VN Line")?.text);

    private static void RevealForProof()
    {
        var line = Label("VN Line");
        if (line.maxVisibleCharacters < line.textInfo.characterCount)
            Click("VN Next");
    }

    private static void Click(string name, bool expectInteractable = true)
    {
        Canvas.ForceUpdateCanvases();
        var button = GameObject.Find(name)?.GetComponent<Button>();
        Require(button != null && button.IsInteractable() == expectInteractable && EventSystem.current != null,
            "Unexpected button availability: " + name);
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
        Debug.LogError("[TASK-034] FAIL " + message);
        Application.Quit(1);
        throw new InvalidOperationException(message);
    }
}
