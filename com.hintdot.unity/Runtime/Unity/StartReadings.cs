using System;
using HintDotSdk.Core;

namespace HintDotSdk
{
    /*
     * The two marks of the game's start, timed when they happen and handed to the client, or held until Init gives
     * one: a game may call Init, or GameReady, in any order. Only the first of each counts. The client drops them
     * when the player had not allowed collecting. Any thread.
     */
    internal sealed class StartReadings
    {
        private readonly object gate = new object();
        private readonly Func<long?> ageMs;
        private HintDotClient client;
        private bool closed;
        private bool framed;
        private bool ready;
        private Action<HintDotClient> held;

        /* ageMs is the process's age now, null when the system does not tell it. */
        internal StartReadings(Func<long?> ageMs)
        {
            this.ageMs = ageMs;
        }

        internal void FirstFrame()
        {
            lock (gate)
            {
                if (framed)
                {
                    return;
                }

                framed = true;
                long? at = ageMs();
                Give(c => c.FirstFrame(at));
            }
        }

        internal void GameReady()
        {
            lock (gate)
            {
                if (ready)
                {
                    return;
                }

                ready = true;
                long? at = ageMs();
                Give(c => c.GameReady(at));
            }
        }

        /* Hands over what was held and everything later. Null: the SDK stays off in this run, nothing is held. */
        internal void HandTo(HintDotClient started)
        {
            lock (gate)
            {
                client = started;
                closed = started == null;
                Action<HintDotClient> waiting = held;
                held = null;
                if (started != null)
                {
                    waiting?.Invoke(started);
                }
            }
        }

        private void Give(Action<HintDotClient> mark)
        {
            if (client != null)
            {
                mark(client);
            }
            else if (!closed)
            {
                held += mark;
            }
        }
    }
}
