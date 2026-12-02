using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace MangGameQA.Story
{
    // Shares the workshop canvas, artwork and input system. Each menu shows one panel at a time.
    internal sealed class FirstCaseTitle
    {
        private static readonly Color Paper = new Color32(255, 247, 227, 255);
        private const float ButtonWidth = 350f;
        private const float ButtonHeight = 72f;
        private readonly RectTransform root;
        private readonly RectTransform main;
        private readonly RectTransform confirmation;
        private readonly RectTransform settings;
        private readonly Button continueButton;
        private readonly Button sizeButton;
        private readonly TMP_Text continueStatus;
        private readonly TMP_Text errorText;
        private readonly TMP_Text modeText;
        private readonly TMP_Text sizeText;
        private readonly TMP_Text flashText;
        private readonly WorkshopDisplay display;
        private readonly WorkshopSave save;
        private readonly Action<WorkshopProgress> begin;
        private WorkshopProgress savedProgress;
        private WorkshopSaveStatus status;
        private bool writeFailed;

        public FirstCaseTitle(FirstCaseView view, Transform parent, WorkshopSave save,
            WorkshopDisplay display, Action<WorkshopProgress> begin)
        {
            this.save = save;
            this.display = display;
            this.begin = begin;
            root = FirstCaseView.Layer(parent, "Title Menu", 0, 0, 1600, 900);
            if (view.TitleArtwork != null)
            {
                var art = FirstCaseView.Layer(root, "Title Artwork", 0, 0, 1600, 900).gameObject.AddComponent<RawImage>();
                art.texture = view.TitleArtwork;
                art.raycastTarget = false;
            }
            else
            {
                FirstCaseView.Surface(root, "Title Menu Board", 1074, 396, 440, 430,
                    new Color32(40, 26, 67, 255));
                view.Label(root, "Title Heading", "망겜 검수반", 550, 145, 500, 100, 66, true,
                    TextAlignmentOptions.Center).color = Paper;
            }

            // The delivered background masks the original painted menu in this right-hand area.
            var menu = FirstCaseView.Layer(root, "Title Button Layer", 1116, 410, ButtonWidth, 412);
            main = FirstCaseView.Layer(menu, "Title Actions", 0, 0, ButtonWidth, 412);
            AddButton(view, main, "Title New Game", "새로하기", 0, SelectNew);
            continueButton = AddButton(view, main, "Title Continue", "이어하기", 98, Continue);
            continueStatus = MenuLabel(view, main, "Continue Status", "", 170, 24, 18);
            AddButton(view, main, "Title Settings", "설정", 196, ShowSettings);
            AddButton(view, main, "Title Quit", "종료", 294, Application.Quit);
            errorText = MenuLabel(view, main, "Title Save Error", "", 370, 39, 17);
            errorText.color = new Color32(255, 190, 201, 255);

            confirmation = FirstCaseView.Layer(menu, "New Game Confirmation", 0, 0, ButtonWidth, 412);
            MenuLabel(view, confirmation, "Confirm New Heading", "새로 시작할까요?", 18, 74, 31);
            MenuLabel(view, confirmation, "Confirm New Message", "이전 저장이 새 진행으로 바뀝니다.", 91, 67, 23);
            AddButton(view, confirmation, "Title Confirm New", "새로 시작", 213, StartNew);
            AddButton(view, confirmation, "Title Cancel New", "취소", 301, () => ShowPanel(main));

            settings = FirstCaseView.Layer(menu, "Title Display Settings", 0, 0, ButtonWidth, 412);
            MenuLabel(view, settings, "Display Settings Heading", "화면 설정", 0, 70, 33);
            modeText = AddButton(view, settings, "Title Display Mode", "", 78, () =>
            {
                display.ToggleMode();
                RefreshSettings();
            }).GetComponentInChildren<TMP_Text>();
            sizeButton = AddButton(view, settings, "Title Window Size", "", 158, () =>
            {
                display.NextWindowSize();
                RefreshSettings();
            });
            sizeText = sizeButton.GetComponentInChildren<TMP_Text>();
            flashText = AddButton(view, settings, "Title Flash", "", 238, () =>
            {
                CaptureFlashPreference.Cycle();
                RefreshSettings();
            }).GetComponentInChildren<TMP_Text>();
            AddButton(view, settings, "Title Close Settings", "뒤로", 329, () => ShowPanel(main));
        }

        public void Show()
        {
            root.gameObject.SetActive(true);
            RefreshSave();
            ShowPanel(main);
        }

        public void Hide() => root.gameObject.SetActive(false);

        private void RefreshSave()
        {
            status = save.Read(out savedProgress);
            continueButton.interactable = status == WorkshopSaveStatus.Ready;
            continueStatus.text = status switch
            {
                WorkshopSaveStatus.Ready => "",
                WorkshopSaveStatus.Damaged => "저장 기록이 손상되었거나 지원되지 않습니다.",
                WorkshopSaveStatus.Unavailable => "지금은 저장 기록을 읽을 수 없습니다.",
                _ => "저장된 진행 기록이 없습니다."
            };
            errorText.text = writeFailed ? "저장할 수 없습니다. 이전 저장은 유지됩니다." : "";
        }

        private void SelectNew()
        {
            RefreshSave();
            if (status == WorkshopSaveStatus.Missing)
                StartNew();
            else
                ShowPanel(confirmation);
        }

        private void StartNew()
        {
            var arrival = WorkshopProgress.At(WorkshopCheckpoint.Arrival);
            writeFailed = !save.Write(arrival);
            if (writeFailed)
            {
                RefreshSave();
                ShowPanel(main);
                return;
            }
            begin(arrival);
        }

        private void Continue()
        {
            RefreshSave();
            if (savedProgress == null)
                return;
            begin(savedProgress);
        }

        private void ShowSettings()
        {
            RefreshSettings();
            ShowPanel(settings);
        }

        private void RefreshSettings()
        {
            modeText.text = display.Windowed ? "화면 모드   창 모드" : "화면 모드   무테 전체 화면";
            var size = display.Windowed ? display.WindowSize : display.DesktopSize;
            sizeText.text = $"해상도   {size.x} × {size.y}";
            sizeButton.interactable = display.Windowed;
            flashText.text = $"촬영 플래시   {CaptureFlashPreference.Label}";
        }

        private void ShowPanel(RectTransform panel)
        {
            main.gameObject.SetActive(panel == main);
            confirmation.gameObject.SetActive(panel == confirmation);
            settings.gameObject.SetActive(panel == settings);
        }

        private static Button AddButton(FirstCaseView view, Transform parent,
            string name, string text, float y, Action click)
        {
            var button = view.ButtonAt(parent, name, 0, y, ButtonWidth, ButtonHeight, click);
            if (view.TitleButtonArtwork != null)
            {
                button.image.sprite = view.TitleButtonArtwork;
                button.image.type = Image.Type.Simple;
            }
            var label = button.GetComponentInChildren<TMP_Text>();
            label.text = text;
            label.fontSizeMax = 28;
            return button;
        }

        private static TMP_Text MenuLabel(FirstCaseView view, Transform parent, string name, string text,
            float y, float height, float size)
        {
            var label = view.Label(parent, name, text, 0, y, ButtonWidth, height, size, false,
                TextAlignmentOptions.Center);
            label.color = Paper;
            label.enableAutoSizing = true;
            label.fontSizeMin = size - 3f;
            label.fontSizeMax = size;
            return label;
        }
    }
}
