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
    }
}
