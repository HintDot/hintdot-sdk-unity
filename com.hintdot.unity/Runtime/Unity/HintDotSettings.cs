using System;
using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// What the developer configures, for <see cref="HintDot.Init"/> in code or inside a
    /// <see cref="HintDotSettingsAsset"/> for initialisation without code.
    /// </summary>
    [Serializable]
    public sealed class HintDotSettings
    {
        /// <summary>The debug app's key: the Editor and development builds. Empty: they send nothing.</summary>
        /// <remarks>Listed first: it is the key a developer fills in first, to try the SDK in the Editor.</remarks>
        [Tooltip("The debug app's key: the Editor and development builds. Empty: they send nothing.")]
        public string DebugApiKey = string.Empty;

        /// <summary>
        /// The playtest app's key: regular builds with the scripting define <c>HINTDOT_PLAYTEST</c>. Empty: such
        /// builds send nothing.
        /// </summary>
        [Tooltip("The playtest app's key: regular builds with the HINTDOT_PLAYTEST scripting define. Empty: they send nothing.")]
        public string PlaytestApiKey = string.Empty;

        /// <summary>The release app's key: regular builds without <c>HINTDOT_PLAYTEST</c>. Required.</summary>
        [Tooltip("The release app's key: regular builds sent to players.")]
        public string ApiKey = string.Empty;

        /// <summary>The service's base URL, <c>https://api.hintdot.com</c>. Required.</summary>
        [Tooltip("The service's base URL: https://api.hintdot.com")]
        public string Endpoint = string.Empty;

        /// <summary>
        /// <see cref="HintDotMode.Full"/> waits for <see cref="HintDot.SetConsent"/>: nothing is collected before the answer,
        /// everything with an install id after a <c>true</c>, nothing after a <c>false</c>.
        /// <see cref="HintDotMode.Anonymous"/> collects from the start without an identifier, for every player: it is
        /// the developer's choice for the whole game, never a fallback after a player's "no".
        /// </summary>
        [Tooltip("Full: nothing until the player's consent, an install id after a yes, nothing after a no. " +
                 "Anonymous: every player from the start, never an identifier.")]
        public HintDotMode Mode = HintDotMode.Full;

        /// <summary>
        /// What is sent of Unity's exceptions and log, each level with what the ones before it send:
        /// <see cref="HintDotReportLevel.None"/> (nothing), <see cref="HintDotReportLevel.Exceptions"/> (unhandled
        /// exceptions), <see cref="HintDotReportLevel.Errors"/> (adds <c>Debug.LogError</c>, failed assertions and
        /// Unity's own errors), <see cref="HintDotReportLevel.Warnings"/> (adds warnings, the default) or
        /// <see cref="HintDotReportLevel.Logs"/> (adds every <c>Debug.Log</c>). Each distinct line is sent once per
        /// session.
        /// </summary>
        [Tooltip("What is sent: None, Exceptions, Errors (adds logged errors), Warnings (adds warnings) or Logs " +
                 "(every line). Each distinct line once per session.")]
        public HintDotReportLevel ReportLevel = HintDotReportLevel.Warnings;

        /// <summary>
        /// Logs every event queued or dropped and every send's outcome to the console, in any build where it
        /// is on. Off by default: a line at the start and warnings, and those in the Editor and development builds only.
        /// </summary>
        [Tooltip("Log every queued event and every send to the console, in any build. Off: a line at the start and warnings only.")]
        public bool VerboseLog;

        /// <summary>
        /// Whether each session's frame rate and quality level are sent with its end: the frames of each second of
        /// play are counted, one counter per frame on the main thread. On by default. Never counted in the Editor.
        /// </summary>
        [Tooltip("Send each session's frame rate with its end. Never counted in the Editor.")]
        public bool CollectFps = true;

        /// <summary>
        /// Whether the memory the game takes is sent with each session's end: the highest of a reading a second and
        /// the median. On by default. Never read in the Editor.
        /// </summary>
        [Tooltip("Send the memory the game takes with each session's end. Never read in the Editor.")]
        public bool CollectMemory = true;

        /// <summary>
        /// Whether the end of the first session of a launch carries how long the game took to start: to its first
        /// frame, and to <see cref="HintDot.GameReady"/> when the game calls it. On by default. Never timed in the
        /// Editor.
        /// </summary>
        [Tooltip("Send how long the game took to start. Never timed in the Editor.")]
        public bool CollectStartup = true;

        /// <summary>
        /// The long side of a feedback screenshot (<see cref="HintDot.CaptureFeedbackScreenshot"/>): a larger screen is
        /// scaled down to it, a smaller one is kept as it is. <see cref="HintDotScreenshotSize.Medium"/> (1280 pixels)
        /// by default. A picture larger than the service accepts is not sent, with a console warning, and the message
        /// still goes.
        /// </summary>
        [Tooltip("The long side of a feedback screenshot. A larger screen is scaled down to it.")]
        public HintDotScreenshotSize ScreenshotSize = HintDotScreenshotSize.Medium;

        /// <summary>
        /// The JPEG quality of a feedback screenshot, 1 (smallest file) to 100 (best picture). 75 by default. Values
        /// outside are clamped.
        /// </summary>
        [Tooltip("The JPEG quality of a feedback screenshot: 1 is the smallest file, 100 the best picture.")]
        [Range(1, 100)]
        public int ScreenshotQuality = DefaultScreenshotQuality;

        /// <summary>The default <see cref="ScreenshotQuality"/>, as Sentry's screenshots: a few hundred KB at 1280.</summary>
        public const int DefaultScreenshotQuality = 75;

        /// <summary>
        /// Whether a feedback message's save file (<see cref="HintDot.CaptureFeedbackSave"/>) waits for Wi-Fi or a
        /// cable before it is uploaded, so a player's mobile data is not spent on a large file. On by default. The message
        /// and its screenshot never wait.
        /// </summary>
        [Tooltip("Upload a feedback save file only over Wi-Fi or a cable. The message and its screenshot never wait.")]
        public bool SaveFilesOnWifiOnly = true;

        /// <summary>
        /// The most space, in megabytes, that the screenshots and saves of feedback messages take on the player's disk
        /// while they wait to be sent, without a connection for example. 200 by default. Past it the oldest file is
        /// dropped with a console warning, and its message still goes. The files of the newest message are kept whatever
        /// their size. Without consent files wait in memory instead, at most 25 MB of them.
        /// </summary>
        [Tooltip("The most space, in MB, that feedback screenshots and saves take on the player's disk while they wait to be sent. Past it the oldest file goes, its message is still sent.")]
        [Min(1)]
        public int MaxFeedbackFilesMb = 200;
    }
}
