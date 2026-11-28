using System;
using System.Collections.Generic;
using HintDotSdk;
using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk.Samples
{
    /// <summary>
    /// A button per SDK call, drawn with IMGUI so the sample needs no scene setup: put it on any
    /// object in an empty scene, fill a HintDotSettings asset in Resources and press Play.
    /// </summary>
    public sealed class HintDotSampleMenu : MonoBehaviour
    {
        private int level = 1;
        private float levelStartedAt;

        private void OnGUI()
        {
            GUILayout.BeginArea(new Rect(16, 16, 280, 500));
            GUILayout.Label("Initialized: " + HintDot.IsInitialized + "   Consent: " + HintDot.Consent);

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

            if (GUILayout.Button("Flush"))
            {
                HintDot.Flush();
            }

            GUILayout.EndArea();
        }
    }
}
