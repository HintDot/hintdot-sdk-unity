using System;
using System.Collections.Generic;
using HintDotSdk;
using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// A button per SDK call, drawn with IMGUI. It uses the project's own Resources/HintDotSettings, which starts the SDK
    /// before the scene, and says how to create it when nothing has started the SDK. The lines at the top show what is
    /// queued and how the last send went.
    /// </summary>
    public sealed class HintDotSampleMenu : MonoBehaviour
    {
        private const float ReferenceHeight = 720f;
        private const float MenuWidth = 360f;

        private const string NoSettings = "HintDot is not started: no settings found.\n"
                                          + "1. Create the folder Assets/Resources, if there is none.\n"
                                          + "2. In it choose Create \u2192 HintDot \u2192 Settings and keep the name HintDotSettings.\n"
                                          + "3. Fill in Debug Api Key and Endpoint: copy both from your app's Setup screen on app.hintdot.com.\n"
                                          + "4. Press Play again.";

        private const string SettingsNotUsed = "HintDot is not started, though its settings are there. Fill in Debug Api Key and "
                                               + "Endpoint from your app's Setup screen on app.hintdot.com, keep Auto Initialize on and press Play again.";

        /* Empty in the scene: the sample brings no settings of its own, so a project never has two. */
        [SerializeField]
        [Tooltip("Optional: your settings asset, when it does not start the SDK by itself.")]
        private HintDotSettingsAsset settings = null;

        private string notStarted = SettingsNotUsed;
        private int level = 1;
        private float levelStartedAt;
        private float statusReadAt = float.MinValue;
        private HintDotStatus status;

        /* What the feedback button sends, and shows on itself. A form for a game is the Feedback Form sample. */
        private const string FeedbackText = "Test message from the sample";

        private void Awake()
        {
            if (HintDot.IsInitialized)
            {
                return;
            }

            if (settings == null)
            {
                if (Resources.Load<HintDotSettingsAsset>(HintDotSettingsAsset.ResourceName) == null)
                {
                    notStarted = NoSettings;
                }

                Debug.LogWarning("[HintDot sample] " + notStarted, this);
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
            GUILayout.BeginArea(new Rect((screenWidth - MenuWidth) / 2f, 16, MenuWidth, screenHeight - 32));
            GUILayout.FlexibleSpace();
            GUILayout.Label("Initialized: " + HintDot.IsInitialized + "   Consent: " + HintDot.Consent);
            if (!HintDot.IsInitialized)
            {
                GUILayout.Label(notStarted);
            }
            else if (HintDot.Consent == HintDotConsent.Unknown && !HintDot.OptedOut)
            {
                GUILayout.Label("In full mode nothing is collected until the player agrees: press Consent: yes.");
            }

            GUILayout.Label("Queued: " + status.Queued);
            GUILayout.Label(Sending(status.Sending));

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

            if (GUILayout.Button("Send feedback: " + FeedbackText))
            {
                HintDot.SendFeedback(FeedbackText, HintDot.FeedbackOther);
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
