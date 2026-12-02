using System;
using MangGameQA.Story;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MangGameQA
{
    // Displays either inspection's photos. The caller owns capture and result evaluation.
    internal sealed class InspectionAlbumView<T>
    {
        private static readonly Color Ink = new Color32(58, 34, 52, 255);
        private static readonly Color Cream = new Color32(255, 247, 244, 255);
        private static readonly Color SelectedPhoto = new Color32(201, 77, 123, 255);
        private static readonly Color PhotoBacking = new Color32(88, 61, 78, 255);

        private readonly EvidenceAlbum<T> album;
        private readonly TMP_FontAsset font;
        private readonly Func<bool> isFading;
        private readonly RawImage preview;
        private readonly TMP_Text previewTitle;
        private readonly TMP_Text emptyAlbum;
        private readonly TMP_Text selectionCount;
        private readonly TMP_Text submitCaption;
        private readonly Button deletePhoto;
        private readonly Button submitPhoto;
        private readonly PhotoSlot[] slots = new PhotoSlot[EvidenceAlbum<T>.Capacity];
        private int previewIndex;

        public RectTransform Root { get; }

        private sealed class PhotoSlot
        {
            public Button Button { get; }
            public RawImage Image { get; }
            public TMP_Text Label { get; }

            public PhotoSlot(Button button, RawImage image, TMP_Text label) =>
                (Button, Image, Label) = (button, image, label);
        }

        public InspectionAlbumView(RectTransform stage, string prefix, EvidenceAlbum<T> evidence,
            TMP_FontAsset font, Sprite primaryButton, Sprite secondaryButton, Func<bool> isFading,
            Action resume, Action submit, Action unconfirmed)
        {
            album = evidence;
            this.font = font;
            this.isFading = isFading;
            Root = Panel(stage, prefix + " Album", 70, 40, 1460, 820, Cream);
            Label(Root, prefix + " Album Title", "검수 앨범", 48, 23, 300, 61, 47, Ink);
            var previewBox = Panel(Root, "Preview Backing", 48, 106, 833, 469, PhotoBacking);
            preview = FittedPhoto(previewBox, prefix + " Album Preview");
            emptyAlbum = Label(previewBox, prefix + " Empty Album", "촬영한 사진이 없습니다", 42, 186, 749, 97, 32,
                Cream, TextAlignmentOptions.Center);
            previewTitle = Label(Root, prefix + " Preview Title", "", 945, 119, 436, 61, 37, Ink);
            selectionCount = Label(Root, prefix + " Selection Count", "", 945, 187, 436, 40, 25, Ink);
            Label(Root, "Selection Hint", "사진을 클릭해 제출할 1~2장을 고르세요.", 945, 235, 436, 58, 25, Ink);
            deletePhoto = CreateButton(prefix + " Album Delete", "이 사진 삭제", 304, 62, secondaryButton, DeletePreview);
            submitPhoto = CreateButton(prefix + " Album Submit", "", 392, 71, primaryButton, submit);
            submitCaption = submitPhoto.GetComponentInChildren<TMP_Text>(true);
            CreateButton(prefix + " Album Resume", "추가 검수", 478, 61, secondaryButton, resume);
            CreateButton(prefix + " Album Unconfirmed", "미확인", 551, 61, secondaryButton, unconfirmed);

            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                var card = FirstCaseView.Layer(Root, $"{prefix} Album Photo {i + 1}", 48 + i * 266, 638, 248, 153);
                var frame = Panel(card, "Photo Border", 0, 0, 248, 137, PhotoBacking);
                var button = card.gameObject.AddComponent<Button>();
                button.targetGraphic = frame.GetComponent<Image>();
                button.navigation = new Navigation { mode = Navigation.Mode.None };
                button.onClick.AddListener(() => SelectPreview(index));
                var inner = FirstCaseView.Layer(frame, "Photo Inset", 4, 4, 240, 129);
                var image = FittedPhoto(inner, "Thumbnail");
                var label = Label(card, "Photo Label", "", 0, 137, 248, 35, 22, Ink, TextAlignmentOptions.Center);
                slots[index] = new PhotoSlot(button, image, label);
            }
        }

        public void Open()
        {
            album.ClearSelection();
            previewIndex = album.Photos.Count - 1;
            Refresh();
        }

        private void SelectPreview(int index)
        {
            if (isFading() || index >= album.Photos.Count)
                return;

            previewIndex = index;
            album.ToggleSelection(index);
            Refresh();
        }

        private void DeletePreview()
        {
            if (previewIndex < 0)
                return;

            album.Delete(previewIndex);
            previewIndex = Mathf.Min(previewIndex, album.Photos.Count - 1);
            Refresh();
        }

        private void Refresh()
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
            selectionCount.text = $"보관 {album.Photos.Count}/{EvidenceAlbum<T>.Capacity} · 선택 {album.SelectedCount}/{EvidenceAlbum<T>.SubmissionLimit}";
            deletePhoto.interactable = shown != null;
            submitCaption.text = album.SelectedCount == 0 ? "사진 제출" : $"{album.SelectedCount}장 제출";
            submitPhoto.interactable = album.SelectedCount > 0;
        }

        private Button CreateButton(string name, string text, float y, float height, Sprite sprite, Action click)
        {
            var rect = FirstCaseView.Layer(Root, name, 945, y, 327, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                if (!isFading())
                    click();
            });
            Label(rect, name + " Text", text, 18, 0, 291, height, 28, Ink, TextAlignmentOptions.Center);
            return button;
        }

        private TMP_Text Label(Transform parent, string name, string text, float x, float y, float w, float h,
            float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var label = FirstCaseView.Layer(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.color = color;
            label.alignment = alignment;
            label.raycastTarget = false;
            return label;
        }

        private static RectTransform Panel(Transform parent, string name, float x, float y, float w, float h, Color color)
        {
            var rect = FirstCaseView.Layer(parent, name, x, y, w, h);
            rect.gameObject.AddComponent<Image>().color = color;
            return rect;
        }

        private static RawImage FittedPhoto(Transform parent, string name)
        {
            var rect = FirstCaseView.Layer(parent, name, 0, 0, 1, 1);
            var image = rect.gameObject.AddComponent<RawImage>();
            image.raycastTarget = false;
            rect.gameObject.AddComponent<AspectRatioFitter>().aspectMode = AspectRatioFitter.AspectMode.FitInParent;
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
