using System.Collections.Generic;
using HintDotSdk.Core;

namespace HintDotSdk
{
    /// <summary>
    /// The facade calls made before <see cref="HintDot.Init"/>: tracked events (at most
    /// <see cref="MaxEvents"/>), the last opt-out choice and the last consent answer, replayed once the
    /// client starts.
    /// Not thread-safe: the facade guards it.
    /// </summary>
    internal sealed class PendingCalls
    {
        internal const int MaxEvents = 1000;

        private readonly List<KeyValuePair<string, Dictionary<string, object>>> events =
            new List<KeyValuePair<string, Dictionary<string, object>>>();

        private bool? consent;
        private bool? optOut;
        private bool overflowed;

        internal bool? Consent => consent;

        internal bool? OptOut => optOut;

        internal void Track(string name, IDictionary<string, object> props)
        {
            if (events.Count >= MaxEvents)
            {
                overflowed = true;
                return;
            }

            /* Copied: the caller may reuse its dictionary before Init. */
            events.Add(new KeyValuePair<string, Dictionary<string, object>>(name,
                props == null ? null : new Dictionary<string, object>(props)));
        }

        internal void SetConsent(bool granted)
        {
            consent = granted;
        }

        internal void SetOptOut(bool optedOut)
        {
            optOut = optedOut;
        }

        /// <summary>
        /// Applies the opt-out choice first (an opted-out client then drops the rest), the consent
        /// answer next, then the events, and empties the buffer.
        /// </summary>
        internal void ReplayInto(HintDotClient client, ILog log)
        {
            if (optOut.HasValue)
            {
                client.SetOptOut(optOut.Value);
            }

            if (consent.HasValue)
            {
                client.SetConsent(consent.Value);
            }

            foreach (KeyValuePair<string, Dictionary<string, object>> e in events)
            {
                client.Track(e.Key, e.Value);
            }

            if (overflowed)
            {
                log.Warn("More than " + MaxEvents + " events were tracked before HintDot.Init; the rest were dropped.");
            }

            Clear();
        }

        internal void Clear()
        {
            events.Clear();
            consent = null;
            optOut = null;
            overflowed = false;
        }
    }
}
