using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HintDotSdk.Tests
{
    public sealed class UnityLogTests
    {
        [Test]
        public void Enabled_WritesAPrefixedWarning()
        {
            LogAssert.Expect(LogType.Warning, "[HintDot] check the key");

            new UnityLog(true).Warn("check the key");
        }

        [Test]
        public void Disabled_WritesNothing()
        {
            new UnityLog(false).Warn("check the key");

            LogAssert.NoUnexpectedReceived();
        }

        /* Scenario D1: the core sends info only with the verbose log on, so the console shows it in any build. */
        [Test]
        public void Info_IsWrittenEvenWithWarningsOff()
        {
            LogAssert.Expect(LogType.Log, "[HintDot] Queued \"level_start\".");

            new UnityLog(false).Info("Queued \"level_start\".");
        }
    }
}
