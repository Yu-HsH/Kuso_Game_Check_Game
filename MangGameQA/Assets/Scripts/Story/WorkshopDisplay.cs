using System.Collections.Generic;
using UnityEngine;

namespace MangGameQA.Story
{
    internal sealed class WorkshopDisplay
    {
        private const string WindowedKey = "Workshop.Windowed";
        private const string WidthKey = "Workshop.WindowWidth";
        private readonly List<Vector2Int> windowSizes = new List<Vector2Int>(3);
        private int sizeIndex;

        public bool Windowed { get; private set; }
        public Vector2Int WindowSize => windowSizes[sizeIndex];
        public Vector2Int DesktopSize { get; }

        public WorkshopDisplay()
        {
            var monitor = Screen.mainWindowDisplayInfo;
            DesktopSize = monitor.width > 0 && monitor.height > 0
                ? new Vector2Int(monitor.width, monitor.height)
                : new Vector2Int(Display.main.systemWidth, Display.main.systemHeight);
            int availableWidth = Mathf.FloorToInt(DesktopSize.x * 0.90f);
            int availableHeight = Mathf.FloorToInt(DesktopSize.y * 0.90f);
            foreach (int width in new[] { 1280, 1600, 1920 })
            {
                int height = width * 9 / 16;
                if (width <= availableWidth && height <= availableHeight)
                    windowSizes.Add(new Vector2Int(width, height));
            }
            if (windowSizes.Count == 0)
            {
                int width = Mathf.Max(16, Mathf.Min(availableWidth, availableHeight * 16 / 9));
                windowSizes.Add(new Vector2Int(width, width * 9 / 16));
            }

            Windowed = PlayerPrefs.GetInt(WindowedKey) == 1;
            int preferredWidth = PlayerPrefs.GetInt(WidthKey);
            sizeIndex = windowSizes.FindIndex(size => size.x == preferredWidth);
            if (sizeIndex < 0)
                sizeIndex = windowSizes.Count - 1;
        }

        public void Apply()
        {
#if !UNITY_EDITOR
            var size = Windowed ? WindowSize : DesktopSize;
            Screen.SetResolution(size.x, size.y, Windowed ? FullScreenMode.Windowed : FullScreenMode.FullScreenWindow);
#endif
        }

        public void ToggleMode()
        {
            Windowed = !Windowed;
            SaveAndApply();
        }

        public void NextWindowSize()
        {
            sizeIndex = (sizeIndex + 1) % windowSizes.Count;
            SaveAndApply();
        }

        private void SaveAndApply()
        {
            Apply();
            PlayerPrefs.SetInt(WindowedKey, Windowed ? 1 : 0);
            PlayerPrefs.SetInt(WidthKey, WindowSize.x);
            PlayerPrefs.Save();
        }
    }
}
