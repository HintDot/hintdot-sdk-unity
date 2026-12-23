using System;
using System.Collections.Generic;
using System.IO;
using HintDotSdk.Core;

namespace HintDotSdk.Tests
{
    /// <summary>
    /// A started <see cref="HintDotClient"/> in a temp folder with a hand-moved clock, a transport that never
    /// answers and writes done at each tick, so a test reads what was queued from disk. Dispose
    /// quits the client and deletes the folder.
    /// </summary>
    public sealed class TestClient : IDisposable
    {
        private readonly string folder;

        /// <param name="mode">anonymous never has an install id. Full gets one at <see cref="HintDotClient.SetConsent"/></param>
        /// <param name="level">which log lines <see cref="HintDotClient.ReportLog"/> sends</param>
        public TestClient(HintDotMode mode = HintDotMode.Anonymous, HintDotReportLevel level = HintDotReportLevel.Warnings)
        {
            folder = Path.Combine(Path.GetTempPath(), "hintdot-unity-tests-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(folder);
            Client = new HintDotClient(
                new HintDotConfig { ApiKey = "test-key", Endpoint = "http://127.0.0.1:9", Mode = mode, ReportLevel = level },
                new HintDotHost
                {
                    Clock = Clock,
                    Transport = new SilentTransport(),
                    DataDirectory = folder,
                    Log = Log,
                    BackgroundWrites = false,
                });
            Client.Start();
        }

        /// <summary>The client's clock. Starts at 2026-11-21 12:00 UTC and moves only when told.</summary>
        public readonly ManualClock Clock = new ManualClock();

        /// <summary>The warnings the client logged.</summary>
        public readonly ListLog Log = new ListLog();

        /// <summary>The started client.</summary>
        public HintDotClient Client { get; }

        /// <summary>The lines in <c>current.ndjson</c> as on disk now, without writing the buffer first.</summary>
        public List<string> LinesOnDisk()
        {
            string current = Path.Combine(Client.Directory, "queue", "current.ndjson");
            return File.Exists(current) ? new List<string>(File.ReadAllLines(current)) : new List<string>();
        }

        /// <summary>Every queued event, buffered ones included. Empties the queue.</summary>
        public List<string> DrainQueue()
        {
            Client.Queue.Seal();
            var lines = new List<string>();
            QueuedFile file = Client.Queue.Oldest();
            while (file != null)
            {
                lines.AddRange(file.Lines);
                Client.Queue.Delete(file);
                file = Client.Queue.Oldest();
            }

            return lines;
        }

        /// <summary>The queued lines whose event name is <paramref name="name"/>. Empties the queue.</summary>
        public List<string> Drain(string name)
        {
            return DrainQueue().FindAll(line => line.Contains("\"name\":\"" + name + "\""));
        }

        /// <inheritdoc />
        public void Dispose()
        {
            Client.Quit();
            Directory.Delete(folder, true);
        }

        /// <summary>A clock that moves only by <see cref="Advance"/>.</summary>
        public sealed class ManualClock : IClock
        {
            private DateTime now = new DateTime(2026, 11, 21, 12, 0, 0, DateTimeKind.Utc);

            /// <inheritdoc />
            public DateTime UtcNow
            {
                get
                {
                    lock (this)
                    {
                        return now;
                    }
                }
            }

            /// <summary>Moves the clock forward.</summary>
            public void Advance(TimeSpan by)
            {
                lock (this)
                {
                    now += by;
                }
            }
        }

        /// <summary>Keeps the warnings. Safe from any thread.</summary>
        public sealed class ListLog : ILog
        {
            private readonly List<string> messages = new List<string>();

            /// <summary>A copy of the warnings so far.</summary>
            public List<string> Messages
            {
                get
                {
                    lock (messages)
                    {
                        return new List<string>(messages);
                    }
                }
            }

            /// <inheritdoc />
            public void Warn(string message)
            {
                lock (messages)
                {
                    messages.Add(message);
                }
            }

            /// <summary>Discarded: these tests check warnings only, and the verbose log is off.</summary>
            public void Info(string message)
            {
            }
        }

        private sealed class SilentTransport : ITransport
        {
            public void Post(string url, string json, Action<HttpResult> done)
            {
                /* Never answers: the tests read the queue, not the network. */
            }

            public void PostFile(string url, string apiKey, string contentType, IDictionary<string, string> headers,
                byte[] body, string path, Action<HttpResult> done)
            {
                /* Never answers, as Post. */
            }
        }
    }
}
