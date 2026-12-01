using System;
using MangGameQA.Story;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MangGameQA.Platformer
{
    public sealed class VnView : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(58, 34, 52, 255);
        private static readonly Color Cream = new Color32(255, 247, 244, 255);
        private const float SecondsPerCharacter = 0.032f;

        [SerializeField] private Texture2D campus;
        [SerializeField] private Texture2D normalPortrait;
        [SerializeField] private Texture2D rememberedPortrait;
        [SerializeField] private Texture2D acceptCg;
        [SerializeField] private Texture2D declineCg;
        [SerializeField] private Texture2D dialoguePaper;
        [SerializeField] private Texture2D chapterCard;
        [SerializeField] private Sprite primaryButton;
        [SerializeField] private Sprite secondaryButton;
        [SerializeField] private TMP_FontAsset font;

        private ScreenFade fade;
        private RawImage background;
        private RawImage portrait;
        private RectTransform title;
        private RectTransform dialogue;
        private RectTransform choices;
        private RectTransform recap;
        private RectTransform complete;
        private TMP_Text speakerText;
        private TMP_Text lineText;
        private TMP_Text recapText;
        private TMP_Text activeText;
        private TMP_Text activeButton;
        private TMP_Text nextText;
        private TMP_Text recapNextText;
        private int characterCount;
        private float typingTime;

        internal void Initialize(ScreenFade transition, Action start, Action next, Action accept, Action decline,
            Action replay, Action finish)
        {
            fade = transition;
            var camera = new GameObject("VN Camera", typeof(Camera)).GetComponent<Camera>();
            camera.transform.SetParent(transform, false);
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.black;
            camera.cullingMask = 0;

            var canvasRoot = new GameObject("VN Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var input = new GameObject("VN Input", typeof(EventSystem), typeof(StandaloneInputModule));
            input.transform.SetParent(transform, false);
            input.GetComponent<EventSystem>().sendNavigationEvents = false;

            var backing = new GameObject("VN Black Backing", typeof(Image)).GetComponent<Image>();
            backing.rectTransform.SetParent(canvasRoot.transform, false);
            backing.rectTransform.anchorMin = Vector2.zero;
            backing.rectTransform.anchorMax = Vector2.one;
            backing.rectTransform.offsetMin = backing.rectTransform.offsetMax = Vector2.zero;
            backing.color = Color.black;
            backing.raycastTarget = false;

            var stage = FirstCaseView.Layer(canvasRoot.transform, "VN Stage", 0, 0, 1600, 900);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.anchoredPosition = Vector2.zero;
            background = Picture(stage, "VN Background", campus, 0, 0, 1600, 900);
            portrait = Picture(stage, "VN Portrait", normalPortrait, 330, 0, 940, 705);

            title = FirstCaseView.Layer(stage, "VN Title", 270, 350, 1060, 300);
            Picture(title, "Title Card", chapterCard, 0, 0, 1060, 300);
            Label(title, "VN Title Text", "두근두근 컴공부", 50, 40, 960, 108, 61, Ink, TextAlignmentOptions.Center);
            Button(title, "VN Start", "게임 시작", 347, 173, 366, 82, primaryButton, start);

            dialogue = FirstCaseView.Layer(stage, "VN Dialogue", 87, 657, 1426, 213);
            Picture(dialogue, "Dialogue Paper", dialoguePaper, 0, 0, 1426, 213);
            speakerText = Label(dialogue, "VN Speaker", "", 68, 11, 620, 40, 24, Ink);
            lineText = Label(dialogue, "VN Line", "", 68, 62, 1270, 75, 34, Ink, TextAlignmentOptions.TopLeft);
            nextText = Button(dialogue, "VN Next", "다음", 1120, 139, 241, 59, primaryButton, next);

            choices = FirstCaseView.Layer(stage, "VN Choices", 505, 427, 590, 184);
            Button(choices, "VN Accept", "좋아, 같이 가자", 0, 0, 590, 78, primaryButton, accept);
            Button(choices, "VN Decline", "미안, 오늘은 어려워", 0, 106, 590, 78, secondaryButton, decline);

            recap = FirstCaseView.Layer(stage, "VN Recap", 182, 285, 1236, 355);
            recapText = Label(recap, "VN Recap Text", "", 20, 0, 1196, 213, 37, Cream, TextAlignmentOptions.Center);
            recapNextText = Button(recap, "VN Recap Next", "다음", 485, 263, 266, 69, secondaryButton, next);

            complete = FirstCaseView.Layer(stage, "VN Complete", 240, 280, 1120, 310);
            Picture(complete, "Chapter Card", chapterCard, 0, 0, 1120, 310);
            Label(complete, "VN Chapter Title", "챕터 1 클리어", 50, 33, 1020, 105, 58, Ink, TextAlignmentOptions.Center);
            Button(complete, "VN Replay", "처음부터 다시", 203, 179, 332, 78, secondaryButton, replay);
            Button(complete, "VN Finish", "검수 마치기", 585, 179, 332, 78, primaryButton, finish);
        }

        internal void ShowTitle()
        {
            ShowCampus();
            Activate(title);
        }

        internal void ShowCampus()
        {
            background.texture = campus;
            background.enabled = true;
            portrait.texture = normalPortrait;
            portrait.enabled = true;
        }

        internal void ShowChoices()
        {
            nextText.transform.parent.gameObject.SetActive(false);
            choices.gameObject.SetActive(true);
        }

        internal void ShowLine(string speaker, string text, bool showMemoryPortrait)
        {
            Activate(dialogue);
            nextText.transform.parent.gameObject.SetActive(true);
            speakerText.text = speaker;
            if (portrait.enabled)
                portrait.texture = showMemoryPortrait ? rememberedPortrait : normalPortrait;
            BeginTyping(lineText, nextText, text);
        }

        internal void ShowEnding(bool accepted)
        {
            background.texture = accepted ? acceptCg : declineCg;
            portrait.enabled = false;
        }

        internal void ShowRecap(string text)
        {
            background.enabled = false;
            portrait.enabled = false;
            Activate(recap);
            BeginTyping(recapText, recapNextText, text);
        }

        internal void ShowComplete() => Activate(complete);

        private void Activate(RectTransform active)
        {
            activeText = null;
            title.gameObject.SetActive(active == title);
            dialogue.gameObject.SetActive(active == dialogue);
            choices.gameObject.SetActive(false);
            recap.gameObject.SetActive(active == recap);
            complete.gameObject.SetActive(active == complete);
        }

        private void BeginTyping(TMP_Text text, TMP_Text button, string value)
        {
            activeText = text;
            activeButton = button;
            typingTime = 0f;
            text.text = value;
            text.maxVisibleCharacters = 0;
            text.ForceMeshUpdate();
            characterCount = text.textInfo.characterCount;
            button.text = "전체 표시";
        }

        private void Update()
        {
            if (activeText == null || fade.Busy || activeText.maxVisibleCharacters >= characterCount)
                return;

            typingTime += Time.unscaledDeltaTime;
            int visible = Mathf.Min(Mathf.FloorToInt(typingTime / SecondsPerCharacter), characterCount);
            if (visible != activeText.maxVisibleCharacters)
                activeText.maxVisibleCharacters = visible;
            if (visible == characterCount)
                activeButton.text = "다음";
        }

        internal bool CompleteTyping()
        {
            if (activeText == null || activeText.maxVisibleCharacters >= characterCount)
                return false;
            activeText.maxVisibleCharacters = characterCount;
            activeButton.text = "다음";
            return true;
        }

        private static RawImage Picture(Transform parent, string name, Texture2D texture,
            float x, float y, float w, float h)
        {
            var image = FirstCaseView.Layer(parent, name, x, y, w, h).gameObject.AddComponent<RawImage>();
            image.texture = texture;
            image.raycastTarget = false;
            return image;
        }

        private TMP_Text Label(Transform parent, string name, string value, float x, float y, float w, float h,
            float size, Color color, TextAlignmentOptions alignment = TextAlignmentOptions.MidlineLeft)
        {
            var label = FirstCaseView.Layer(parent, name, x, y, w, h).gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = value;
            label.color = color;
            label.alignment = alignment;
            label.fontSize = size;
            label.enableAutoSizing = true;
            label.fontSizeMin = size * 0.8f;
            label.fontSizeMax = size;
            label.raycastTarget = false;
            return label;
        }

        private TMP_Text Button(Transform parent, string name, string caption, float x, float y, float w, float h,
            Sprite sprite, Action action)
        {
            var rect = FirstCaseView.Layer(parent, name, x, y, w, h);
            var image = rect.gameObject.AddComponent<Image>();
            image.sprite = sprite;
            var button = rect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() =>
            {
                if (!fade.Busy)
                    action();
            });
            return Label(rect, name + " Text", caption, 12, 0, w - 24, h, 27, Ink, TextAlignmentOptions.Center);
        }
    }
}
