using System;
using HintDotSdk;
using UnityEngine;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// The full-screen editor the feedback form opens from its picture, drawn with IMGUI: the picture over the whole
    /// screen, where the player saw it, a pen, a box that hides a part, Undo, Clear and Done. It shows how a game wires
    /// <see cref="HintDotScreenshotMarkup"/> into its own UI. Never on the form's thumbnail: it is too small to hit a
    /// name with a finger.
    /// </summary>
    internal sealed class HintDotSampleMarkup : IDisposable
    {
        private const float ToolbarHeight = 40f;

        /* The pen's width on screen, in the menu's GUI units: wider under a finger than under a mouse. Not
           Input.touchSupported: a project on the Input System package alone would throw there. */
        private static readonly float PenWidth = Application.isMobilePlatform ? 8f : 4f;
        private static readonly Color32 PenColor = new Color32(230, 40, 40, 255);
        private static readonly Color32 HideColor = new Color32(0, 0, 0, 255);
        private static readonly string[] Tools = { "Pen", "Hide" };

        private readonly HintDotScreenshotMarkup markup;
        private int tool;
        private bool dragging;
        private Vector2 dragStart;
        private Vector2 dragNow;

        private HintDotSampleMarkup(HintDotScreenshotMarkup markup)
        {
            this.markup = markup;
        }

        /// <summary>The picture with the player's marks, for the form's thumbnail and the send.</summary>
        public Texture2D Picture => markup.Texture;

        /// <summary>The number of marks: 0 means the original goes as it was.</summary>
        public int MarkCount => markup.MarkCount;

        /// <summary>An editor over a copy of <paramref name="preview"/>, or <c>null</c> when it cannot be read.</summary>
        public static HintDotSampleMarkup Open(Texture2D preview)
        {
            HintDotScreenshotMarkup markup = HintDotScreenshotMarkup.Create(preview);
            return markup == null ? null : new HintDotSampleMarkup(markup);
        }

        /// <summary>
        /// Draws the editor over a GUI area of <paramref name="width"/> by <paramref name="height"/> and handles the
        /// pointer. True when the player pressed Done.
        /// </summary>
        public bool Draw(float width, float height)
        {
            bool done = false;
            GUILayout.BeginArea(new Rect(0, 0, width, ToolbarHeight));
            GUILayout.BeginHorizontal();
            tool = GUILayout.Toolbar(tool, Tools, GUILayout.Width(160));
            GUILayout.FlexibleSpace();
            GUI.enabled = markup.MarkCount > 0;
            if (GUILayout.Button("Undo", GUILayout.Width(80)))
            {
                markup.Undo();
            }

            if (GUILayout.Button("Clear", GUILayout.Width(80)))
            {
                markup.Clear();
            }

            GUI.enabled = true;
            if (GUILayout.Button("Done", GUILayout.Width(80)))
            {
                done = true;
            }

            GUILayout.EndHorizontal();
            GUILayout.EndArea();

            Rect area = new Rect(0, ToolbarHeight, width, height - ToolbarHeight);
            Rect shown = Fit(area, Picture);
            Pointer(Event.current, shown);
            if (Event.current.type == EventType.Repaint)
            {
                GUI.Box(area, GUIContent.none);
                markup.Apply();
                GUI.DrawTexture(shown, Picture, ScaleMode.StretchToFill);
                if (dragging && tool == 1)
                {
                    /* The box being dragged, before it is painted on release. */
                    GUI.Box(Corners(dragStart, dragNow), GUIContent.none);
                }
            }

            return done;
        }

        /// <summary>Destroys the edited copy.</summary>
        public void Dispose()
        {
            markup.Dispose();
        }

        /* Pen strokes follow the pointer, a box spans from the press to the release. Points past the picture's edge are
           held to it, so a stroke that leaves the picture runs along its edge. */
        private void Pointer(Event e, Rect shown)
        {
            if (e.button != 0)
            {
                return;
            }

            Vector2 at = Clamp(e.mousePosition, shown);
            switch (e.type)
            {
                case EventType.MouseDown when shown.Contains(e.mousePosition):
                    dragging = true;
                    dragStart = at;
                    dragNow = at;
                    if (tool == 0 && HintDotScreenshotMarkup.ToPicture(at, shown, Picture, out Vector2 start))
                    {
                        markup.StartLine(start, HintDotScreenshotMarkup.ToPictureLength(PenWidth, shown, Picture), PenColor);
                    }

                    e.Use();
                    break;
                case EventType.MouseDrag when dragging:
                    dragNow = at;
                    if (tool == 0 && HintDotScreenshotMarkup.ToPicture(at, shown, Picture, out Vector2 to))
                    {
                        markup.ContinueLine(to);
                    }

                    e.Use();
                    break;
                case EventType.MouseUp when dragging:
                    dragging = false;
                    if (tool == 1
                        && HintDotScreenshotMarkup.ToPicture(dragStart, shown, Picture, out Vector2 corner)
                        && HintDotScreenshotMarkup.ToPicture(at, shown, Picture, out Vector2 opposite))
                    {
                        markup.AddBox(corner, opposite, HideColor);
                    }

                    e.Use();
                    break;
            }
        }

        /* The largest rectangle of the picture's proportions that fits the area, centred in it. */
        private static Rect Fit(Rect area, Texture picture)
        {
            float scale = Mathf.Min(area.width / picture.width, area.height / picture.height);
            float width = picture.width * scale;
            float height = picture.height * scale;
            return new Rect(area.x + (area.width - width) / 2f, area.y + (area.height - height) / 2f, width, height);
        }

        private static Vector2 Clamp(Vector2 point, Rect rect)
        {
            return new Vector2(Mathf.Clamp(point.x, rect.xMin, rect.xMax), Mathf.Clamp(point.y, rect.yMin, rect.yMax));
        }

        private static Rect Corners(Vector2 a, Vector2 b)
        {
            return Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
        }
    }
}
