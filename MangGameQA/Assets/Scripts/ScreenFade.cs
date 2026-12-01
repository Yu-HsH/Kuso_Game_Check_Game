using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MangGameQA
{
    // One overlay survives the additive M1 load and its later unload.
    internal sealed class ScreenFade : MonoBehaviour
    {
        private const float HalfSeconds = 0.30f;
        private static ScreenFade current;
        private Image shade;
        private bool useImmediateMode;

        public bool Busy { get; private set; }
        public float Opacity { get; private set; }

        public static ScreenFade GetOrCreate()
        {
            if (current == null)
                current = new GameObject("Screen Fade", typeof(Canvas), typeof(GraphicRaycaster))
                    .AddComponent<ScreenFade>();
            return current;
        }

        private void Awake()
        {
            DontDestroyOnLoad(gameObject);
            var canvas = GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = short.MaxValue;
            shade = new GameObject("Fade Shade", typeof(Image)).GetComponent<Image>();
            var rect = shade.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            shade.gameObject.SetActive(false);
        }

        public void Run(Action change) => Run(Apply(change));

        public void UseImmediateMode(bool active)
        {
            useImmediateMode = active;
            UpdateShade();
        }

        // M1's IMGUI is drawn above the screen-space Canvas. Draw its shade after the HUD.
        public void DrawImmediateShade()
        {
            if (!Busy || Event.current.type != EventType.Repaint)
                return;

            Color original = GUI.color;
            GUI.color = new Color(0f, 0f, 0f, Opacity);
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = original;
        }

        public void Run(IEnumerator change)
        {
            if (Busy)
                return;

            Busy = true;
            StartCoroutine(Transition(change));
        }

        private IEnumerator Transition(IEnumerator change)
        {
            SetOpacity(0f);
            shade.gameObject.SetActive(true);
            try
            {
                yield return Ramp(0f, 1f);
                yield return null;
                yield return change;
                yield return Ramp(1f, 0f);
            }
            finally
            {
                shade.gameObject.SetActive(false);
                SetOpacity(0f);
                Busy = false;
            }
        }

        private IEnumerator Ramp(float from, float to)
        {
            float start = Time.unscaledTime;
            float fraction;
            do
            {
                fraction = Mathf.Clamp01((Time.unscaledTime - start) / HalfSeconds);
                SetOpacity(Mathf.Lerp(from, to, fraction));
                yield return null;
            } while (fraction < 1f);
        }

        private void SetOpacity(float opacity)
        {
            Opacity = opacity;
            UpdateShade();
        }

        private void UpdateShade() => shade.color = new Color(0f, 0f, 0f, useImmediateMode ? 0f : Opacity);

        private static IEnumerator Apply(Action change)
        {
            change();
            yield break;
        }
    }
}
