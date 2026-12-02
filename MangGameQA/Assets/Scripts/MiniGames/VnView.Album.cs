using System;
using MangGameQA.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Album = MangGameQA.EvidenceAlbum<MangGameQA.Platformer.VnController.CaptureMoment>;

namespace MangGameQA.Platformer
{
    public sealed partial class VnView
    {
        private static readonly Color SelectedPhoto = new Color32(201, 77, 123, 255);
        private static readonly Color PhotoBacking = new Color32(88, 61, 78, 255);

        private RectTransform storyStage;
        private RectTransform captureBadge;
        private RectTransform review;
        private RectTransform reviewResult;
        private TMP_Text captureCount;
        private TMP_Text previewTitle;
        private TMP_Text emptyAlbum;
        private TMP_Text selectionCount;
        private TMP_Text submitCaption;
        private TMP_Text resultTitle;
        private TMP_Text resultDetail;
        private RawImage preview;
        private Button deletePhoto;
        private Button submitPhoto;
        private Album album;
        private PhotoSlot[] slots;
        private int previewIndex;

        private sealed class PhotoSlot
        {
            public Button Button { get; }
            public RawImage Image { get; }
            public TMP_Text Label { get; }

            public PhotoSlot(Button button, RawImage image, TMP_Text label) =>
                (Button, Image, Label) = (button, image, label);
        }

        internal void InitializeReview(Album evidence, Action resume, Action submit, Action unconfirmed, Action title)
        {
            album = evidence;
            captureBadge = ReviewPanel(storyStage, "VN Capture Badge", 30, 23, 206, 48, Cream);
            captureCount = Label(captureBadge, "VN Capture Count", "", 10, 0, 186, 48, 24, Ink,
                TextAlignmentOptions.Center);

            review = ReviewPanel(storyStage, "VN Album", 70, 40, 1460, 820, Cream);
            Label(review, "VN Album Title", "검수 앨범", 48, 23, 300, 61, 47, Ink);
            var previewBox = ReviewPanel(review, "VN Preview Backing", 48, 106, 833, 469, PhotoBacking);
            preview = FittedPhoto(previewBox, "VN Album Preview");
            emptyAlbum = Label(previewBox, "VN Empty Album", "촬영한 사진이 없습니다", 42, 186, 749, 97, 32, Cream,
                TextAlignmentOptions.Center);
            previewTitle = Label(review, "VN Preview Title", "", 945, 119, 436, 61, 37, Ink);
            selectionCount = Label(review, "VN Selection Count", "", 945, 187, 436, 40, 25, Ink);
            Label(review, "VN Selection Hint", "사진을 클릭해 제출할 1~2장을 고르세요.", 945, 235, 436, 58, 25, Ink);
            deletePhoto = Button(review, "VN Album Delete", "이 사진 삭제", 945, 304, 327, 62, secondaryButton,
                DeletePreview).GetComponentInParent<Button>();
            submitCaption = Button(review, "VN Album Submit", "", 945, 392, 327, 71, primaryButton, submit);
            submitPhoto = submitCaption.GetComponentInParent<Button>();
            Button(review, "VN Album Resume", "추가 검수", 945, 478, 327, 61, secondaryButton, resume);
            Button(review, "VN Album Unconfirmed", "미확인", 945, 551, 327, 61, secondaryButton, unconfirmed);

            slots = new PhotoSlot[Album.Capacity];
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                var card = FirstCaseView.Layer(review, $"VN Album Photo {i + 1}", 48 + i * 266, 638, 248, 153);
                var frame = ReviewPanel(card, "Photo Border", 0, 0, 248, 137, PhotoBacking);
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = frame.GetComponent<Image>();
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() =>
                {
                    if (!fade.Busy && index < album.Photos.Count)
                    {
                        previewIndex = index;
                        album.ToggleSelection(index);
                        RefreshReview();
                    }
                });
                var inner = FirstCaseView.Layer(frame, "Photo Inset", 4, 4, 240, 129);
                var image = FittedPhoto(inner, "Thumbnail");
                var label = Label(card, "Photo Label", "", 0, 137, 248, 35, 22, Ink, TextAlignmentOptions.Center);
                slots[index] = new PhotoSlot(button, image, label);
            }

            reviewResult = ReviewPanel(storyStage, "VN Review Result", 380, 235, 840, 430, Cream);
            Label(reviewResult, "VN Result Header", "검수 결과", 60, 32, 720, 60, 34, Ink, TextAlignmentOptions.Center);
            resultTitle = Label(reviewResult, "VN Result Title", "", 55, 107, 730, 81, 55, Ink, TextAlignmentOptions.Center);
            resultDetail = Label(reviewResult, "VN Result Detail", "", 55, 203, 730, 56, 31, Ink, TextAlignmentOptions.Center);
            Button(reviewResult, "VN Result Close", "타이틀로", 245, 302, 350, 78, primaryButton, title);
        }

        internal void UpdateCaptureCount(int count) =>
            captureCount.text = $"C 촬영   {count}/{Album.Capacity}";

        internal void ShowAlbum()
        {
            album.ClearSelection();
            previewIndex = album.Photos.Count - 1;
            RefreshReview();
            Activate(review);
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

        private void DeletePreview()
        {
            if (previewIndex < 0)
                return;

            album.Delete(previewIndex);
            previewIndex = Mathf.Min(previewIndex, album.Photos.Count - 1);
            UpdateCaptureCount(album.Photos.Count);
            RefreshReview();
        }

        private void RefreshReview()
        {
            for (int i = 0; i < slots.Length; i++)
            {
                var slot = slots[i];
                var photo = i < album.Photos.Count ? album.Photos[i] : null;
                slot.Button.gameObject.SetActive(photo != null);
                SetPhoto(slot.Image, photo?.Image);
                if (photo == null)
                    continue;
                slot.Button.targetGraphic.color = photo.Selected ? SelectedPhoto : PhotoBacking;
                slot.Label.text = photo.Selected ? $"사진 {i + 1} · 선택" : $"사진 {i + 1}";
            }

            var shown = previewIndex >= 0 ? album.Photos[previewIndex] : null;
            SetPhoto(preview, shown?.Image);
            emptyAlbum.enabled = shown == null;
            previewTitle.text = shown != null ? $"미리보기 · 사진 {previewIndex + 1}" : "미리보기";
            selectionCount.text = $"보관 {album.Photos.Count}/{Album.Capacity} · 선택 {album.SelectedCount}/{Album.SubmissionLimit}";
            deletePhoto.interactable = shown != null;
            submitCaption.text = album.SelectedCount == 0 ? "사진 제출" : $"{album.SelectedCount}장 제출";
            submitPhoto.interactable = album.SelectedCount > 0;
        }

        private static RectTransform ReviewPanel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rect = FirstCaseView.Layer(parent, name, x, y, w, h);
            rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }

        private static RawImage FittedPhoto(Transform parent, string name)
        {
            var image = Picture(parent, name, null, 0, 0, 1, 1);
            image.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            return image;
        }

        private static void SetPhoto(RawImage image, Texture2D photo)
        {
            image.texture = photo;
            image.enabled = photo != null;
            if (photo != null)
                image.GetComponent<AspectRatioFitter>().aspectRatio = (float)photo.width / photo.height;
        }
    }
}
