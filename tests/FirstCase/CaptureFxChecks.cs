using System.Collections;
using System.IO;
using System.Reflection;
using MangGameQA;
using MangGameQA.Platformer;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class Task017WindowsProbe
{
    private IEnumerator CheckCaptureFeedback(M1Platformer player, M1Run run, M1EvidenceAlbum album)
    {
        var feedback = (CaptureFeedback)GetField(player, "captureFeedback");
        Require(album.Photos.Count == 0 && CaptureFlashPreference.Strength == 1f,
            "Capture FX test requires a fresh album and standard flash.");

        yield return new WaitForEndOfFrame();
        var plainFrame = ScreenCapture.CaptureScreenshotAsTexture();
        Require(plainFrame != null, "No unflashed reference frame.");
        float unflashedRed = CaptureLumaSample(plainFrame);
        Destroy(plainFrame);
        yield return null;
        int requestedTick = run.ElapsedTicks;
        // Two requests in the same frame still run the same one-shot coroutine used by the C key.
        RequestPhoto(player);
        RequestPhoto(player);
        Require(album.Photos.Count == 0 && !FeedbackStarted(feedback), "Feedback ran before the evidence save.");
        yield return CaptureFinished(player);
        Require(album.Photos.Count == 1 && FeedbackStarted(feedback), "One accepted request did not save once.");
        int firstTick = album.Photos[0].Evidence.CaptureTick;
        Require(firstTick >= requestedTick && firstTick <= run.ElapsedTicks &&
            album.Photos[0].Evidence.Attempt == run.Attempt && album.Photos[0].Evidence.SpeedMultiplier == run.SpeedMultiplier,
            "Capture metadata was invalid.");

        yield return new WaitForEndOfFrame();
        Texture2D flashedFrame = ScreenCapture.CaptureScreenshotAsTexture();
        Require(flashedFrame != null, "No rendered screen after the first save.");
        float shownRed = CaptureLumaSample(flashedFrame);
        File.WriteAllBytes(Path.Combine(proofDirectory, $"m1-capture-flash-{Screen.height}.png"), flashedFrame.EncodeToPNG());
        Destroy(flashedFrame);

        // Request the next capture while the prior feedback is still running, then compare the actual album pixels.
        yield return null;
        Require(Time.unscaledTime - FeedbackStart(feedback) < 0.62f, "Previous feedback already ended.");
        RequestPhoto(player);
        yield return CaptureFinished(player);
        Require(album.Photos.Count == 2 && album.Photos[1].Evidence.CaptureTick >= firstTick &&
            float.IsNegativeInfinity(FeedbackFlash(feedback)), "Rapid capture lost evidence or retriggered the flash.");
        var first = ReadPhoto(album.Photos[0].Image);
        var second = ReadPhoto(album.Photos[1].Image);
        try
        {
            Require(shownRed - unflashedRed > 0.04f,
                $"No visible flash was rendered after storage ({unflashedRed:F3} to {shownRed:F3}).");
            Require(Mathf.Abs(CaptureLumaSample(first) - unflashedRed) <= 0.025f,
                $"Stored colors differ from the unflashed framebuffer ({unflashedRed:F3} vs {CaptureLumaSample(first):F3}).");
            Require(UnchangedExceptCounter(first, second), "A capture effect leaked into the next evidence image.");
            File.WriteAllBytes(Path.Combine(proofDirectory, $"m1-evidence-clean-{Screen.height}.png"), second.EncodeToPNG());
        }
        finally
        {
            Destroy(first);
            Destroy(second);
        }
        yield return Screenshot($"m1-capture-feedback-{Screen.height}.png");

        for (int count = 3; count <= M1EvidenceAlbum.Capacity; count++)
        {
            RequestPhoto(player);
            yield return CaptureFinished(player);
            Require(album.Photos.Count == count && FeedbackStarted(feedback),
                "A rapid request did not add exactly one photo.");
        }
        RequestPhoto(player);
        Require(album.Photos.Count == M1EvidenceAlbum.Capacity && !FeedbackStarted(feedback),
            "A full album displayed success or accepted an extra photo.");

        // Fill the last slot between the request and readback to exercise the album's rejection path.
        album.Delete(M1EvidenceAlbum.Capacity - 1);
        RequestPhoto(player);
        Require((bool)GetField(player, "capturePending"), "The failure test did not start a real readback.");
        var lastSlot = new Texture2D(2, 2);
        Require(album.TryAdd(lastSlot, new M1EvidenceAlbum.Moment(run)), "The rejection fixture could not fill its slot.");
        yield return CaptureFinished(player);
        Require(album.Photos.Count == M1EvidenceAlbum.Capacity && !FeedbackStarted(feedback) &&
            album.Photos[M1EvidenceAlbum.Capacity - 1].Image == lastSlot,
            "A rejected write displayed success or replaced album evidence.");

        album.Dispose();
        CaptureFlashPreference.Cycle();
        Require(Mathf.Approximately(CaptureFlashPreference.Strength, 0.30f), "Reduced flash strength was lost.");
        CaptureFlashPreference.Cycle();
        yield return new WaitForSecondsRealtime(0.52f);
        RequestPhoto(player);
        yield return CaptureFinished(player);
        Require(album.Photos.Count == 1 && FeedbackStarted(feedback) && float.IsNegativeInfinity(FeedbackFlash(feedback)),
            "Flash Off disabled the photo or still started a white pulse.");
        CaptureFlashPreference.Cycle();
        album.Dispose();
        feedback.Clear();
        Debug.Log($"[Capture FX] PASS saved pixels exclude feedback, rapid input, rejected write, cap and flash settings {Screen.width}x{Screen.height}");
    }

    private static void RequestPhoto(M1Platformer player) =>
        player.StartCoroutine((IEnumerator)InvokePlayer(player, "Capture"));

    private static WaitUntil CaptureFinished(M1Platformer player) =>
        new WaitUntil(() => !(bool)GetField(player, "capturePending"));

    private static bool FeedbackStarted(CaptureFeedback feedback) => !float.IsNegativeInfinity(FeedbackStart(feedback));
    private static float FeedbackStart(CaptureFeedback feedback) =>
        (float)typeof(CaptureFeedback).GetField("startedAt", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(feedback);

    private static float FeedbackFlash(CaptureFeedback feedback) =>
        (float)typeof(CaptureFeedback).GetField("flashAt", BindingFlags.NonPublic | BindingFlags.Instance).GetValue(feedback);

    private static float CaptureLumaSample(Texture2D frame) =>
        frame.GetPixel((int)(frame.width * 0.24f), (int)(frame.height * 0.896f)).r;

    private static Texture2D ReadPhoto(Texture2D photo)
    {
        // Read the album texture bytes without a second shader pass or color-space conversion.
        var readback = AsyncGPUReadback.Request(photo, 0);
        readback.WaitForCompletion();
        Require(!readback.hasError, "GPU could not read the album texture.");
        var pixels = readback.GetData<byte>();
        int channels = pixels.Length / (photo.width * photo.height);
        Require(channels is 3 or 4, "Unexpected format for stored photo: " + photo.graphicsFormat);
        var format = channels == 3 ? TextureFormat.RGB24 : TextureFormat.RGBA32;
        var readable = new Texture2D(photo.width, photo.height, format, false);
        readable.LoadRawTextureData(pixels);
        readable.Apply();
        return readable;
    }

    private static bool UnchangedExceptCounter(Texture2D before, Texture2D after)
    {
        if (before.width != after.width || before.height != after.height)
            return false;
        Color32[] first = before.GetPixels32();
        Color32[] second = after.GetPixels32();
        int changed = 0;
        for (int y = 0; y < before.height; y++)
        for (int x = 0; x < before.width; x++)
        {
            if (x > before.width * 0.80f && y > before.height * 0.85f)
                continue; // The ordinary HUD counter reads 0/5 before frame one and 1/5 before frame two.
            int i = y * before.width + x;
            if (Mathf.Abs(first[i].r - second[i].r) > 4 || Mathf.Abs(first[i].g - second[i].g) > 4 ||
                Mathf.Abs(first[i].b - second[i].b) > 4)
                changed++;
        }
        return changed < 0.002f * first.Length;
    }
}
