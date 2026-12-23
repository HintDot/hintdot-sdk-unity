using System;
using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// The player's marks on a feedback screenshot: pen strokes and boxes that hide a part of the picture, with Undo.
    /// The game draws the editor in its own UI, shows <see cref="Texture"/>, feeds the pointer to these methods and,
    /// on Done, passes <see cref="Texture"/> to <see cref="HintDot.SetFeedbackScreenshot"/>. Every mark is opaque, so
    /// nothing under a box shows through.
    /// </summary>
    /// <remarks>
    /// Points are in the picture's pixels, (0, 0) at its bottom left as in every Unity texture:
    /// <see cref="ToPicture"/> maps a GUI point to them. Changes reach <see cref="Texture"/> at <see cref="Apply"/>, once
    /// a frame however many points came. Use it on the main thread. <see cref="Dispose"/> destroys the texture.
    /// </remarks>
    public sealed class HintDotScreenshotMarkup : IDisposable
    {
        private readonly ScreenshotMarkup markup;
        private bool changed;

        private HintDotScreenshotMarkup(ScreenshotMarkup markup, Texture2D texture)
        {
            this.markup = markup;
            Texture = texture;
        }

        /// <summary>
        /// The picture with its marks, a copy owned by this instance: show it, and pass it to
        /// <see cref="HintDot.SetFeedbackScreenshot"/>. Destroyed by <see cref="Dispose"/>.
        /// </summary>
        public Texture2D Texture { get; }

        /// <summary>The number of strokes and boxes on the picture. 0 means it is the original.</summary>
        public int MarkCount => markup.MarkCount;

        /// <summary>
        /// A markup over a copy of <paramref name="picture"/>, such as the preview
        /// <see cref="HintDot.CaptureFeedbackScreenshot"/> handed back, or <c>null</c> with a console warning when the
        /// picture is missing or not readable. The picture itself is not changed.
        /// </summary>
        public static HintDotScreenshotMarkup Create(Texture2D picture)
        {
            if (picture == null || !picture.isReadable)
            {
                Debug.LogWarning(UnityLog.Prefix + "A feedback screenshot to mark up is missing or not readable: nothing to draw on.");
                return null;
            }

            Color32[] colors = picture.GetPixels32();
            var rgba = new byte[colors.Length * 4];
            for (int i = 0; i < colors.Length; i++)
            {
                rgba[i * 4] = colors[i].r;
                rgba[i * 4 + 1] = colors[i].g;
                rgba[i * 4 + 2] = colors[i].b;
                rgba[i * 4 + 3] = colors[i].a;
            }

            ScreenshotMarkup markup = ScreenshotMarkup.Create(rgba, picture.width, picture.height);
            if (markup == null)
            {
                Debug.LogWarning(UnityLog.Prefix + "A feedback screenshot to mark up could not be read: nothing to draw on.");
                return null;
            }

            var texture = new Texture2D(picture.width, picture.height, TextureFormat.RGBA32, false);
            texture.LoadRawTextureData(markup.Pixels);
            texture.Apply(false, false);
            return new HintDotScreenshotMarkup(markup, texture);
        }

        /// <summary>Starts a pen stroke at a point and paints a dot there.</summary>
        /// <param name="at">in the picture's pixels</param>
        /// <param name="thickness">the pen's width in the picture's pixels, at least 1.5:
        /// <see cref="ToPictureLength"/> turns a width on screen into it</param>
        /// <param name="color">the pen's colour, painted opaque whatever its alpha</param>
        public void StartLine(Vector2 at, float thickness, Color32 color)
        {
            markup.StartLine(at.x, at.y, thickness, color.r, color.g, color.b);
            changed = true;
        }

        /// <summary>Extends the stroke <see cref="StartLine"/> began to a point. Ignored without one.</summary>
        public void ContinueLine(Vector2 to)
        {
            markup.ContinueLine(to.x, to.y);
            changed = true;
        }

        /// <summary>
        /// Paints an opaque box between two opposite corners, covering every pixel it touches, even in part. Ends the
        /// pen stroke.
        /// </summary>
        public void AddBox(Vector2 corner, Vector2 opposite, Color32 color)
        {
            markup.AddBox(corner.x, corner.y, opposite.x, opposite.y, color.r, color.g, color.b);
            changed = true;
        }

        /// <summary>Removes the last stroke or box. False when there was none.</summary>
        public bool Undo()
        {
            bool undone = markup.Undo();
            changed |= undone;
            return undone;
        }

        /// <summary>Removes every mark.</summary>
        public void Clear()
        {
            markup.Clear();
            changed = true;
        }

        /// <summary>Puts the marks made since the last call into <see cref="Texture"/>. Does nothing when none were.</summary>
        public void Apply()
        {
            if (!changed || Texture == null)
            {
                return;
            }

            changed = false;
            Texture.LoadRawTextureData(markup.Pixels);
            Texture.Apply(false, false);
        }

        /// <summary>
        /// Maps a point in GUI coordinates (IMGUI's <c>Event.mousePosition</c>, y running down) to the picture's pixels,
        /// given the rectangle the picture is drawn in, in the same coordinates. False when the point is outside it.
        /// </summary>
        public static bool ToPicture(Vector2 guiPoint, Rect shownAt, Texture picture, out Vector2 point)
        {
            point = Vector2.zero;
            if (picture == null || !ScreenshotMarkup.ToImage(guiPoint.x, guiPoint.y, shownAt.x, shownAt.y, shownAt.width,
                    shownAt.height, picture.width, picture.height, true, out float x, out float y))
            {
                return false;
            }

            point = new Vector2(x, y);
            return true;
        }

        /// <summary>
        /// A length in GUI coordinates (a pen's width on screen) in the picture's pixels, given the rectangle the picture
        /// is drawn in, so a stroke looks the same at any size it is shown. 0 when the picture is missing.
        /// </summary>
        public static float ToPictureLength(float guiLength, Rect shownAt, Texture picture)
        {
            return picture == null ? 0 : ScreenshotMarkup.ToImageLength(guiLength, shownAt.width, picture.width);
        }

        /// <summary>Destroys <see cref="Texture"/>.</summary>
        public void Dispose()
        {
            if (Texture != null)
            {
                UnityEngine.Object.Destroy(Texture);
            }
        }
    }
}
