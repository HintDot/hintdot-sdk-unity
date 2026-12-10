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
        /// <see cref="HintDotMode.Full"/> waits for <see cref="HintDot.SetConsent"/>: nothing is sent before the answer,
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
        /// Logs every event queued, held or dropped and every send's outcome to the console, in any build where it
        /// is on. Off by default: warnings only, and those in the Editor and development builds.
        /// </summary>
        [Tooltip("Log every queued event and every send to the console, in any build. Off: warnings only.")]
        public bool VerboseLog;

        /// <summary>
        /// Whether each session's frame rate and quality level are sent with its end: the frames of each second of
        /// play are counted, one counter per frame on the main thread. On by default. Never counted in the Editor.
        /// </summary>
        [Tooltip("Send each session's frame rate with its end. Never counted in the Editor.")]
        public bool CollectFps = true;
    }
}
