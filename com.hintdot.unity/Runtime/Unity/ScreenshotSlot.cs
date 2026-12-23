using System;

namespace HintDotSdk
{
    /*
     * Decides which picture the client keeps for the next feedback message when a capture, an edit and a send overlap.
     * A capture's JPEG arrives later, on a worker thread: it is kept only when nothing newer came first (another
     * capture, an edited picture or a send). Every call holds the lock it was given, the facade's own, so the check and
     * the keep are one step.
     */
    internal sealed class ScreenshotSlot
    {
        private readonly object gate;
        private int turn;

        internal ScreenshotSlot(object gate)
        {
            this.gate = gate;
        }

        /*
         * A capture starts: the kept picture is dropped through `keep`, and the returned callback keeps the capture's
         * JPEG through `keep` unless something newer came first.
         */
        internal Action<byte[]> StartCapture(Action<byte[]> keep)
        {
            int mine;
            lock (gate)
            {
                mine = ++turn;
                keep(null);
            }

            return jpeg =>
            {
                lock (gate)
                {
                    if (mine == turn)
                    {
                        keep(jpeg);
                    }
                }
            };
        }

        /* An edited picture, or null, replaces the kept one at once, and a capture still running keeps nothing. */
        internal void Replace(Action<byte[]> keep, byte[] jpeg)
        {
            lock (gate)
            {
                turn++;
                keep(jpeg);
            }
        }

        /* A message was sent: a capture still running keeps nothing for the next one. */
        internal void Sent()
        {
            lock (gate)
            {
                turn++;
            }
        }
    }
}
