using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace MangGameQA.Platformer
{
    public sealed class M1Opening : MonoBehaviour
    {
        [SerializeField] private Texture2D artwork;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Sprite startNormal;
        [SerializeField] private Sprite startHover;
        [SerializeField] private Sprite startPressed;
        [SerializeField] private Sprite startDisabled;

        private GameObject canvasRoot;
        internal TMP_FontAsset Font => font;

        internal void Initialize(Action start)
        {
            canvasRoot = new GameObject("M1 Opening Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
            canvasRoot.transform.SetParent(transform, false);
            canvasRoot.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
            var scaler = canvasRoot.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1600, 900);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;

            var input = new GameObject("M1 Opening Input", typeof(EventSystem), typeof(StandaloneInputModule));
            input.transform.SetParent(canvasRoot.transform, false);
            input.GetComponent<EventSystem>().sendNavigationEvents = false;

            var backing = Rect(canvasRoot.transform, "Opening Backing", 0, 0, 0, 0).gameObject.AddComponent<Image>();
            backing.rectTransform.anchorMin = Vector2.zero;
            backing.rectTransform.anchorMax = Vector2.one;
            backing.rectTransform.offsetMin = backing.rectTransform.offsetMax = Vector2.zero;
            backing.color = new Color32(22, 24, 46, 255);
            backing.raycastTarget = false;

            var stage = Rect(canvasRoot.transform, "M1 Opening Stage", 0, 0, 1600, 900);
            stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(0.5f, 0.5f);
            stage.anchoredPosition = Vector2.zero;
            var picture = Rect(stage, "M1 Opening Artwork", 0, 0, 1600, 900).gameObject.AddComponent<RawImage>();
            picture.texture = artwork;
            picture.raycastTarget = false;

            var buttonRect = Rect(stage, "M1 Game Start", 584, 620, 432, 118);
            var image = buttonRect.gameObject.AddComponent<Image>();
            image.sprite = startNormal;
            var button = buttonRect.gameObject.AddComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.SpriteSwap;
            button.spriteState = new SpriteState
            {
                highlightedSprite = startHover,
                pressedSprite = startPressed,
                selectedSprite = startHover,
                disabledSprite = startDisabled
            };
            button.navigation = new Navigation { mode = Navigation.Mode.None };
            button.onClick.AddListener(() => start());
            Label(buttonRect, "Start Text", "게임 시작", 44f, new Color32(44, 34, 69, 255));

            var help = Rect(stage, "M1 Controls", 376, 790, 848, 62);
            var helpPanel = help.gameObject.AddComponent<Image>();
            helpPanel.color = new Color32(34, 28, 58, 244);
            helpPanel.raycastTarget = false;
            Label(help, "Controls Text", "A/D · 방향키 이동    Space 점프    C 촬영    R 재시작", 25f,
                new Color32(255, 247, 218, 255));
        }

        internal void Hide() => canvasRoot.SetActive(false);

        private void Label(RectTransform parent, string name, string text, float size, Color color)
        {
            var label = Rect(parent, name, 0, 0, parent.sizeDelta.x, parent.sizeDelta.y)
                .gameObject.AddComponent<TextMeshProUGUI>();
            label.font = font;
            label.text = text;
            label.fontSize = size;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.color = color;
            label.raycastTarget = false;
        }

        private static RectTransform Rect(Transform parent, string name, float x, float y, float width, float height)
        {
            var rect = (RectTransform)new GameObject(name, typeof(RectTransform)).transform;
            rect.SetParent(parent, false);
            rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return rect;
        }
    }
}
