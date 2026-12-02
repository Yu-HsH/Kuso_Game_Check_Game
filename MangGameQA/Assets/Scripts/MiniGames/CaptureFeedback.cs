using System;
using UnityEngine;

namespace MangGameQA
{
    // Shared by photo modes. Clear before rendering an evidence frame, and play only after the album accepts it.
    internal sealed class CaptureFeedback
    {
        [Serializable]
        internal sealed class Art
        {
            public Texture2D whiteFlash;
            public Texture2D shutterCorners;
            public Texture2D sparkleAtlas;
            public Texture2D toast;
            public Vector2Int sparkleGrid = new Vector2Int(3, 2);
        }

        private const float FlashSeconds = 0.12f;
        private const float CornerSeconds = 0.18f;
        private const float SparkleSeconds = 0.28f;
        private const float ToastSeconds = 0.62f;
        private const float MinimumFlashInterval = 0.50f;
        private readonly Art art;
        private readonly Font font;
        private float startedAt = float.NegativeInfinity;
        private float flashAt = float.NegativeInfinity;
        private float lastFlashAt = float.NegativeInfinity;
        private string toastText;
        private GUIStyle label;

        public CaptureFeedback(Art art, Font font) => (this.art, this.font) = (art, font);

        public static string Counter(int count, int capacity) => $"C 촬영   {count}/{capacity}";

        public void Clear()
        {
            startedAt = float.NegativeInfinity;
            flashAt = float.NegativeInfinity;
        }

        public void PlaySaved(int count, int capacity)
        {
            startedAt = Time.unscaledTime;
            toastText = $"사진 기록  {count}/{capacity}";
            flashAt = float.NegativeInfinity;
            if (CaptureFlashPreference.Strength > 0f && startedAt - lastFlashAt >= MinimumFlashInterval)
                lastFlashAt = flashAt = startedAt;
        }

        public void Draw()
        {
            float age = Time.unscaledTime - startedAt;
            if (art == null || age >= ToastSeconds || Event.current.type != EventType.Repaint)
                return;

            var originalColor = GUI.color;
            try
            {
                var screen = new Rect(0, 0, Screen.width, Screen.height);
                float scale = Mathf.Min(screen.width / 1280f, screen.height / 720f);
                float flashAge = Time.unscaledTime - flashAt;
                if (flashAge < FlashSeconds)
                {
                    const float rise = 0.025f;
                    float pulse = Mathf.Clamp01(Mathf.Min(flashAge / rise, (FlashSeconds - flashAge) / (FlashSeconds - rise)));
                    DrawTexture(screen, art.whiteFlash, pulse * 0.76f * CaptureFlashPreference.Strength);
                }

                if (age < CornerSeconds)
                    DrawTexture(screen, art.shutterCorners, Mathf.Min(1f, (CornerSeconds - age) / 0.06f));
                if (age < SparkleSeconds)
                    DrawSparkle(88f * scale, 118f * scale, scale, age / SparkleSeconds);

                float toastOpacity = Mathf.Min(1f, (ToastSeconds - age) / 0.13f);
                float width = 229f * scale;
                var toastRect = new Rect((Screen.width - width) / 2f, 21f * scale, width, 70f * scale);
                DrawTexture(toastRect, art.toast, toastOpacity);
                label ??= new GUIStyle(GUI.skin.label) { font = font, alignment = TextAnchor.MiddleLeft, fontStyle = FontStyle.Bold };
                label.fontSize = Mathf.Max(9, Mathf.RoundToInt(17f * scale));
                label.normal.textColor = new Color32(255, 247, 235, 255);
                GUI.Label(new Rect(toastRect.x + 86f * scale, toastRect.y, 135f * scale, toastRect.height), toastText, label);
            }
            finally
            {
                GUI.color = originalColor;
            }
        }

        private static void DrawTexture(Rect rect, Texture2D texture, float alpha)
        {
            GUI.color = new Color(1f, 1f, 1f, alpha);
            GUI.DrawTexture(rect, texture, ScaleMode.StretchToFill);
        }

        private void DrawSparkle(float x, float y, float scale, float progress)
        {
            int columns = art.sparkleGrid.x;
            int rows = art.sparkleGrid.y;
            int frame = Mathf.Min(columns * rows - 1, Mathf.FloorToInt(progress * columns * rows));
            float size = 48f * scale;
            var uv = new Rect((frame % columns) / (float)columns, (rows - 1 - frame / columns) / (float)rows,
                1f / columns, 1f / rows);
            GUI.color = new Color(1f, 1f, 1f, 1f - progress * 0.55f);
            GUI.DrawTextureWithTexCoords(new Rect(x, y - 12f * scale * progress, size, size), art.sparkleAtlas, uv);
        }
    }

    internal static class CaptureFlashPreference
    {
        private const string PreferenceKey = "MangGameQA.CaptureFlash";
        private enum Level { Standard, Reduced, Off }
        private static Level Current => (Level)Mathf.Clamp(PlayerPrefs.GetInt(PreferenceKey), 0, (int)Level.Off);

        public static float Strength => Current switch { Level.Reduced => 0.30f, Level.Off => 0f, _ => 1f };
        public static string Label => Current switch { Level.Reduced => "약하게", Level.Off => "끄기", _ => "기본" };

        public static void Cycle()
        {
            PlayerPrefs.SetInt(PreferenceKey, ((int)Current + 1) % 3);
            PlayerPrefs.Save();
        }
    }
}
