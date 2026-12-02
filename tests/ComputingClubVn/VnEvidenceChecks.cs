using System.Collections;
using System.IO;
using System.Reflection;
using MangGameQA;
using MangGameQA.Platformer;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

internal sealed partial class VnProbe
{
    private static object ControllerField(string name) => typeof(VnController)
        .GetField(name, BindingFlags.Instance | BindingFlags.NonPublic)
        .GetValue(FindFirstObjectByType<VnController>());

    private static EvidenceAlbum<VnController.CaptureMoment> Book() =>
        (EvidenceAlbum<VnController.CaptureMoment>)ControllerField("album");

    private static WaitUntil CaptureDone() => new WaitUntil(() => !(bool)ControllerField("capturePending"));

    private IEnumerator VerifyNormalPhotos()
    {
        var controller = FindFirstObjectByType<VnController>();
        var album = Book();
        Require(album.Photos.Count == 0, "A new inspection started with old photos.");

        yield return new WaitForEndOfFrame();
        var reference = ScreenCapture.CaptureScreenshotAsTexture();
        Require(reference != null, "No unflashed frame for the VN capture comparison.");
        Color plain = SamplePhoto(reference);
        Destroy(reference);
        yield return null;

        for (int count = 1; count <= 5; count++)
        {
            controller.RequestCapture();
            controller.RequestCapture();
            yield return CaptureDone();
            Require(album.Photos.Count == count, "A valid C request was duplicated or lost.");
            var photo = album.Photos[count - 1];
            Require(photo.Image.width == 640 && photo.Image.height == 360 &&
                photo.Evidence.CurrentChoice == "Accept" && !photo.Evidence.IsValidEvidence,
                "An ordinary VN response lacks its real image or was tagged as bug evidence.");
        }
        controller.RequestCapture();
        yield return CaptureDone();
        Require(album.Photos.Count == 5 && Label("VN Capture Count").text.Contains("5/5"),
            "The VN album did not enforce its capacity.");

        var first = ReadStoredPhoto(album.Photos[0].Image);
        var next = ReadStoredPhoto(album.Photos[1].Image);
        try
        {
            Color saved = SamplePhoto(first);
            Require(Mathf.Abs(plain.r - saved.r) < 0.04f && Mathf.Abs(plain.g - saved.g) < 0.04f &&
                Mathf.Abs(plain.b - saved.b) < 0.04f, "Stored VN photo has different colors from the clean frame.");
            Require(MatchesExceptBadge(first, next), "Flash, shutter, or toast leaked into the next VN photo.");
            File.WriteAllBytes(Path.Combine(evidence, "vn-evidence-clean-720.png"), next.EncodeToPNG());
        }
        finally
        {
            Destroy(first);
            Destroy(next);
        }
        Debug.Log("[VN Capture] PASS actual evidence pixels, one shot per input, rapid requests and five-photo limit");
    }

    private IEnumerator VerifyMemoryPhoto(bool accepted)
    {
        var controller = FindFirstObjectByType<VnController>();
        Require(!GameObject.Find("VN Next").GetComponent<Button>().IsInteractable(),
            "Memory photo test missed the six-second hold.");
        var album = Book();
        int count = album.Photos.Count;
        controller.RequestCapture();
        yield return CaptureDone();
        Require(album.Photos.Count == count + 1, "The disabled next button blocked the C action.");
        var photo = album.Photos[count];
        var moment = photo.Evidence;
        string current = accepted ? "Accept" : "Decline";
        string previous = accepted ? "Decline" : "Accept";
        Require(photo.Image != null && moment.SceneId == "ComputingClubVn" && moment.BugId == "BUG-VN-001" &&
            moment.VisibleLineId == $"Reaction.{current}.Remembered.1" && moment.CurrentChoice == current &&
            moment.PreviousChoice == previous && moment.IsValidEvidence,
            "The fully rendered memory line was not saved with its matching scene, event and choices.");
        Debug.Log($"[VN Capture] PASS real {Screen.width}x{Screen.height} memory photo while next is disabled ({previous} to {current})");
    }

    private IEnumerator OpenReview()
    {
        Click("VN Finish");
        yield return VerifySceneFade("VN Finish", "VN Album");
        Require(!GameObject.Find("VN Album Submit").GetComponent<Button>().IsInteractable() &&
            Book().SelectedCount == 0, "Review allowed submission without the player selecting a photo.");
        int count = Book().Photos.Count;
        FindFirstObjectByType<VnController>().RequestCapture();
        Require(Book().Photos.Count == count, "Review accepted a photo of the album UI.");
    }

    private IEnumerator Finish()
    {
        yield return OpenReview();
        var album = Book();
        if (album.Photos.Count == 0)
        {
            Require(GameObject.Find("VN Empty Album").GetComponent<TMPro.TMP_Text>().enabled,
                "An empty album did not explain that no photos were taken.");
            Click("VN Album Unconfirmed");
            yield return VerifyResultAndClose("미확인", "제출한 사진 없음");
            Debug.Log("[VN Capture] PASS finish with no submitted photos");
            yield break;
        }

        Click("VN Album Photo 1");
        Click("VN Album Photo 2");
        Click("VN Album Photo 3");
        Require(album.SelectedCount == 2 && !album.Photos[2].Selected &&
            GameObject.Find("VN Album Preview").GetComponent<RawImage>().texture == album.Photos[2].Image,
            "A third photo could not be previewed safely at the two-selection limit.");
        Click("VN Album Delete");
        Require(album.Photos.Count == 4 && album.SelectedCount == 2, "Deleting the preview did not free its slot.");
        yield return Screenshot("vn-album-two-selected-720.png");
        Click("VN Album Submit");
        yield return VerifyResultAndClose("증거 불일치", "사진 2장 제출");
        Debug.Log("[VN Capture] PASS photo preview, deletion, two-selection limit and unrelated submission");
    }

    private IEnumerator VerifyAdditionalInspection()
    {
        yield return OpenReview();
        var album = Book();
        Require(album.Photos.Count == 2 && album.Photos[0].Evidence.IsValidEvidence &&
            album.Photos[1].Evidence.IsValidEvidence, "Internal replay dropped or corrupted existing evidence.");
        Texture2D first = album.Photos[0].Image;
        Click("VN Album Photo 1");
        Click("VN Album Resume");
        yield return VerifySceneFade("VN Album", "VN Line");
        Require(album.Photos.Count == 2 && album.Photos[0].Image == first && album.SelectedCount == 0 &&
            ControllerField("previousChoice") == null, "Additional inspection lost photos or retained the old choice.");
        yield return ReadThroughChoice(Decline, firstVisit: true);
        yield return Ending(DeclineNormal, false, null);
        Debug.Log("[VN Capture] PASS additional inspection retained images, reset story and selection, and started normally");
    }

    private IEnumerator VerifyValidSubmission()
    {
        yield return OpenReview();
        Click("VN Album Photo 1");
        yield return Screenshot("vn-album-memory-preview-1080.png");
        Click("VN Album Submit");
        yield return VerifyResultAndClose("발견 성공", "사진 1장 제출");
        Debug.Log("[VN Capture] PASS submitted only the chosen memory photo and reset the album on return to title");
    }

    private IEnumerator VerifyResultAndClose(string title, string detail)
    {
        yield return VerifySceneFade("VN Album", "VN Review Result");
        Require(Label("VN Result Title").text == title && Label("VN Result Detail").text == detail,
            "The report did not show the approved result for the selected evidence.");
        if (evidence != null)
            yield return Screenshot($"vn-report-{Screen.height}-{((VnController.CaptureMoment[])ControllerField("submitted")).Length}.png");
        Click("VN Result Close");
        yield return VerifySceneFade("VN Review Result", "VN Start");
        Require(Book().Photos.Count == 0, "The completed inspection did not clear its session album.");
    }

    private static Color SamplePhoto(Texture2D image) => image.GetPixel(image.width / 3, image.height / 2);

    private static Texture2D ReadStoredPhoto(Texture2D image)
    {
        var request = AsyncGPUReadback.Request(image, 0);
        request.WaitForCompletion();
        Require(!request.hasError, "The GPU could not read the recorded VN image.");
        var data = request.GetData<byte>();
        int channels = data.Length / (image.width * image.height);
        Require(channels is 3 or 4, "Unexpected VN evidence texture format.");
        var copy = new Texture2D(image.width, image.height, channels == 3 ? TextureFormat.RGB24 : TextureFormat.RGBA32, false);
        copy.LoadRawTextureData(data);
        copy.Apply();
        return copy;
    }

    private static bool MatchesExceptBadge(Texture2D a, Texture2D b)
    {
        var first = a.GetPixels32();
        var next = b.GetPixels32();
        int changes = 0;
        for (int y = 0; y < a.height; y++)
        for (int x = 0; x < a.width; x++)
        {
            if (x < 0.17f * a.width && y > 0.88f * a.height)
                continue;
            int index = y * a.width + x;
            if (Mathf.Abs(first[index].r - next[index].r) > 4 ||
                Mathf.Abs(first[index].g - next[index].g) > 4 || Mathf.Abs(first[index].b - next[index].b) > 4)
                changes++;
        }
        return changes < 0.002f * first.Length;
    }
}
