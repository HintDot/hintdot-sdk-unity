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
        /// Both modes collect from the start without an identifier. <see cref="HintDotMode.Full"/> adds an
        /// install id after <see cref="HintDot.SetConsent"/> with <c>true</c>. <see cref="HintDotMode.Anonymous"/> never does.
        /// </summary>
        [Tooltip("Full: anonymous until the player's consent, an install id after it. Anonymous: never an identifier.")]
        public HintDotMode Mode = HintDotMode.Full;

        /// <summary>Whether unhandled exceptions become <c>error</c> events.</summary>
        [Tooltip("Send unhandled exceptions as error events.")]
        public bool ReportErrors = true;
    }
}
