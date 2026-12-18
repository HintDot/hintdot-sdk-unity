using System.Collections.Generic;
using HintDotSdk.Core;

namespace HintDotSdk
{
    /// <summary>
    /// The facade calls made before <see cref="HintDot.Init"/>: tracked events (at most
    /// <see cref="MaxEvents"/>), consent answers and opt-out choices, replayed in their order once the client
    /// starts, so an event tracked before a "yes" is dropped as it would be after Init.
    /// Not thread-safe: the facade guards it.
    /// </summary>
    internal sealed class PendingCalls
    {
        internal const int MaxEvents = 1000;

        private readonly List<Call> calls = new List<Call>();
        private int events;

        private bool? consent;
        private bool? optOut;
        private bool overflowed;

        internal bool? Consent => consent;

        internal bool? OptOut => optOut;

        internal void Track(string name, IDictionary<string, object> props)
        {
            if (events >= MaxEvents)
            {
                overflowed = true;
                return;
            }

            events++;
            /* Copied: the caller may reuse its dictionary before Init. */
            calls.Add(Call.OfTrack(name, props == null ? null : new Dictionary<string, object>(props)));
        }

        internal void SetConsent(bool granted)
        {
            consent = granted;
            calls.Add(Call.OfConsent(granted));
        }

        internal void SetOptOut(bool optedOut)
        {
            optOut = optedOut;
            calls.Add(Call.OfOptOut(optedOut));
        }

        /// <summary>
        /// Replays the calls in their order and empties the buffer. A last opt-out choice of <c>true</c> is
        /// applied alone: the player opted out before Init, so no session or install id is made only to be
        /// deleted by it.
        /// </summary>
        internal void ReplayInto(HintDotClient client, ILog log)
        {
            if (optOut == true)
            {
                client.SetOptOut(true);
                Clear();
                return;
            }

            foreach (Call call in calls)
            {
                switch (call.Kind)
                {
                    case CallKind.Track:
                        client.Track(call.Name, call.Props);
                        break;
                    case CallKind.Consent:
                        client.SetConsent(call.Value);
                        break;
                    default:
                        client.SetOptOut(call.Value);
                        break;
                }
            }

            if (overflowed)
            {
                log.Warn("More than " + MaxEvents + " events were tracked before HintDot.Init; the rest were dropped.");
            }

            Clear();
        }

        internal void Clear()
        {
            calls.Clear();
            events = 0;
            consent = null;
            optOut = null;
            overflowed = false;
        }

        private enum CallKind
        {
            Track,
            Consent,
            OptOut,
        }

        /* One call as it was made: an event with its props, or a consent or opt-out value. */
        private struct Call
        {
            internal CallKind Kind;
            internal string Name;
            internal Dictionary<string, object> Props;
            internal bool Value;

            internal static Call OfTrack(string name, Dictionary<string, object> props)
            {
                return new Call { Kind = CallKind.Track, Name = name, Props = props };
            }

            internal static Call OfConsent(bool granted)
            {
                return new Call { Kind = CallKind.Consent, Value = granted };
            }

            internal static Call OfOptOut(bool optedOut)
            {
                return new Call { Kind = CallKind.OptOut, Value = optedOut };
            }
        }
    }
}
