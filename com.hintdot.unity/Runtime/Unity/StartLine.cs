using HintDotSdk.Core;

namespace HintDotSdk
{
    /* What the console says once the SDK has started: without it a game that waits for the player's answer is silent. */
    internal static class StartLine
    {
        public static string For(HintDotMode mode, HintDotConsent consent, bool optedOut)
        {
            if (optedOut)
            {
                return "Started, but nothing is collected: the player opted out. HintDot.SetOptOut(false) turns it on again.";
            }

            if (mode == HintDotMode.Full && consent == HintDotConsent.Unknown)
            {
                return "Started, but nothing is collected until the player agrees: call HintDot.SetConsent(true).";
            }

            if (mode == HintDotMode.Full && consent == HintDotConsent.Denied)
            {
                return "Started, but nothing is collected: the player said no. HintDot.SetConsent(true) turns it on.";
            }

            return "Started, collecting events.";
        }
    }
}
