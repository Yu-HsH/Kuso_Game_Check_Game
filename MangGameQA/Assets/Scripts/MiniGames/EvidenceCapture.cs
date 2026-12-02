using System;
using UnityEngine;

namespace MangGameQA
{
    internal static class EvidenceCapture
    {
        // Call after the game frame has rendered. The album owns the texture only after it accepts it.
        public static bool TryStore<T>(EvidenceAlbum<T> album, T evidence)
        {
            Texture2D frame = null;
            Texture2D thumbnail = null;
            try
            {
                frame = ScreenCapture.CaptureScreenshotAsTexture();
                if (frame == null)
                    return false;

                thumbnail = MakeThumbnail(frame);
                if (thumbnail == frame)
                    frame = null;
                if (!album.TryAdd(thumbnail, evidence))
                    return false;

                thumbnail = null;
                return true;
            }
            catch (Exception exception)
            {
                Debug.LogWarning("Could not capture the evidence frame: " + exception.Message);
                return false;
            }
            finally
            {
                UnityEngine.Object.Destroy(frame);
                UnityEngine.Object.Destroy(thumbnail);
            }
        }

        private static Texture2D MakeThumbnail(Texture2D frame)
        {
            const int maxSide = 640;
            float scale = Mathf.Min(1f, (float)maxSide / Mathf.Max(frame.width, frame.height));
            if (scale == 1f && (frame.isDataSRGB || QualitySettings.activeColorSpace == ColorSpace.Gamma))
                return frame;

            int width = Mathf.Max(1, Mathf.RoundToInt(frame.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(frame.height * scale));
            RenderTexture previous = RenderTexture.active;
            bool previousSrgbWrite = GL.sRGBWrite;
            // Match the readback's sampling and write modes to preserve its display colors.
            var readWrite = frame.isDataSRGB ? RenderTextureReadWrite.sRGB : RenderTextureReadWrite.Linear;
            RenderTexture buffer = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32, readWrite);
            Texture2D image = null;
            try
            {
                GL.sRGBWrite = buffer.sRGB;
                Graphics.Blit(frame, buffer);
                RenderTexture.active = buffer;
                image = new Texture2D(width, height, TextureFormat.RGB24, false);
                image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
                image.Apply(false, true);
                return image;
            }
            catch
            {
                UnityEngine.Object.Destroy(image);
                throw;
            }
            finally
            {
                RenderTexture.active = previous;
                GL.sRGBWrite = previousSrgbWrite;
                RenderTexture.ReleaseTemporary(buffer);
            }
        }
    }
}
