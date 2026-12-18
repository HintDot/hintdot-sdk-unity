using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using HintDotSdk.Core;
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

        /* Scenario P5: every line the game logs is kept for a message that attaches the log, the SDK's own are not. */
        [Test]
        public void LoggedLines_AreKeptForAMessagesAttachedLog()
        {
            using (var test = new TestClient())
            {
                var hook = new ErrorHook(test.Client);
                hook.Attach();
                try
                {
                    Debug.Log("a plain line");
                    Debug.Log(UnityLog.Prefix + "the SDK's own line");
                }
                finally
                {
                    hook.Detach();
                }

                test.Client.SendFeedback("It broke", HintDot.FeedbackBug, attachDetails: true);

                List<string> messages = test.Drain(FeedbackRules.EventName);
                Assert.That(messages, Has.Count.EqualTo(1));
                Assert.That(messages[0], Does.Contain("\"log\":\"a plain line\""));
                Assert.That(messages[0], Does.Not.Contain("the SDK's own line"));
            }
        }

        /* Scenario P5: an exception's line is kept for a message's attached log too. */
        [Test]
        public void LoggedException_IsKeptForAMessagesAttachedLog()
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

                test.Client.SendFeedback("It broke", attachDetails: true);

                List<string> messages = test.Drain(FeedbackRules.EventName);
                Assert.That(messages, Has.Count.EqualTo(1));
                Assert.That(messages[0], Does.Contain("\"log\":\"InvalidOperationException: boom\""));
            }
        }

        /* Scenario E8: Unity's log types map to the client's, each to its own event. */
        [TestCase(LogType.Error, HintDotLogType.Error)]
        [TestCase(LogType.Assert, HintDotLogType.Assert)]
        [TestCase(LogType.Warning, HintDotLogType.Warning)]
        [TestCase(LogType.Log, HintDotLogType.Log)]
        public void LogTypeOf_NamesUnitysTypeAsTheClientDoes(LogType unity, HintDotLogType client)
        {
            Assert.That(ErrorHook.LogTypeOf(unity), Is.EqualTo(client));
        }

        /* Scenario E8: the default level sends errors and warnings, not other lines. */
        [Test]
        public void ErrorsAndWarnings_AreSentAndOtherLinesAreNot()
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
                    Debug.Log("a plain line");
                }
                finally
                {
                    hook.Detach();
                }

                List<string> queued = test.DrainQueue();
                List<string> errors = queued.FindAll(line => line.Contains("\"name\":\"error\""));
                Assert.That(errors, Has.Count.EqualTo(1));
                Assert.That(errors[0], Does.Contain("\"type\":\"LogError\""));
                Assert.That(errors[0], Does.Contain("\"message\":\"an error line\""));
                Assert.That(queued.FindAll(line => line.Contains("\"name\":\"warning\"")), Has.Count.EqualTo(1));
                Assert.That(queued.FindAll(line => line.Contains("\"name\":\"log\"")), Is.Empty);
            }
        }

        /* Scenario E11: the SDK's own console lines are never sent as the game's. */
        [Test]
        public void TheSdksOwnLines_AreNotSent()
        {
            using (var test = new TestClient(level: HintDotReportLevel.Logs))
            {
                var hook = new ErrorHook(test.Client);
                hook.Attach();
                try
                {
                    Debug.LogWarning(UnityLog.Prefix + "an event was refused");
                    Debug.Log(UnityLog.Prefix + "queued level_start");
                }
                finally
                {
                    hook.Detach();
                }

                List<string> queued = test.DrainQueue();
                Assert.That(queued.FindAll(line => line.Contains("\"name\":\"warning\"") || line.Contains("\"name\":\"log\"")),
                    Is.Empty);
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
