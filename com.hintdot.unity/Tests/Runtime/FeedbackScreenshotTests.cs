using System.Collections.Generic;
using HintDotSdk.Core;
using NUnit.Framework;
using UnityEngine;

namespace HintDotSdk.Tests
{
    /* The player's edited screenshot: encoded at once, replacing the kept picture, never falling back to the original. */
    public class FeedbackScreenshotTests
    {
        private readonly object gate = new object();
        private readonly List<byte[]> kept = new List<byte[]>();
        private readonly List<Object> made = new List<Object>();

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in made)
            {
                Object.Destroy(o);
            }

            made.Clear();
            kept.Clear();
        }

        private void Keep(byte[] jpeg)
        {
            kept.Add(jpeg);
        }

        private Texture2D Picture(int width, int height, bool readable = true)
        {
            var texture = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var colors = new Color32[width * height];
            for (int i = 0; i < colors.Length; i++)
            {
                colors[i] = new Color32(100, 150, 200, 255);
            }

            texture.SetPixels32(colors);
            texture.Apply(false, !readable);
            made.Add(texture);
            return texture;
        }

        /* Scenario P22. */
        [Test]
        public void AnEditReplacesTheKeptPicture()
        {
            var slot = new ScreenshotSlot(gate);
            var log = new TestClient.ListLog();
            slot.StartCapture(Keep)(new byte[] { 1 });

            byte[] edited = ScreenshotCapture.EncodeEdited(log, Picture(64, 32), 75);
            slot.Replace(Keep, edited);

            Assert.That(kept[kept.Count - 1], Is.SameAs(edited), "the edit is kept at once");
            Assert.That(ScreenshotRules.TrySize(edited, out int width, out int height), Is.True, "a JPEG");
            Assert.That(width, Is.EqualTo(64));
            Assert.That(height, Is.EqualTo(32));
            Assert.That(log.Messages, Is.Empty);
        }

        /* Scenario P22. */
        [Test]
        public void ANullEditDropsThePicture()
        {
            var slot = new ScreenshotSlot(gate);
            slot.StartCapture(Keep)(new byte[] { 1 });

            slot.Replace(Keep, null);

            Assert.That(kept[kept.Count - 1], Is.Null);
        }

        /* Scenario P22. */
        [Test]
        public void AnEditThatCannotBeEncodedDropsThePicture()
        {
            var log = new TestClient.ListLog();

            byte[] jpeg = ScreenshotCapture.EncodeEdited(log, Picture(8, 8, readable: false), 75);

            Assert.That(jpeg, Is.Null, "the facade then drops the kept picture: the original never goes");
            Assert.That(log.Messages, Has.Count.EqualTo(1));
            Assert.That(log.Messages[0], Does.Contain("not readable"));
        }

        /* Scenario P22. */
        [Test]
        public void ACaptureFinishingAfterAnEditKeepsNothing()
        {
            var slot = new ScreenshotSlot(gate);
            byte[] original = { 1 };
            byte[] edited = { 2 };
            System.Action<byte[]> captured = slot.StartCapture(Keep);

            slot.Replace(Keep, edited);
            captured(original);

            Assert.That(kept, Is.EqualTo(new[] { null, edited }), "the capture's late JPEG is not kept");
        }

        [Test]
        public void ACaptureFinishingAfterASendKeepsNothing()
        {
            var slot = new ScreenshotSlot(gate);
            System.Action<byte[]> captured = slot.StartCapture(Keep);

            slot.Sent();
            captured(new byte[] { 1 });

            Assert.That(kept, Is.EqualTo(new byte[][] { null }));
        }

        [Test]
        public void Markup_BurnsABoxIntoItsTextureAndMapsGuiPoints()
        {
            Texture2D picture = Picture(40, 20);
            HintDotScreenshotMarkup markup = HintDotScreenshotMarkup.Create(picture);

            /* Shown at twice its size from (10, 10): the GUI point (10, 10) is the picture's top left. */
            var shown = new Rect(10, 10, 80, 40);
            Assert.That(HintDotScreenshotMarkup.ToPicture(new Vector2(10, 10), shown, picture, out Vector2 topLeft), Is.True);
            Assert.That(topLeft, Is.EqualTo(new Vector2(0, 20)));
            Assert.That(HintDotScreenshotMarkup.ToPictureLength(8, shown, picture), Is.EqualTo(4).Within(0.001));

            markup.AddBox(new Vector2(0, 18), new Vector2(4, 20), new Color32(0, 0, 0, 255));
            markup.Apply();

            Assert.That(markup.MarkCount, Is.EqualTo(1));
            Assert.That(markup.Texture.GetPixel(1, 19), Is.EqualTo(new Color(0, 0, 0, 1)), "the top left is hidden");
            Assert.That((Color32)markup.Texture.GetPixel(10, 5), Is.EqualTo(new Color32(100, 150, 200, 255)));
            Assert.That((Color32)picture.GetPixel(1, 19), Is.EqualTo(new Color32(100, 150, 200, 255)),
                "the picture it was made from is not changed");
            markup.Dispose();
        }
    }
}
