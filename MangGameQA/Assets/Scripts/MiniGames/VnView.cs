using System;
using MangGameQA.Story;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MangGameQA.Platformer
{
    public sealed partial class VnView : MonoBehaviour
    {
        private static readonly Color Ink = new Color32(58, 34, 52, 255);
        private static readonly Color Cream = new Color32(255, 247, 244, 255);
        private const float SecondsPerCharacter = 0.032f;
        private const float PhotoFlashSeconds = 0.18f;

        [SerializeField] private Texture2D campus;
        [SerializeField] private Texture2D titleLogo;
        [SerializeField] private Sprite normalPortrait;
        [SerializeField] private Sprite brightSmilePortrait;
        [SerializeField] private Sprite surprisedPortrait;
        [SerializeField] private Sprite awkwardPortrait;
        [SerializeField] private Sprite shyPortrait;
        [SerializeField] private Sprite rememberedPortrait;
        [SerializeField] private Texture2D pocketCamera;
        [SerializeField] private Texture2D trashPhoto;
        [SerializeField] private Texture2D blossomPhoto;
        [SerializeField] private Texture2D photoTag;
        [SerializeField] private Texture2D photoFlash;
        [SerializeField] private Texture2D acceptCg;
        [SerializeField] private Texture2D declineCg;
        [SerializeField] private Texture2D dialoguePaper;
        [SerializeField] private Texture2D chapterCard;
        [SerializeField] private Sprite nameplate;
        [SerializeField] private Sprite primaryButton;
        [SerializeField] private Sprite secondaryButton;
        [SerializeField] private TMP_FontAsset font;

        private ScreenFade fade;
        private Func<bool> workshopFading;
        private RawImage background;
        private Image portrait;
        private OriyuPortraitMotion portraitMotion;
        private RawImage cameraProp;
        private RawImage photoCutin;
        private RectTransform photoCaption;
        private RectTransform photoFrame;
        private CanvasGroup photoOpacity;
        private RawImage storyFlash;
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
        private Button nextButton;
        private TMP_Text nextText;
        private TMP_Text recapNextText;
        private int characterCount;
        private float typingTime;
        private float advanceHoldSeconds;
        private double advanceAvailableAt;
        private float flashRemaining;
        private VnLineTransition lineTransition;
        private float transitionTime;

        internal bool IsAdvanceHeld => advanceAvailableAt > 0d;
        internal bool IsLineFullyVisible => activeText != null && activeText.maxVisibleCharacters >= characterCount;
        internal bool HasStoryFlash => storyFlash.enabled;
        private bool IsFading => fade.Busy || workshopFading();

        internal ScreenFade Initialize(Action start, Action next, Action accept, Action decline,
            Action replay, Action finish, Func<bool> isWorkshopFading)
        {
            workshopFading = isWorkshopFading;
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
            storyStage = stage;
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.anchoredPosition = Vector2.zero;
            background = Picture(stage, "VN Background", campus, 0, 0, 1600, 900);
            var portraitAnchor = FirstCaseView.Layer(stage, "VN Portrait Anchor", 746, 75, 767, 767);
            portrait = Portrait(portraitAnchor, "VN Portrait", 0, 0, 767);
            var centered = new Vector2(0.5f, 0.5f);
            var portraitRect = portrait.rectTransform;
            portraitRect.anchorMin = portraitRect.anchorMax = portraitRect.pivot = centered;
            portraitRect.anchoredPosition = Vector2.zero;
            portraitMotion = new OriyuPortraitMotion(portraitRect);
            cameraProp = Picture(stage, "VN Story Camera", pocketCamera, 1292, 468, 171, 157);
            photoFrame = FirstCaseView.Layer(stage, "VN Story Photo Frame", 154, 163, 517, 370);
            photoFrame.pivot = centered;
            photoFrame.anchoredPosition += new Vector2(258.5f, -185f);
            photoOpacity = photoFrame.gameObject.AddComponent<CanvasGroup>();
            photoOpacity.interactable = photoOpacity.blocksRaycasts = false;
            photoCutin = Picture(photoFrame, "VN Story Photo", null, 0, 0, 517, 370);
            photoCaption = FirstCaseView.Layer(photoFrame, "VN Story Photo Caption", 126, 379, 265, 45);
            Picture(photoCaption, "VN Story Photo Tag", photoTag, 0, 0, 265, 45);
            Label(photoCaption, "VN Story Photo Label", "오리유의 사진", 8, 0, 249, 45, 24, Ink,
                TextAlignmentOptions.Center);

            title = FirstCaseView.Layer(stage, "VN Title", 0, 0, 1600, 900);
            Portrait(title, "VN Title Portrait", 871, 171, 683);
            Picture(title, "VN Title Logo", titleLogo, 122, 100, 608, 237);
            Button(title, "VN Start", "게임 시작", 251, 405, 350, 82, primaryButton, start);

            dialogue = FirstCaseView.Layer(stage, "VN Dialogue", 87, 657, 1426, 213);
            Picture(dialogue, "Dialogue Paper", dialoguePaper, 0, 0, 1426, 213);
            var speakerPlate = FirstCaseView.Layer(dialogue, "VN Nameplate", 60, 7, 254, 49);
            var plateImage = speakerPlate.gameObject.AddComponent<Image>();
            plateImage.sprite = nameplate;
            plateImage.raycastTarget = false;
            speakerText = Label(speakerPlate, "VN Speaker", "", 10, 0, 234, 49, 25, Ink,
                TextAlignmentOptions.Center);
            lineText = Label(dialogue, "VN Line", "", 68, 63, 1270, 82, 33, Ink, TextAlignmentOptions.TopLeft);
            nextText = Button(dialogue, "VN Next", "다음", 1120, 139, 241, 59, primaryButton, next);
            nextButton = nextText.GetComponentInParent<Button>();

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
            storyFlash = Picture(stage, "VN Story Flash", photoFlash, 0, 0, 1600, 900);

            // The screen shade is drawn above the entire story UI within the same canvas.
            fade = canvasRoot.AddComponent<ScreenFade>();
            return fade;
        }

        internal void ShowTitle()
        {
            background.texture = campus;
            background.enabled = true;
            portrait.enabled = false;
            CompleteLineEffects();
            SetStoryVisual(null);
            Activate(title);
        }

        internal void ShowCampus()
        {
            background.texture = campus;
            background.enabled = true;
        }

        internal void ShowChoices()
        {
            CompleteLineEffects();
            nextButton.gameObject.SetActive(false);
            choices.gameObject.SetActive(true);
        }

        internal void ShowLine(string speaker, string text, bool heroinePresent, VnLineCue cue,
            string visual, bool flash, float holdSeconds)
        {
            CompleteLineEffects();
            Activate(dialogue);
            nextButton.gameObject.SetActive(true);
            speakerText.text = speaker;
            portrait.enabled = heroinePresent;
            portrait.sprite = cue.Expression switch
            {
                OriyuExpression.BrightSmile => brightSmilePortrait,
                OriyuExpression.Surprised => surprisedPortrait,
                OriyuExpression.Awkward => awkwardPortrait,
                OriyuExpression.Shy => shyPortrait,
                OriyuExpression.MemoryBlank => rememberedPortrait,
                _ => normalPortrait
            };
            bool frozen = cue.Expression == OriyuExpression.MemoryBlank;
            SetStoryVisual(frozen ? null : visual);
            if (heroinePresent && !frozen)
            {
                portraitMotion.Play(cue.Reaction);
                lineTransition = cue.Transition;
                ApplyLineTransition(0f);
            }
            if (flash && !frozen && CaptureFlashPreference.Strength > 0f)
            {
                flashRemaining = PhotoFlashSeconds;
                storyFlash.color = WithAlpha(CaptureFlashPreference.Strength);
                storyFlash.enabled = true;
            }
            BeginTyping(lineText, nextText, text, holdSeconds);
        }

        internal void ShowEnding(bool accepted)
        {
            CompleteLineEffects();
            background.texture = accepted ? acceptCg : declineCg;
            portrait.enabled = false;
            SetStoryVisual(null);
        }

        internal void ShowRecap(string text)
        {
            CompleteLineEffects();
            background.enabled = false;
            portrait.enabled = false;
            Activate(recap);
            BeginTyping(recapText, recapNextText, text);
        }

        internal void ShowComplete() => Activate(complete);

        private void SetStoryVisual(string visual)
        {
            cameraProp.enabled = visual == "camera";
            photoCutin.texture = visual switch
            {
                "trash" => trashPhoto,
                "blossom" => blossomPhoto,
                _ => null
            };
            photoCutin.enabled = photoCutin.texture != null;
            photoCaption.gameObject.SetActive(photoCutin.enabled);
        }

        private void CompleteLineEffects()
        {
            portraitMotion.Reset();
            lineTransition = VnLineTransition.None;
            transitionTime = 0f;
            portrait.color = cameraProp.color = Color.white;
            photoFrame.localScale = Vector3.one;
            photoOpacity.alpha = 1f;
            flashRemaining = 0f;
            storyFlash.enabled = false;
        }

        private void ApplyLineTransition(float progress)
        {
            float ease = 1f - Mathf.Pow(1f - progress, 3f);
            switch (lineTransition)
            {
                case VnLineTransition.PortraitEntrance:
                    portrait.color = cameraProp.color = WithAlpha(ease);
                    break;
                case VnLineTransition.PhotoPop:
                    float scale = progress <= 0.55f
                        ? Mathf.SmoothStep(0.92f, 1.03f, progress / 0.55f)
                        : Mathf.SmoothStep(1.03f, 1f, Mathf.InverseLerp(0.55f, 1f, progress));
                    photoFrame.localScale = Vector3.one * scale;
                    photoOpacity.alpha = ease;
                    break;
                case VnLineTransition.PhotoFade:
                    photoOpacity.alpha = ease;
                    break;
            }
        }

        private void Activate(RectTransform active)
        {
            activeText = null;
            advanceAvailableAt = 0d;
            nextButton.interactable = true;
            title.gameObject.SetActive(active == title);
            dialogue.gameObject.SetActive(active == dialogue);
            choices.gameObject.SetActive(false);
            recap.gameObject.SetActive(active == recap);
            complete.gameObject.SetActive(active == complete);
            review.gameObject.SetActive(active == review);
            reviewResult.gameObject.SetActive(active == reviewResult);
            captureBadge.gameObject.SetActive(active == dialogue || active == recap);
        }

        private void BeginTyping(TMP_Text text, TMP_Text button, string value, float holdSeconds = 0f)
        {
            activeText = text;
            activeButton = button;
            typingTime = 0f;
            advanceHoldSeconds = holdSeconds;
            text.text = value;
            text.maxVisibleCharacters = 0;
            text.ForceMeshUpdate();
            characterCount = text.textInfo.characterCount;
            button.text = "전체 표시";
            if (characterCount == 0)
                FinishTyping();
        }

        private void Update()
        {
            if (fade == null || IsFading)
                return;
            float delta = Time.unscaledDeltaTime;
            portraitMotion.Tick(delta);
            if (lineTransition != VnLineTransition.None)
            {
                transitionTime += delta;
                float duration = lineTransition switch
                {
                    VnLineTransition.PortraitEntrance => 0.32f,
                    VnLineTransition.PhotoPop => 0.34f,
                    _ => 0.35f
                };
                float progress = Mathf.Clamp01(transitionTime / duration);
                ApplyLineTransition(progress);
                if (progress >= 1f)
                    lineTransition = VnLineTransition.None;
            }
            if (storyFlash.enabled)
            {
                flashRemaining = Mathf.Max(0f, flashRemaining - delta);
                storyFlash.color = WithAlpha(flashRemaining / PhotoFlashSeconds * CaptureFlashPreference.Strength);
                storyFlash.enabled = flashRemaining > 0f;
            }
            if (IsAdvanceHeld && Time.unscaledTimeAsDouble >= advanceAvailableAt)
            {
                advanceAvailableAt = 0d;
                nextButton.interactable = true;
            }
            if (activeText == null || activeText.maxVisibleCharacters >= characterCount)
                return;

            typingTime += delta;
            int visible = Mathf.Min(Mathf.FloorToInt(typingTime / SecondsPerCharacter), characterCount);
            if (visible != activeText.maxVisibleCharacters)
                activeText.maxVisibleCharacters = visible;
            if (visible == characterCount)
                FinishTyping();
        }

        internal bool CompleteTyping()
        {
            if (activeText == null || activeText.maxVisibleCharacters >= characterCount)
                return false;
            activeText.maxVisibleCharacters = characterCount;
            FinishTyping();
            CompleteLineEffects();
            return true;
        }

        private void FinishTyping()
        {
            activeButton.text = "다음";
            if (advanceHoldSeconds <= 0f)
                return;

            advanceAvailableAt = Time.unscaledTimeAsDouble + advanceHoldSeconds;
            nextButton.interactable = false;
        }

        private Image Portrait(Transform parent, string name, float x, float y, float size)
        {
            var image = FirstCaseView.Layer(parent, name, x, y, size, size).gameObject.AddComponent<Image>();
            image.sprite = normalPortrait;
            image.raycastTarget = false;
            return image;
        }

        private static Color WithAlpha(float alpha) => new Color(1f, 1f, 1f, alpha);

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
                if (!IsFading)
                    action();
            });
            return Label(rect, name + " Text", caption, 12, 0, w - 24, h, 27, Ink, TextAlignmentOptions.Center);
        }
    }
}
