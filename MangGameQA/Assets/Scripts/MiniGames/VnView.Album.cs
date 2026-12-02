using System;
using MangGameQA.Story;
using TMPro;
using UnityEngine;
using Album = MangGameQA.EvidenceAlbum<MangGameQA.Platformer.VnController.CaptureMoment>;

namespace MangGameQA.Platformer
{
    public sealed partial class VnView
    {
        private RectTransform storyStage;
        private RectTransform captureBadge;
        private RectTransform review;
        private RectTransform reviewResult;
        private TMP_Text captureCount;
        private TMP_Text resultTitle;
        private TMP_Text resultDetail;
        private InspectionAlbumView<VnController.CaptureMoment> albumView;

        internal void InitializeReview(Album evidence, Action resume, Action submit, Action unconfirmed, Action title)
        {
            captureBadge = FirstCaseView.Surface(storyStage, "VN Capture Badge", 30, 23, 206, 48, Cream);
            captureCount = Label(captureBadge, "VN Capture Count", "", 10, 0, 186, 48, 24, Ink,
                TextAlignmentOptions.Center);

            albumView = new InspectionAlbumView<VnController.CaptureMoment>(storyStage, "VN", evidence, font,
                primaryButton, secondaryButton, () => IsFading, resume, submit, unconfirmed);
            review = albumView.Root;

            reviewResult = FirstCaseView.Surface(storyStage, "VN Review Result", 380, 235, 840, 430, Cream);
            Label(reviewResult, "VN Result Header", "검수 결과", 60, 32, 720, 60, 34, Ink, TextAlignmentOptions.Center);
            resultTitle = Label(reviewResult, "VN Result Title", "", 55, 107, 730, 81, 55, Ink, TextAlignmentOptions.Center);
            resultDetail = Label(reviewResult, "VN Result Detail", "", 55, 203, 730, 56, 31, Ink, TextAlignmentOptions.Center);
            Button(reviewResult, "VN Result Close", "타이틀로", 245, 302, 350, 78, primaryButton, title);
        }

        internal void UpdateCaptureCount(int count) => captureCount.text = CaptureFeedback.Counter(count, Album.Capacity);

        internal void ShowAlbum()
        {
            Activate(review);
            albumView.Open();
        }

        internal void ShowReviewResult(VnController.ReviewResult result, int submittedCount)
        {
            resultTitle.text = result switch
            {
                VnController.ReviewResult.Success => "발견 성공",
                VnController.ReviewResult.Wrong => "증거 불일치",
                _ => "미확인"
            };
            resultDetail.text = submittedCount == 0 ? "제출한 사진 없음" : $"사진 {submittedCount}장 제출";
            Activate(reviewResult);
        }
    }
}
