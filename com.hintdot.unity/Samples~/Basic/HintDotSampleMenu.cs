using System;
using System.Collections.Generic;
using HintDotSdk;
using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// A button per SDK call, drawn with IMGUI. The Basic scene holds it with <see cref="settings"/> set to
    /// HintDotSampleSettings: fill its DebugApiKey and press Play. The lines at the top show what is queued and
    /// how the last send went.
    /// </summary>
    public sealed class HintDotSampleMenu : MonoBehaviour
    {
        private const float ReferenceHeight = 720f;
        private const float MenuWidth = 360f;

        /*
         * Started from here, not from Resources: a game that imports the sample may have its own
         * Resources/HintDotSettings, and two assets of one name there would be loaded in no set order. When the
         * game's asset already started the SDK, it stays as it is.
         */
        [SerializeField]
        [Tooltip("The settings to start the SDK with when nothing has started it yet. Empty: the menu only calls it.")]
        private HintDotSettingsAsset settings = null;

        private int level = 1;
        private float levelStartedAt;
        private float statusReadAt = float.MinValue;
        private HintDotStatus status;

        /* The feedback form: open or not, and what the player has entered so far. */
        private static readonly string[] FeedbackCategories = { "Bug", "Idea", "Other" };

        /* The category each button of FeedbackCategories sends, in the same order. */
        private static readonly string[] FeedbackCategoryValues = { HintDot.FeedbackBug, HintDot.FeedbackIdea, HintDot.FeedbackOther };
        private bool feedbackOpen;
        private string feedbackText = string.Empty;
        private int feedbackCategory;
        private bool feedbackDetails;

        /* Ticked by default: the player sees the picture beside the check, so what goes is plain, and an unticked one is forgotten. */
        private bool feedbackScreenshot = true;

        /* The frame the form opens on: the one after the capture, so the picture shows the menu, not the form. */
        private int feedbackOpensAt = -1;

        /* The captured frame for the form's preview, null until it arrives or when the capture failed. */
        private Texture2D feedbackPreview;

        /*
         * The save captured with the picture: its size after compression, -1 when there is none, -2 while it is taken.
         * Off by default: the player does not see what a save holds, as with the details.
         */
        private long feedbackSaveSize = -1;
        private bool feedbackSave;

        /* The player's marks on the picture, made the first time the editor opens. While open it covers the screen. */
        private HintDotSampleMarkup feedbackMarkup;
        private bool feedbackMarking;

        private void Awake()
        {
            /*
             * A game hands over its own save. The sample's state is one level number, serialised on demand. Set before
             * the check below: the SDK may already run, started by the settings asset before the scene loaded.
             */
            HintDot.SetFeedbackSaveProvider(() => HintDotSave.FromBytes("sample-save.json",
                System.Text.Encoding.UTF8.GetBytes("{\"level\":" + level + "}")));
            if (settings == null || HintDot.IsInitialized)
            {
                return;
            }

            try
            {
                HintDot.Init(settings.Settings);
            }
            catch (ArgumentException e)
            {
                Debug.LogError("[HintDot sample] " + e.Message + " Fill it in " + settings.name + ".", settings);
            }
        }

        private void Update()
        {
            /* Status reads the queue folder: once a second is enough for a person reading it. */
            if (Time.unscaledTime - statusReadAt >= 1f)
            {
                statusReadAt = Time.unscaledTime;
                status = HintDot.Status();
            }

            if (feedbackOpensAt >= 0 && Time.frameCount >= feedbackOpensAt)
            {
                feedbackOpensAt = -1;
                feedbackOpen = true;
            }
        }

        private void OnDestroy()
        {
            DropPreview();
        }

        private void OnGUI()
        {
            /*
             * IMGUI draws in screen pixels: the layout is made for a 720-pixel-high screen and scaled up from
             * there, so it reads the same at 1080p, 1440p and 4K. Never scaled down below 1.
             */
            float scale = Mathf.Max(1f, Screen.height / ReferenceHeight);
            GUI.matrix = Matrix4x4.Scale(new Vector3(scale, scale, 1f));
            /* In the middle of the screen: the flexible spaces above and below centre it vertically. */
            float screenWidth = Screen.width / scale;
            float screenHeight = Screen.height / scale;
            if (feedbackMarking)
            {
                feedbackMarking = !feedbackMarkup.Draw(screenWidth, screenHeight);
                return;
            }

            GUILayout.BeginArea(new Rect((screenWidth - MenuWidth) / 2f, 16, MenuWidth, screenHeight - 32));
            GUILayout.FlexibleSpace();
            GUILayout.Label("Initialized: " + HintDot.IsInitialized + "   Consent: " + HintDot.Consent);
            if (!HintDot.IsInitialized)
            {
                GUILayout.Label("Not started: fill DebugApiKey in HintDotSampleSettings, see the console.");
            }

            GUILayout.Label("Queued: " + status.Queued);
            GUILayout.Label(Sending(status.Sending));
            if (feedbackOpen)
            {
                FeedbackForm();
                GUILayout.FlexibleSpace();
                GUILayout.EndArea();
                return;
            }

            if (GUILayout.Button("Consent: yes"))
            {
                HintDot.SetConsent(true);
            }

            if (GUILayout.Button("Consent: no"))
            {
                HintDot.SetConsent(false);
            }

            if (GUILayout.Button(HintDot.OptedOut ? "Count me again" : "Do not count me"))
            {
                HintDot.SetOptOut(!HintDot.OptedOut);
            }

            if (GUILayout.Button("Track sample_click"))
            {
                HintDot.Track("sample_click", new Dictionary<string, object> { ["button"] = "track", ["frame"] = Time.frameCount });
            }

            if (GUILayout.Button("Start level " + level))
            {
                /* Real time: a game's pause or menu may set timeScale to 0 and stop Time.time. */
                levelStartedAt = Time.realtimeSinceStartup;
                HintDot.LevelStart(level.ToString());
            }

            if (GUILayout.Button("Complete level " + level))
            {
                HintDot.LevelComplete(level.ToString(), Math.Round(Time.realtimeSinceStartup - levelStartedAt, 1));
                level++;
            }

            if (GUILayout.Button("Fail level " + level))
            {
                HintDot.LevelFail(level.ToString(), "sample");
            }

            if (GUILayout.Button("Throw an exception"))
            {
                throw new InvalidOperationException("Thrown by the sample menu");
            }

            /* A freeze of 8 s: kill the game from Task Manager meanwhile, and the next launch reports a hang. */
            if (GUILayout.Button("Freeze for 8 seconds"))
            {
                System.Threading.Thread.Sleep(8000);
            }

            /* A native crash: in a Windows build the next launch reports it with its crash report. */
            if (GUILayout.Button("Crash the game"))
            {
                UnityEngine.Diagnostics.Utils.ForceCrash(UnityEngine.Diagnostics.ForcedCrashCategory.AccessViolation);
            }

            if (GUILayout.Button("Send feedback") && feedbackOpensAt < 0)
            {
                /* The frame is taken first, at the end of this frame. The form opens on the next one. */
                HintDot.CaptureFeedbackScreenshot(preview =>
                {
                    DropPreview();
                    feedbackPreview = preview;
                });
                /* The save at the same moment: by the time the player sends, a checkpoint may be written over. */
                feedbackSaveSize = -2;
                HintDot.CaptureFeedbackSave(size => feedbackSaveSize = size);
                feedbackOpensAt = Time.frameCount + 1;
            }

            if (GUILayout.Button("Flush"))
            {
                HintDot.Flush();
            }

            /* A quit from the game's own menu. The Editor ignores Application.Quit, so only a build closes. */
            if (GUILayout.Button("Quit"))
            {
                Application.Quit();
            }

            GUILayout.FlexibleSpace();
            GUILayout.EndArea();
        }

        /*
         * How a game wires its own form: the text with a counter, the category, the details check, off until the
         * player ticks it, with the list of what it attaches under it, and the screenshot check, on, beside the
         * picture it would send. Mark up, or a press on the picture, opens it over the whole screen to draw on.
         */
        private void FeedbackForm()
        {
            GUILayout.Label("What happened?");
            feedbackText = GUILayout.TextArea(feedbackText, FeedbackRules.MaxTextLength, GUILayout.Height(120));
            GUILayout.Label(feedbackText.Length + " / " + FeedbackRules.MaxTextLength);
            feedbackCategory = GUILayout.Toolbar(feedbackCategory, FeedbackCategories);
            feedbackDetails = GUILayout.Toggle(feedbackDetails, "Attach technical details");
            GUILayout.Label("Game version, platform and the last lines of the game log");
            if (feedbackPreview != null)
            {
                GUILayout.BeginHorizontal();
                GUILayout.BeginVertical();
                feedbackScreenshot = GUILayout.Toggle(feedbackScreenshot, "Attach screenshot");
                bool markUp = GUILayout.Button("Mark up");
                GUILayout.EndVertical();
                /* The thumbnail shows the marks. A press on it opens the editor too. */
                Texture2D thumbnail = feedbackMarkup != null ? feedbackMarkup.Picture : feedbackPreview;
                float height = 90f;
                float width = height * thumbnail.width / Mathf.Max(1, thumbnail.height);
                markUp |= GUILayout.Button(thumbnail, GUIStyle.none, GUILayout.Width(width), GUILayout.Height(height));
                GUILayout.EndHorizontal();
                if (markUp)
                {
                    feedbackMarkup = feedbackMarkup ?? HintDotSampleMarkup.Open(feedbackPreview);
                    feedbackMarking = feedbackMarkup != null;
                }
            }

            if (feedbackSaveSize >= 0)
            {
                feedbackSave = GUILayout.Toggle(feedbackSave, "Attach save (" + Kilobytes(feedbackSaveSize) + ")");
                GUILayout.Label("Your progress, to replay the bug.");
            }
            else if (feedbackSaveSize == -2)
            {
                GUILayout.Label("Taking the save...");
            }

            GUILayout.BeginHorizontal();
            GUI.enabled = feedbackText.Trim().Length > 0;
            if (GUILayout.Button("Send"))
            {
                /* The marks are burned into the picture that goes, and the original is dropped. */
                if (feedbackScreenshot && feedbackMarkup != null && feedbackMarkup.MarkCount > 0)
                {
                    HintDot.SetFeedbackScreenshot(feedbackMarkup.Picture);
                }

                HintDot.SendFeedback(feedbackText, FeedbackCategoryValues[feedbackCategory],
                    new Dictionary<string, object> { ["level"] = level }, feedbackDetails,
                    feedbackScreenshot && feedbackPreview != null, feedbackSave && feedbackSaveSize >= 0);
                CloseFeedback();
            }

            GUI.enabled = true;
            if (GUILayout.Button("Cancel"))
            {
                CloseFeedback();
            }

            GUILayout.EndHorizontal();
        }

        private void CloseFeedback()
        {
            feedbackOpen = false;
            feedbackText = string.Empty;
            feedbackCategory = 0;
            feedbackDetails = false;
            feedbackScreenshot = true;
            feedbackSave = false;
            feedbackSaveSize = -1;
            DropPreview();
        }

        private static string Kilobytes(long bytes)
        {
            return bytes >= 1024 * 1024
                ? (bytes / (1024f * 1024f)).ToString("0.0", System.Globalization.CultureInfo.InvariantCulture) + " MB"
                : System.Math.Max(1, bytes / 1024) + " KB";
        }

        private void DropPreview()
        {
            feedbackMarking = false;
            feedbackMarkup?.Dispose();
            feedbackMarkup = null;
            if (feedbackPreview != null)
            {
                Destroy(feedbackPreview);
                feedbackPreview = null;
            }
        }

        private static string Sending(SendState sending)
        {
            if (sending.Stopped)
            {
                return "Stopped: the server does not know this key (HTTP 401)";
            }

            if (!sending.LastStatus.HasValue)
            {
                return "Last send: none yet";
            }

            string answer = sending.LastStatus.Value == 0 ? "no answer" : "HTTP " + sending.LastStatus.Value;
            string line = "Last send: " + answer + ", " + SecondsSince(sending.LastAnswerAt.Value) + " s ago";
            if (sending.RetryAt.HasValue)
            {
                line += ", next try in " + Math.Max(0, -SecondsSince(sending.RetryAt.Value)) + " s";
            }

            return line;
        }

        private static long SecondsSince(DateTime utc)
        {
            return (long)Math.Round((DateTime.UtcNow - utc).TotalSeconds);
        }
    }
}
