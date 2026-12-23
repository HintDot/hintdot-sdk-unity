using System;
using System.Collections;
using System.Threading.Tasks;
using HintDotSdk.Core;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace HintDotSdk
{
    /*
     * Takes the frame for a feedback message's screenshot: at the end of the frame, into a render texture of its own,
     * scaled to at most the settings' long side, read back (asynchronously where the GPU allows it) and
     * encoded as JPEG on a worker thread, on the main thread in a browser, which has no threads. What the game renders
     * only: system overlays are not in it. Run as a coroutine on the main thread.
     */
    internal static class ScreenshotCapture
    {
        /*
         * Calls `preview` on the main thread with the scaled frame, which the caller then owns, and `encoded` with the
         * JPEG, on a worker thread or the main thread. A failure logs a warning and calls both with null.
         */
        internal static IEnumerator Run(ILog log, HintDotScreenshotSize size, int quality, Action<Texture2D> preview,
            Action<byte[]> encoded)
        {
            yield return new WaitForEndOfFrame();

            RenderTexture frame = null;
            RenderTexture scaled = null;
            int width;
            int height;
            try
            {
                Size(Screen.width, Screen.height, (int)size, out width, out height);
                frame = RenderTexture.GetTemporary(Screen.width, Screen.height, 0, RenderTextureFormat.ARGB32);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(frame);
                scaled = RenderTexture.GetTemporary(width, height, 0, RenderTextureFormat.ARGB32);
                /* The capture comes upside down where the texture origin is at the top (Direct3D, Metal, Vulkan). */
                if (SystemInfo.graphicsUVStartsAtTop)
                {
                    Graphics.Blit(frame, scaled, new Vector2(1, -1), new Vector2(0, 1));
                }
                else
                {
                    Graphics.Blit(frame, scaled);
                }
            }
            catch (Exception e)
            {
                Release(frame, scaled);
                Fail(log, "the frame could not be captured (" + e.Message + ")", preview, encoded);
                yield break;
            }

            RenderTexture.ReleaseTemporary(frame);
            byte[] pixels = null;
            if (SystemInfo.supportsAsyncGPUReadback)
            {
                AsyncGPUReadbackRequest request = AsyncGPUReadback.Request(scaled, 0, TextureFormat.RGBA32);
                while (!request.done)
                {
                    yield return null;
                }

                if (!request.hasError)
                {
                    NativeArray<byte> data = request.GetData<byte>();
                    pixels = data.ToArray();
                }
            }
            else
            {
                pixels = ReadOnMainThread(scaled, width, height);
            }

            RenderTexture.ReleaseTemporary(scaled);
            if (pixels == null)
            {
                Fail(log, "the frame could not be read back", preview, encoded);
                yield break;
            }

            if (preview != null)
            {
                var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
                texture.LoadRawTextureData(pixels);
                texture.Apply(false, false);
                preview(texture);
            }

            if (HintDot.Browser)
            {
                encoded(Encode(log, pixels, width, height, quality));
            }
            else
            {
                Task.Run(() => encoded(Encode(log, pixels, width, height, quality)));
            }
        }

        /* The scaled size: the screen's, shrunk so the long side is at most `maxSide`. */
        internal static void Size(int screenWidth, int screenHeight, int maxSide, out int width, out int height)
        {
            int longSide = Math.Max(screenWidth, screenHeight);
            float scale = longSide > maxSide ? (float)maxSide / longSide : 1f;
            width = Math.Max(1, Mathf.RoundToInt(screenWidth * scale));
            height = Math.Max(1, Mathf.RoundToInt(screenHeight * scale));
        }

        private static byte[] ReadOnMainThread(RenderTexture source, int width, int height)
        {
            RenderTexture previous = RenderTexture.active;
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            try
            {
                RenderTexture.active = source;
                texture.ReadPixels(new Rect(0, 0, width, height), 0, 0, false);
                return texture.GetRawTextureData();
            }
            catch (Exception)
            {
                return null;
            }
            finally
            {
                RenderTexture.active = previous;
                UnityEngine.Object.Destroy(texture);
            }
        }

        /*
         * The JPEG of a picture the player edited, encoded on the calling thread, or null with a warning when the
         * texture is not readable or cannot be encoded. Never the original: the caller drops the picture on null.
         */
        internal static byte[] EncodeEdited(ILog log, Texture2D edited, int quality)
        {
            if (!edited.isReadable)
            {
                log.Warn("An edited feedback screenshot is not readable (Read/Write off): the message goes without a picture.");
                return null;
            }

            try
            {
                byte[] jpeg = edited.EncodeToJPG(quality);
                if (jpeg != null && jpeg.Length > 0)
                {
                    return jpeg;
                }
            }
            catch (Exception e)
            {
                log.Warn("An edited feedback screenshot could not be encoded: the message goes without a picture ("
                         + e.Message + ").");
                return null;
            }

            log.Warn("An edited feedback screenshot could not be encoded: the message goes without a picture.");
            return null;
        }

        private static byte[] Encode(ILog log, byte[] pixels, int width, int height, int quality)
        {
            try
            {
                /* Unity documents EncodeArrayToJPG as safe off the main thread. */
                return ImageConversion.EncodeArrayToJPG(pixels, GraphicsFormat.R8G8B8A8_UNorm, (uint)width,
                    (uint)height, 0, quality);
            }
            catch (Exception e)
            {
                log.Warn("A feedback screenshot could not be encoded: the message goes without it (" + e.Message + ").");
                return null;
            }
        }

        private static void Release(RenderTexture frame, RenderTexture scaled)
        {
            if (frame != null)
            {
                RenderTexture.ReleaseTemporary(frame);
            }

            if (scaled != null)
            {
                RenderTexture.ReleaseTemporary(scaled);
            }
        }

        private static void Fail(ILog log, string why, Action<Texture2D> preview, Action<byte[]> encoded)
        {
            log.Warn("A feedback screenshot was not taken: " + why + ". The message goes without it.");
            preview?.Invoke(null);
            encoded(null);
        }
    }
}
