using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using HintDotSdk.Core;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace HintDotSdk.Tests
{
    public sealed class FacadePartsTests
    {
        /* Scenario C1: a call before Init is replayed in its place, so an event before the yes is not sent. */
        [Test]
        public void Pending_ReplaysTheCallsInTheirOrder()
        {
            using (var test = new TestClient(HintDotMode.Full))
            {
                var pending = new PendingCalls();
                pending.Track("menu_opened", null);
                pending.SetConsent(true);
                var props = new Dictionary<string, object> { ["boss"] = "hydra" };
                pending.Track("boss_defeated", props);
                props["boss"] = "changed after the call";

                pending.ReplayInto(test.Client, NullLog.Instance);

                Assert.That(test.Client.Consent, Is.EqualTo(HintDotConsent.Granted));
                string queued = string.Join("\n", test.DrainQueue());
                Assert.That(queued, Does.Not.Contain("menu_opened"), "tracked before the yes");
                Assert.That(queued, Does.Contain("\"boss\":\"hydra\""), "the props were copied at the call");
                Assert.That(queued, Does.Contain("first_launch"));
                Assert.That(pending.Consent, Is.Null, "the buffer is emptied");
            }
        }

        /* Scenario C6: an opt-out before Init drops what was tracked before it. */
        [Test]
        public void Pending_ReplaysTheOptOutFirst()
        {
            using (var test = new TestClient(HintDotMode.Full))
            {
                var pending = new PendingCalls();
                pending.Track("boss_defeated", null);
                pending.SetConsent(true);
                pending.SetOptOut(true);

                pending.ReplayInto(test.Client, NullLog.Instance);

                Assert.That(test.Client.OptedOut, Is.True);
                Assert.That(test.Client.Consent, Is.EqualTo(HintDotConsent.Unknown), "the yes is ignored");
                Assert.That(test.DrainQueue(), Is.Empty);
                Assert.That(File.ReadAllText(Path.Combine(test.Client.Directory, "state.json")), Does.Not.Contain("install_id\":\""),
                    "no install was made only to be deleted");
                Assert.That(pending.OptOut, Is.Null, "the buffer is emptied");
            }
        }

        [Test]
        public void Pending_KeepsAtMostTheCapAndWarnsOnce()
        {
            using (var test = new TestClient())
            {
                var pending = new PendingCalls();
                for (int i = 0; i < PendingCalls.MaxEvents + 5; i++)
                {
                    pending.Track("tick", null);
                }

                var log = new TestClient.ListLog();
                pending.ReplayInto(test.Client, log);

                Assert.That(test.Drain("tick"), Has.Count.EqualTo(PendingCalls.MaxEvents));
                Assert.That(log.Messages, Has.Count.EqualTo(1));
            }
        }

        [Test]
        public void Init_WithoutAnEndpoint_Throws()
        {
            /* Without an endpoint Init throws before it touches the facade's state. */
            Assert.Throws<ArgumentException>(() => HintDot.Init(new HintDotSettings { DebugApiKey = "k", ApiKey = "k" }));
            Assert.Throws<ArgumentException>(() => HintDot.Init(null));
        }

        /* A feedback form opens long after Init: a message before it is dropped with a warning, not held. */
        [Test]
        public void SendFeedback_BeforeInit_WarnsAndSendsNothing()
        {
            Assume.That(HintDot.IsInitialized, Is.False, "another test started the SDK in this run");
            LogAssert.Expect(LogType.Warning, new Regex("SendFeedback was called before HintDot.Init"));

            HintDot.SendFeedback("Stuck on level 3", HintDot.FeedbackBug);

            Assert.That(HintDot.IsInitialized, Is.False);
        }

        [Test]
        public void BuildKeys_PickTheKindsOwnKeyAndNeverAnother()
        {
            var settings = new HintDotSettings { ApiKey = " release ", PlaytestApiKey = "playtest", DebugApiKey = "" };

            Assert.That(BuildKeys.For(settings, BuildKind.Release), Is.EqualTo("release"));
            Assert.That(BuildKeys.For(settings, BuildKind.Playtest), Is.EqualTo("playtest"));
            Assert.That(BuildKeys.For(settings, BuildKind.Debug), Is.Empty, "no fallback to the release key");
        }

        /* Scenario D3: the line at the start says whether anything is collected. */
        [TestCase(HintDotMode.Full, HintDotConsent.Unknown, false, "until the player agrees")]
        [TestCase(HintDotMode.Full, HintDotConsent.Denied, false, "the player said no")]
        [TestCase(HintDotMode.Full, HintDotConsent.Granted, false, "collecting events")]
        [TestCase(HintDotMode.Anonymous, HintDotConsent.Unknown, false, "collecting events")]
        [TestCase(HintDotMode.Anonymous, HintDotConsent.Unknown, true, "the player opted out")]
        public void StartLine_SaysWhetherAnythingIsCollected(HintDotMode mode, HintDotConsent consent, bool optedOut, string says)
        {
            Assert.That(StartLine.For(mode, consent, optedOut), Does.Contain(says));
        }

        [Test]
        public void BuildKeys_TheEditorIsADebugBuild()
        {
            Assert.That(BuildKeys.Current, Is.EqualTo(BuildKind.Debug));
        }
    }
}
