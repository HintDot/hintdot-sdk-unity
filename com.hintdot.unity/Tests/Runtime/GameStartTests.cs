using HintDotSdk.Core;
using NUnit.Framework;
using UnityEngine;

namespace HintDotSdk.Tests
{
    public sealed class GameStartTests
    {
        private long age;

        private StartReadings Readings()
        {
            age = 1000;
            return new StartReadings(() => age);
        }

        private static string End(TestClient test)
        {
            test.Client.Quit();
            return test.Drain("session_end")[0];
        }

        /* Scenario B18: marks from before Init keep their own time. */
        [Test]
        public void MarksBeforeInit_KeepTheirTime()
        {
            using (var test = new TestClient())
            {
                StartReadings readings = Readings();
                readings.FirstFrame();
                age = 3000;
                readings.GameReady();
                age = 9000;
                readings.HandTo(test.Client);
                readings.GameReady();

                string end = End(test);
                Assert.That(end, Does.Contain("\"start_ms\":1000"));
                Assert.That(end, Does.Contain("\"start_ready_ms\":3000"));
            }
        }

        [Test]
        public void MarksAfterInit_GoToTheClient()
        {
            using (var test = new TestClient())
            {
                StartReadings readings = Readings();
                readings.HandTo(test.Client);
                readings.FirstFrame();
                age = 4000;
                readings.GameReady();

                string end = End(test);
                Assert.That(end, Does.Contain("\"start_ms\":1000"));
                Assert.That(end, Does.Contain("\"start_ready_ms\":4000"));
            }
        }

        /* Scenario B12: readings from before a yes are dropped, though the yes comes right after Init. */
        [Test]
        public void MarksBeforeAYes_AreDropped()
        {
            using (var test = new TestClient(HintDotMode.Full))
            {
                StartReadings readings = Readings();
                readings.FirstFrame();
                readings.HandTo(test.Client);
                test.Client.SetConsent(true);
                readings.GameReady();

                Assert.That(End(test), Does.Not.Contain("start_"));
            }
        }

        /* Scenario B19: a system time later than the engine's start is a changed clock, not a fast game. */
        [Test]
        public void AProcessYoungerThanTheEngine_IsNotBelieved()
        {
            Assert.That(ProcessStart.Plausible(1300, 400), Is.EqualTo(1300));
            Assert.That(ProcessStart.Plausible(390, 400), Is.EqualTo(390), "within the system's precision");
            Assert.That(ProcessStart.Plausible(100, 400), Is.Null);
            Assert.That(ProcessStart.Plausible(null, 400), Is.Null);
        }

        /* Scenario M11: the counters of this engine are read without an error and may be disposed twice. */
        [Test]
        public void MemoryCounters_AreReadAndDisposed()
        {
            using (var test = new TestClient())
            {
                var counters = new MemoryCounters();
                Assert.DoesNotThrow(() => counters.Read(test.Client));
                counters.Dispose();
                Assert.DoesNotThrow(() => counters.Dispose());
            }
        }

        /* Scenario M3: Android's committed memory repeats the memory in RAM, so it is not sent. */
        [Test]
        public void CommittedMemory_IsLeftOutOnAndroidOnly()
        {
            Assert.That(MemoryCounters.CommittedTells(RuntimePlatform.Android), Is.False);
            Assert.That(MemoryCounters.CommittedTells(RuntimePlatform.WindowsPlayer), Is.True);
            Assert.That(MemoryCounters.CommittedTells(RuntimePlatform.LinuxPlayer), Is.True);
            Assert.That(MemoryCounters.CommittedTells(RuntimePlatform.OSXPlayer), Is.True);
        }
    }
}
