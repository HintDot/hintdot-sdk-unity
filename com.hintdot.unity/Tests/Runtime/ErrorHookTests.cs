using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HintDotSdk.Tests
{
    public sealed class ErrorHookTests
    {
        [TestCase("NullReferenceException: Object reference not set", "NullReferenceException", "Object reference not set")]
        [TestCase("MyGame.SaveException: disk full: E:", "MyGame.SaveException", "disk full: E:")]
        [TestCase("Something broke: badly", "Exception", "Something broke: badly")]
        [TestCase("no colon here", "Exception", "no colon here")]
        public void Split_SeparatesTheTypeFromTheMessage(string condition, string type, string message)
        {
            ErrorHook.Split(condition, out string splitType, out string splitMessage);

            Assert.That(splitType, Is.EqualTo(type));
            Assert.That(splitMessage, Is.EqualTo(message));
        }

        [Test]
        public void LoggedException_BecomesAnErrorEvent()
        {
            using (var test = new TestClient())
            {
                var hook = new ErrorHook(test.Client);
                hook.Attach();
                try
                {
                    LogAssert.Expect(LogType.Exception, new Regex("boom"));
                    Debug.LogException(new InvalidOperationException("boom"));
                }
                finally
                {
                    hook.Detach();
                }

                List<string> errors = test.Drain("error");
                Assert.That(errors, Has.Count.EqualTo(1));
                Assert.That(errors[0], Does.Contain("\"type\":\"InvalidOperationException\""));
                Assert.That(errors[0], Does.Contain("\"message\":\"boom\""));
            }
        }

        [Test]
        public void ErrorsAndWarnings_AreNotExceptions()
        {
            using (var test = new TestClient())
            {
                var hook = new ErrorHook(test.Client);
                hook.Attach();
                try
                {
                    LogAssert.Expect(LogType.Error, "an error line");
                    Debug.LogError("an error line");
                    Debug.LogWarning("a warning line");
                }
                finally
                {
                    hook.Detach();
                }

                Assert.That(test.Drain("error"), Is.Empty);
            }
        }

        [Test]
        public void Detached_StopsListening()
        {
            using (var test = new TestClient())
            {
                var hook = new ErrorHook(test.Client);
                hook.Attach();
                hook.Detach();

                LogAssert.Expect(LogType.Exception, new Regex("after detach"));
                Debug.LogException(new InvalidOperationException("after detach"));

                Assert.That(test.Drain("error"), Is.Empty);
            }
        }
    }
}
