using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MangGameQA.Story
{
    public sealed class FirstCaseView : MonoBehaviour
    {
        internal const string InspectionGuide =
            "게임을 플레이하며 이상한 부분이 있는지 살펴보세요. 수상한 장면은 C 키로 찍어두세요.";
        private const float SecondsPerCharacter = 0.032f;

        private static readonly Color Ink = new Color32(53, 37, 54, 255);
        private static readonly Color Paper = new Color32(255, 247, 227, 255);
        private static readonly Color Peach = new Color32(249, 196, 169, 255);
        private static readonly Color Lavender = new Color32(235, 222, 241, 255);
        private static readonly Color MutedInk = new Color32(100, 75, 99, 255);
        private static readonly Color Gold = new Color32(244, 213, 157, 255);

        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Button buttonPrefab;
        [SerializeField] private Texture2D office;
        [SerializeField] private Texture2D titleArtwork;
        [SerializeField] private Sprite titleButtonArtwork;
        [SerializeField] private Texture2D chief;
        [SerializeField] private Texture2D inspector;
        [SerializeField] private Texture2D developer;
        [SerializeField] private Texture2D developerBPortrait;
        [SerializeField] private Sprite dialoguePaper;
        [SerializeField] private Sprite nameplate;
        [SerializeField] private Sprite casePaper;

        private RectTransform dialogue;
        private RectTransform desk;
        private RectTransform header;
        private RectTransform stage;
        private RectTransform briefingNote;
        private ScreenFade fade;
        private RawImage portrait;
        private GameObject portraitCard;
        private TMP_Text pageTitle;
        private TMP_Text nameText;
        private TMP_Text lineText;
        private TMP_Text actionText;
        private TMP_Text notice;
        private TMP_Text saveNotice;
        private TMP_Text done;
        private TMP_Text firstResult;
        private TMP_Text secondStatus;
        private TMP_Text secondResult;
        private Button firstAssignment;
        private Button secondAssignment;
        private int characterCount;
        private float typingTime;
        private string dialogueAction;

        internal Texture2D TitleArtwork => titleArtwork;
        internal Sprite TitleButtonArtwork => titleButtonArtwork;

        internal RectTransform Initialize(ScreenFade transition, Action advance, Action openFirstAssignment,
            Action openSecondAssignment, Action showTitle)
        {
            fade = transition;
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var camera = new GameObject("Workshop Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Ink;
            camera.cullingMask = 0;

            var input = new GameObject("Workshop Input", typeof(EventSystem), typeof(StandaloneInputModule));
            input.transform.SetParent(transform, false);
            input.GetComponent<EventSystem>().sendNavigationEvents = false;

            stage = Layer(transform, "Workshop Stage", 0, 0, 1600, 900);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.anchoredPosition = Vector2.zero;

            var backdrop = Layer(stage, "Office Background", 0, 0, 1600, 900).gameObject.AddComponent<RawImage>();
            backdrop.texture = office;
            // Crop the board's printed caption while retaining the office illustration at 16:9.
            backdrop.uvRect = new Rect(0.24f, 0.02f, 0.70f, 0.70f);
            backdrop.raycastTarget = false;
            Surface(stage, "Backdrop Tint", 0, 0, 1600, 900, new Color(0.20f, 0.12f, 0.20f, 0.12f));

            var headerPaper = PaperPanel(stage, "Workshop Header", 48, 30, 1504, 88, Paper);
            header = (RectTransform)headerPaper.parent;
            Label(headerPaper, "Game Title", "망겜 검수반", 26, 12, 500, 56, 40, true);
            Surface(headerPaper, "Stage Accent", 1049, 21, 4, 41, Gold);
            pageTitle = Label(headerPaper, "Stage Title", "1일차", 1070, 12, 403, 56, 29, true,
                TextAlignmentOptions.MidlineRight);
            saveNotice = Label(headerPaper, "Workshop Save Notice", "", 530, 12, 509, 56, 23, true);
            saveNotice.color = new Color32(145, 49, 49, 255);

            dialogue = Layer(stage, "Dialogue", 0, 0, 1600, 900);
            var pictureFrame = PaperPanel(dialogue, "Speaker Portrait", 74, 158, 428, 499, Paper);
            portraitCard = pictureFrame.parent.gameObject;
            Surface(pictureFrame, "Portrait Mat", 13, 13, 396, 467, Peach);
            portrait = Layer(pictureFrame, "Character Art", 25, 46, 372, 364).gameObject.AddComponent<RawImage>();
            portrait.raycastTarget = false;

            var caption = Layer(dialogue, "Dialogue Card", 536, 515, 1009, 320);
            Surface(caption, "Dialogue Paper", 0, 0, 1009, 320, Color.white, dialoguePaper);
            Surface(caption, "Speaker Tab", 43, 2, 248, 58, Color.white, nameplate);
            nameText = Label(caption, "Speaker Name", "", 59, 9, 215, 43, 28, true, TextAlignmentOptions.Midline);
            lineText = Label(caption, "Dialogue Text", "", 58, 85, 886, 138, 36, false, TextAlignmentOptions.TopLeft);
            lineText.enableAutoSizing = true;
            lineText.fontSizeMin = 30;
            lineText.fontSizeMax = 36;
            lineText.richText = true;
            var next = ButtonAt(caption, "Continue Dialogue", 729, 232, 224, 60, advance);
            actionText = next.GetComponentInChildren<TMP_Text>();
            notice = Label(caption, "Load Error", "", 58, 232, 641, 56, 23, false);
            notice.color = new Color32(145, 49, 49, 255);

            briefingNote = Layer(dialogue, "Briefing Note", 1100, 160, 408, 232);
            var memo = PaperPanel(briefingNote, "Briefing Paper", 0, 0, 408, 232, Paper);
            Surface(memo, "Briefing Accent", 0, 0, 404, 7, Gold);
            Label(memo, "Briefing Heading", "검수 안내", 28, 24, 348, 38, 28, true);
            Label(memo, "Inspection Guide", InspectionGuide, 28, 78, 348, 126, 25, false,
                TextAlignmentOptions.TopLeft);

            desk = Layer(stage, "Assignments", 190, 207, 1220, 515);
            var deskPaper = PaperPanel(desk, "Assignments Paper", 0, 0, 1220, 515, Paper);
            Label(deskPaper, "Assignments Heading", "오늘의 의뢰", 49, 26, 1100, 74, 40, true);
            var first = AssignmentCard(deskPaper, "First Assignment", 46, "첫 의뢰", "슈퍼 머쉬룸 브라더스", "버섯 플랫포머", Peach);
            firstAssignment = ButtonAt(first, "Open First Assignment", 34, 242, 332, 72, openFirstAssignment);
            firstAssignment.GetComponentInChildren<TMP_Text>().text = "검수 의뢰 열기";
            done = Label(first, "First Assignment Status", "검수 완료", 39, 241, 420, 49, 30, true);
            firstResult = Label(first, "First Assignment Result", "", 40, 291, 455, 37, 23, false);

            var second = AssignmentCard(deskPaper, "Second Assignment", 628, "두 번째 의뢰", "첫사랑은 테스트 중!",
                "연애 시뮬레이션", Lavender);
            secondAssignment = ButtonAt(second, "Open Second Assignment", 34, 242, 332, 72, openSecondAssignment);
            secondAssignment.GetComponentInChildren<TMP_Text>().text = "검수 의뢰 열기";
            secondStatus = Label(second, "Second Assignment Status", "", 39, 241, 455, 49, 30, true);
            secondResult = Label(second, "Second Assignment Result", "", 40, 291, 455, 37, 23, false);
            var titleButton = ButtonAt(desk, "Return to Title", 868, 535, 352, 60, showTitle);
            titleButton.GetComponentInChildren<TMP_Text>().text = "타이틀로";
            return stage;
        }

        internal void ShowDialogue(FirstCaseStory.Line line, bool showingThought, string heading, string action, bool brief)
        {
            header.gameObject.SetActive(true);
            desk.gameObject.SetActive(false);
            dialogue.gameObject.SetActive(true);
            briefingNote.gameObject.SetActive(brief);
            pageTitle.text = "1일차  ·  " + heading;
            notice.text = "";
            string speaker = showingThought ? "QA" : line.speaker;
            nameText.text = showingThought ? "QA 속마음" : speaker switch
            {
                "A" => "개발자 A",
                "B" => "개발자 B",
                _ => speaker
            };
            lineText.text = showingThought ? line.thought : line.text;
            lineText.color = showingThought ? MutedInk : Ink;
            lineText.fontStyle = showingThought ? FontStyles.Italic : FontStyles.Normal;
            dialogueAction = action;
            typingTime = 0f;
            lineText.maxVisibleCharacters = 0;
            lineText.ForceMeshUpdate();
            characterCount = lineText.textInfo.characterCount;
            actionText.text = characterCount > 0 ? "전체 표시" : action;

            var (image, crop) = speaker switch
            {
                "대표" => (chief, new Rect(0.302f, 0.659f, 0.298f, 0.340f)),
                "QA" => (inspector, new Rect(0.317f, 0.532f, 0.315f, 0.419f)),
                "B" => (developerBPortrait, new Rect(0f, 0f, 1f, 1f)),
                _ => (developer, new Rect(0.739f, 0.534f, 0.259f, 0.416f))
            };
            portrait.texture = image;
            portraitCard.SetActive(image != null);
            if (image == null)
                return;

            portrait.uvRect = crop;
            float aspect = crop.width * image.width / (crop.height * image.height);
            float height = Mathf.Min(407, 370 / aspect);
            float width = height * aspect;
            var rect = portrait.rectTransform;
            rect.anchoredPosition = new Vector2((424 - width) / 2, -(495 - height) / 2);
            rect.sizeDelta = new Vector2(width, height);
        }

        private void Update()
        {
            if (lineText == null || !dialogue.gameObject.activeSelf || fade.Busy ||
                lineText.maxVisibleCharacters >= characterCount)
                return;

            typingTime += Time.unscaledDeltaTime;
            int visible = Mathf.Min(Mathf.FloorToInt(typingTime / SecondsPerCharacter), characterCount);
            if (visible > lineText.maxVisibleCharacters)
                lineText.maxVisibleCharacters = visible;
            if (visible == characterCount)
                actionText.text = dialogueAction;
        }

        internal bool CompleteTyping()
        {
            if (lineText.maxVisibleCharacters >= characterCount)
                return false;

            lineText.maxVisibleCharacters = characterCount;
            actionText.text = dialogueAction;
            return true;
        }

        internal void ShowDesk(FirstCaseOutcome? first, FirstCaseOutcome? second)
        {
            header.gameObject.SetActive(true);
            dialogue.gameObject.SetActive(false);
            desk.gameObject.SetActive(true);
            pageTitle.text = "1일차  ·  작업실";
            firstAssignment.gameObject.SetActive(!first.HasValue);
            done.gameObject.SetActive(first.HasValue);
            firstResult.text = ResultLabel(first);

            bool canOpenSecond = first.HasValue && !second.HasValue;
            secondAssignment.gameObject.SetActive(canOpenSecond);
            secondStatus.gameObject.SetActive(!canOpenSecond);
            secondStatus.text = second.HasValue ? "검수 완료" : "첫 의뢰 완료 후 열림";
            secondResult.text = ResultLabel(second);
        }

        private static string ResultLabel(FirstCaseOutcome? result) => result switch
        {
            FirstCaseOutcome.Success => "발견 성공",
            FirstCaseOutcome.Wrong => "증거 불일치",
            FirstCaseOutcome.None => "미확인",
            _ => ""
        };

        internal void ShowNotice(string message) => notice.text = message;

        internal void ShowTitle()
        {
            header.gameObject.SetActive(false);
            desk.gameObject.SetActive(false);
            dialogue.gameObject.SetActive(false);
        }

        internal void ShowSaveError(bool failed) =>
            saveNotice.text = failed ? "진행 기록을 저장할 수 없습니다." : "";

        private RectTransform AssignmentCard(Transform parent, string name, float x,
            string order, string title, string genre, Color accent)
        {
            var card = Layer(parent, name, x, 114, 534, 354);
            Surface(card, "Assignment Paper", 0, 0, 534, 354, Color.white, casePaper);
            Surface(card, "Assignment Accent", 37, 39, 177, 47, accent);
            Label(card, "Assignment Order", order, 47, 39, 158, 47, 23, true, TextAlignmentOptions.Midline);
            Label(card, "Assignment Title", title, 37, 101, 461, 77, 36, true);
            Label(card, "Assignment Genre", genre, 40, 178, 455, 43, 25, false).color = MutedInk;
            return card;
        }

        internal Button ButtonAt(Transform parent, string name, float x, float y, float width, float height, Action click)
        {
            var button = Instantiate(buttonPrefab, parent);
            button.name = name;
            Place((RectTransform)button.transform, x, y, width, height);
            button.onClick.AddListener(() =>
            {
                if (!fade.Busy)
                    click();
            });
            return button;
        }

        internal TMP_Text Label(Transform parent, string name, string value, float x, float y,
            float width, float height, float size, bool bold, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var rect = Layer(parent, name, x, y, width, height);
            var label = rect.gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = value;
            label.fontSize = size;
            label.fontStyle = bold ? FontStyles.Bold : FontStyles.Normal;
            label.color = Ink;
            label.alignment = alignment;
            label.richText = false;
            label.raycastTarget = false;
            return label;
        }

        internal static RectTransform PaperPanel(Transform parent, string name, float x, float y,
            float width, float height, Color color)
        {
            var border = Surface(parent, name, x, y, width, height, Ink);
            return Surface(border, name + " Fill", 2, 2, width - 4, height - 4, color);
        }

        internal static RectTransform Surface(Transform parent, string name, float x, float y,
            float width, float height, Color color, Sprite sprite = null)
        {
            var rect = Layer(parent, name, x, y, width, height);
            var image = rect.gameObject.AddComponent<Image>();
            image.color = color;
            image.sprite = sprite;
            image.raycastTarget = false;
            return rect;
        }

        internal static RectTransform Layer(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            Place(rect, x, y, width, height);
            return rect;
        }

        private static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0, 1);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
        }
    }
}
