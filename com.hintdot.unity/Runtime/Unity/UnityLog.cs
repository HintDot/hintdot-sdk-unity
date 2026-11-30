using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// Writes the SDK's messages to the Unity console with a <c>[HintDot]</c> prefix: warnings in the Editor and
    /// development builds only, so a release build stays quiet, and info lines in every build, because the core
    /// sends them only while <see cref="HintDotSettings.VerboseLog"/> is on. Safe from any thread.
    /// </summary>
    public sealed class UnityLog : ILog
    {
        private readonly bool warnings;

        /// <param name="warnings">false discards every warning</param>
        public UnityLog(bool warnings)
        {
            this.warnings = warnings;
        }

        /// <inheritdoc />
        public void Warn(string message)
        {
            if (warnings)
            {
                Debug.LogWarning("[HintDot] " + message);
            }
        }

        /// <inheritdoc />
        public void Info(string message)
        {
            Debug.Log("[HintDot] " + message);
        }
    }
}
