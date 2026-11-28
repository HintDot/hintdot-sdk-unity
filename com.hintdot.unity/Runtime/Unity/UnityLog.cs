using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// Writes the SDK's warnings to the Unity console with a <c>[HintDot]</c> prefix, in the Editor and
    /// development builds only: a release build stays quiet. Safe from any thread.
    /// </summary>
    public sealed class UnityLog : ILog
    {
        private readonly bool enabled;

        /// <param name="enabled">false discards every message</param>
        public UnityLog(bool enabled)
        {
            this.enabled = enabled;
        }

        /// <inheritdoc />
        public void Warn(string message)
        {
            if (enabled)
            {
                Debug.LogWarning("[HintDot] " + message);
            }
        }
    }
}
