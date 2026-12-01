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
        private static readonly Color Peach = new Color32(249, 196, 169, 255);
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
            var card = FirstCaseView.PaperPanel(root, "Title Paper", 100, 105, 640, 690, Paper);
            FirstCaseView.Surface(card, "Title Accent", 44, 48, 10, 82, Peach);
            view.Label(card, "Title Heading", "망겜 검수반", 78, 37, 501, 107, 70, true);
            main = FirstCaseView.Layer(card, "Title Actions", 42, 165, 552, 468);
            AddButton(view, main, "Title New Game", "새로하기", 0, SelectNew);
            continueButton = AddButton(view, main, "Title Continue", "이어하기", 86, Continue);
            continueStatus = view.Label(main, "Continue Status", "", 4, 155, 544, 58, 25, false);
            AddButton(view, main, "Title Settings", "설정", 225, ShowSettings);
            AddButton(view, main, "Title Quit", "종료", 311, Application.Quit);
            errorText = view.Label(main, "Title Save Error", "", 4, 391, 544, 66, 25, true);
            errorText.color = new Color32(145, 49, 49, 255);

            confirmation = FirstCaseView.Layer(card, "New Game Confirmation", 42, 170, 552, 430);
            view.Label(confirmation, "Confirm New Heading", "새로 시작할까요?", 0, 2, 552, 92, 44, true);
            view.Label(confirmation, "Confirm New Message", "이전 저장이 새 진행으로 바뀝니다.",
                0, 99, 552, 70, 28, false);
            AddButton(view, confirmation, "Title Confirm New", "새로 시작", 213, StartNew);
            AddButton(view, confirmation, "Title Cancel New", "취소", 301, () => ShowPanel(main));

            settings = FirstCaseView.Layer(card, "Title Display Settings", 42, 164, 552, 465);
            view.Label(settings, "Display Settings Heading", "화면 설정", 0, 0, 552, 70, 44, true);
            modeText = AddButton(view, settings, "Title Display Mode", "", 97, () =>
            {
                display.ToggleMode();
                RefreshSettings();
            }).GetComponentInChildren<TMP_Text>();
            sizeButton = AddButton(view, settings, "Title Window Size", "", 185, () =>
            {
                display.NextWindowSize();
                RefreshSettings();
            });
            sizeText = sizeButton.GetComponentInChildren<TMP_Text>();
            AddButton(view, settings, "Title Close Settings", "뒤로", 323, () => ShowPanel(main));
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
            Hide();
            begin(arrival);
        }

        private void Continue()
        {
            RefreshSave();
            if (savedProgress == null)
                return;
            Hide();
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
            var button = view.ButtonAt(parent, name, 0, y, 552, 70, click);
            button.GetComponentInChildren<TMP_Text>().text = text;
            return button;
        }
    }
}
