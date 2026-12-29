using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// Writes the SDK's messages to the Unity console with a <c>[HintDot]</c> prefix: warnings in the Editor and
    /// development builds only, so a release build stays quiet, and info lines in every build, because they come
    /// only while <see cref="HintDotSettings.VerboseLog"/> is on, apart from the line at the start. Safe from any thread.
    /// </summary>
    public sealed class UnityLog : ILog
    {
        /// <summary>
        /// What starts every line the SDK writes to the console, so <see cref="ErrorHook"/> never sends the SDK's
        /// own lines back as the game's.
        /// </summary>
        public const string Prefix = "[HintDot] ";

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
                Debug.LogWarning(Prefix + message);
            }
        }

        /// <inheritdoc />
        public void Info(string message)
        {
            Debug.Log(Prefix + message);
        }
    }
}
