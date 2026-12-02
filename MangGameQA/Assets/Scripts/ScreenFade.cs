using System;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;

namespace MangGameQA
{
    // Draws on its host canvas. The shared instance also survives additive scene loads.
    internal sealed class ScreenFade : MonoBehaviour
    {
        private const float HalfSeconds = 0.30f;
        private static ScreenFade current;
        private Image shade;
        private bool acrossScenes;

        public bool Busy { get; private set; }
        public float Opacity { get; private set; }

        public static ScreenFade GetOrCreate()
        {
            if (current == null)
            {
                var root = new GameObject("Screen Fade", typeof(Canvas), typeof(GraphicRaycaster));
                DontDestroyOnLoad(root);
                var canvas = root.GetComponent<Canvas>();
                canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                canvas.sortingOrder = short.MaxValue;
                current = root.AddComponent<ScreenFade>();
                current.acrossScenes = true;
            }
            return current;
        }

        private void Awake()
        {
            shade = new GameObject("Fade Shade", typeof(Image)).GetComponent<Image>();
            var rect = shade.rectTransform;
            rect.SetParent(transform, false);
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            shade.gameObject.SetActive(false);
        }

        public void Run(Action change, float halfSeconds = HalfSeconds, float blackHoldSeconds = 0f)
            => Run(Apply(change), halfSeconds, blackHoldSeconds);

        // The persistent fade must cover both the outgoing and the newly activated scene.
        private void OnGUI()
        {
            if (!acrossScenes || !Busy || Event.current.type != EventType.Repaint)
                return;

            Color color = GUI.color;
            var matrix = GUI.matrix;
            int depth = GUI.depth;
            try
            {
                GUI.depth = -1000;
                GUI.matrix = Matrix4x4.identity;
                GUI.color = new Color(0f, 0f, 0f, Opacity);
                GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            }
            finally
            {
                GUI.color = color;
                GUI.matrix = matrix;
                GUI.depth = depth;
            }
        }

        public void Run(IEnumerator change) => Run(change, HalfSeconds, 0f);

        private void Run(IEnumerator change, float halfSeconds, float blackHoldSeconds)
        {
            if (Busy)
                return;

            Busy = true;
            StartCoroutine(Transition(change, halfSeconds, blackHoldSeconds));
        }

        private IEnumerator Transition(IEnumerator change, float halfSeconds, float blackHoldSeconds)
        {
            SetOpacity(0f);
            shade.transform.SetAsLastSibling();
            shade.gameObject.SetActive(true);
            try
            {
                yield return Ramp(0f, 1f, halfSeconds);
                yield return null;
                yield return change;
                if (blackHoldSeconds > 0f)
                    yield return new WaitForSecondsRealtime(blackHoldSeconds);
                yield return Ramp(1f, 0f, halfSeconds);
            }
            finally
            {
                shade.gameObject.SetActive(false);
                SetOpacity(0f);
                Busy = false;
            }
        }

        private IEnumerator Ramp(float from, float to, float seconds)
        {
            float start = Time.unscaledTime;
            float fraction;
            do
            {
                fraction = Mathf.Clamp01((Time.unscaledTime - start) / seconds);
                SetOpacity(Mathf.Lerp(from, to, fraction));
                yield return null;
            } while (fraction < 1f);
        }

        private void SetOpacity(float opacity)
        {
            Opacity = opacity;
            shade.color = new Color(0f, 0f, 0f, acrossScenes ? 0f : opacity);
        }

        private static IEnumerator Apply(Action change)
        {
            change();
            yield break;
        }
    }
}
