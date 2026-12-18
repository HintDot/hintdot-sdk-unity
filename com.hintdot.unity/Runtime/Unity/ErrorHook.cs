using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// Turns Unity's log (<c>Application.logMessageReceivedThreaded</c>) into the client's reports: an unhandled
    /// exception into <see cref="HintDotClient.ReportError"/>, an error, a failed assertion, a warning or any
    /// other line into <see cref="HintDotClient.ReportLog"/>, which sends it when
    /// <see cref="HintDotSettings.ReportLevel"/> takes it. Every line also goes to
    /// <see cref="HintDotClient.AddLogLine"/>, for a player's message that attaches the log. The SDK's own lines
    /// (<see cref="UnityLog.Prefix"/>) are never sent or kept. Listens on every thread.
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
            string text = condition ?? string.Empty;
            if (type == LogType.Exception)
            {
                client.AddLogLine(text);
                Split(text, out string exceptionType, out string message);
                client.ReportError(exceptionType, message, stackTrace);
                return;
            }

            if (text.StartsWith(UnityLog.Prefix, System.StringComparison.Ordinal))
            {
                return;
            }

            client.AddLogLine(text);
            client.ReportLog(LogTypeOf(type), text, stackTrace);
        }

        /* Unity's log type as the client names it. */
        internal static HintDotLogType LogTypeOf(LogType type)
        {
            switch (type)
            {
                case LogType.Error:
                    return HintDotLogType.Error;
                case LogType.Assert:
                    return HintDotLogType.Assert;
                case LogType.Warning:
                    return HintDotLogType.Warning;
                default:
                    return HintDotLogType.Log;
            }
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
