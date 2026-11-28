using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// Turns unhandled exceptions from Unity's log (<c>Application.logMessageReceivedThreaded</c>, type
    /// <c>Exception</c>) into <see cref="HintDotClient.ReportError"/> calls. Listens on every thread.
    /// </summary>
    internal sealed class ErrorHook
    {
        private readonly HintDotClient client;

        internal ErrorHook(HintDotClient client)
        {
            this.client = client;
        }

        internal void Attach()
        {
            Application.logMessageReceivedThreaded += OnLog;
        }

        internal void Detach()
        {
            Application.logMessageReceivedThreaded -= OnLog;
        }

        private void OnLog(string condition, string stackTrace, LogType type)
        {
            if (type != LogType.Exception)
            {
                return;
            }

            Split(condition ?? string.Empty, out string exceptionType, out string message);
            client.ReportError(exceptionType, message, stackTrace);
        }

        /* Unity writes an exception as "NullReferenceException: Object reference not set ...". */
        internal static void Split(string condition, out string type, out string message)
        {
            int colon = condition.IndexOf(": ", System.StringComparison.Ordinal);
            if (colon > 0 && condition.IndexOf(' ', 0, colon) < 0)
            {
                type = condition.Substring(0, colon);
                message = condition.Substring(colon + 2);
                return;
            }

            type = "Exception";
            message = condition;
        }
    }
}
