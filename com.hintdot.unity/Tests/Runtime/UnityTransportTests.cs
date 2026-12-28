using System;
using System.Collections;
using System.Collections.Generic;
using HintDotSdk.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HintDotSdk.Tests
{
    public sealed class UnityTransportTests
    {
        private const float WaitSeconds = 10f;

        [UnityTest]
        public IEnumerator Accepted_PostsTheJsonAndReportsTheStatus()
        {
            using (var server = new CannedHttpServer("202 Accepted"))
            {
                HttpResult? result = null;
                new UnityTransport().Post(server.Url, "{\"events\":[\"é\"]}", r => result = r);
                yield return Until(() => result.HasValue);

                Assert.That(result.Value.Status, Is.EqualTo(202));
                Assert.That(result.Value.RetryAfter, Is.Null);
                Assert.That(server.Body, Is.EqualTo("{\"events\":[\"é\"]}"));
            }
        }

        [UnityTest]
        public IEnumerator TooManyRequests_CarriesRetryAfterInSeconds()
        {
            using (var server = new CannedHttpServer("429 Too Many Requests", "Retry-After: 7"))
            {
                HttpResult? result = null;
                new UnityTransport().Post(server.Url, "{}", r => result = r);
                yield return Until(() => result.HasValue);

                Assert.That(result.Value.Status, Is.EqualTo(429));
                Assert.That(result.Value.RetryAfter, Is.EqualTo(TimeSpan.FromSeconds(7)));
            }
        }

        [UnityTest]
        public IEnumerator ServerError_IsAStatusNotAMissingAnswer()
        {
            using (var server = new CannedHttpServer("503 Service Unavailable", "Retry-After: soon"))
            {
                HttpResult? result = null;
                new UnityTransport().Post(server.Url, "{}", r => result = r);
                yield return Until(() => result.HasValue);

                Assert.That(result.Value.Status, Is.EqualTo(503));
                Assert.That(result.Value.RetryAfter, Is.Null, "a Retry-After that is not seconds is ignored");
            }
        }

        [UnityTest]
        public IEnumerator RefusedConnection_IsStatusZero()
        {
            string url;
            using (var server = new CannedHttpServer("202 Accepted"))
            {
                url = server.Url;
            }

            HttpResult? result = null;
            new UnityTransport().Post(url, "{}", r => result = r);
            yield return Until(() => result.HasValue);

            Assert.That(result.Value.Status, Is.EqualTo(0));
        }

#if UNITY_EDITOR
        /*
         * Scenario N18. Unity throws from the start of the request when the project does not allow HTTP. 192.0.2.1 is an
         * address for documentation: nothing answers there, and Unity refuses before it connects.
         */
        [Test]
        public void ARequestUnityRefusesToStart_IsStatusZeroWithOneWarning()
        {
            UnityEditor.InsecureHttpOption before = UnityEditor.PlayerSettings.insecureHttpOption;
            UnityEditor.PlayerSettings.insecureHttpOption = UnityEditor.InsecureHttpOption.NotAllowed;
            try
            {
                var log = new WarningList();
                var transport = new UnityTransport(log);
                var statuses = new List<int>();
                transport.Post("http://192.0.2.1:8080/v1/events", "{}", r => statuses.Add(r.Status));
                transport.PostFile("http://192.0.2.1:8080/v1/feedback/1/save", "key", "application/gzip", null,
                    new byte[] { 1 }, null, r => statuses.Add(r.Status));

                Assert.That(statuses, Is.EqualTo(new[] { 0, 0 }), "each is answered, so the next send is not held");
                Assert.That(log.Warnings, Has.Count.EqualTo(1), "said once, not at every retry");
                Assert.That(log.Warnings[0], Does.Contain("Allow downloads over HTTP"));
            }
            finally
            {
                UnityEditor.PlayerSettings.insecureHttpOption = before;
            }
        }

        private sealed class WarningList : ILog
        {
            public readonly List<string> Warnings = new List<string>();

            public void Warn(string message)
            {
                Warnings.Add(message);
            }

            public void Info(string message)
            {
            }
        }
#endif

        private static IEnumerator Until(Func<bool> done)
        {
            float deadline = Time.realtimeSinceStartup + WaitSeconds;
            while (!done())
            {
                if (Time.realtimeSinceStartup > deadline)
                {
                    Assert.Fail("No answer within " + WaitSeconds + " s");
                }

                yield return null;
            }
        }
    }
}
