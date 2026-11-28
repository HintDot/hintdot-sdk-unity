using System;
using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HintDotSdk.Tests
{
    public sealed class HintDotRunnerTests
    {
        private TestClient test;
        private HintDotRunner runner;
        private int quits;

        [SetUp]
        public void CreateRunner()
        {
            test = new TestClient();
            runner = HintDotRunner.Create(test.Log);
            quits = 0;
            runner.Attach(test.Client, () => quits++);
        }

        [TearDown]
        public void DestroyRunner()
        {
            UnityEngine.Object.DestroyImmediate(runner.gameObject);
            test.Dispose();
        }

        [UnityTest]
        public IEnumerator Frames_TickTheClient()
        {
            test.Client.Track("between_frames");
            Assert.That(string.Join("\n", test.LinesOnDisk()), Does.Not.Contain("between_frames"),
                "without a background writer only a tick writes the buffer");

            yield return null;
            yield return null;

            Assert.That(string.Join("\n", test.LinesOnDisk()), Does.Contain("between_frames"));
        }

        [Test]
        public void FocusLoss_StopsCountingPlayTime()
        {
            runner.SendMessage("OnApplicationFocus", false);
            test.Clock.Advance(TimeSpan.FromMinutes(10));
            runner.SendMessage("OnApplicationFocus", true);
            test.Client.Quit();

            /* Unforwarded, the ten minutes would count as play: engaged_ms 600000. */
            Assert.That(test.Drain("session_end")[0], Does.Contain("\"engaged_ms\":0"));
        }

        [Test]
        public void Pause_StopsCountingPlayTime()
        {
            runner.SendMessage("OnApplicationPause", true);
            test.Clock.Advance(TimeSpan.FromMinutes(10));
            runner.SendMessage("OnApplicationPause", false);
            test.Client.Quit();

            Assert.That(test.Drain("session_end")[0], Does.Contain("\"engaged_ms\":0"));
        }

        [Test]
        public void ApplicationQuit_RunsTheQuitCallbackOnce()
        {
            runner.SendMessage("OnApplicationQuit");

            Assert.That(quits, Is.EqualTo(1));
        }

        [Test]
        public void Runner_IsHiddenAndSurvivesSceneLoads()
        {
            Assert.That(runner.gameObject.hideFlags & HideFlags.HideInHierarchy, Is.EqualTo(HideFlags.HideInHierarchy));
            Assert.That(runner.gameObject.scene.name, Is.EqualTo("DontDestroyOnLoad"));
        }

        [Test]
        public void Online_FollowsReachability()
        {
            Assert.That(runner.Online, Is.EqualTo(Application.internetReachability != NetworkReachability.NotReachable));
        }
    }
}
