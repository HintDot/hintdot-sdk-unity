using System;
using System.Collections;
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
