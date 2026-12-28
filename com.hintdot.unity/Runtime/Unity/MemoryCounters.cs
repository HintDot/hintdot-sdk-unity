using System;
using HintDotSdk.Core;
using Unity.Profiling;
using UnityEngine;

namespace HintDotSdk
{
    /*
     * Unity's counters of the memory the process takes, which work in release builds too: what it holds in RAM and
     * what the system promised it. A platform without one reads 0. Main thread only.
     */
    internal sealed class MemoryCounters : IDisposable
    {
        private ProfilerRecorder used = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "System Used Memory");
        private ProfilerRecorder committed = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "App Committed Memory");
        private readonly bool committedTells = CommittedTells(Application.platform);

        /*
         * Whether the committed memory says more than the memory in RAM. Not on Android, where Unity gave the same
         * number for both (2022.3 on Android 14, 2026-12-25), so it is not sent from there.
         */
        internal static bool CommittedTells(RuntimePlatform platform)
        {
            return platform != RuntimePlatform.Android;
        }

        internal void Read(HintDotClient client)
        {
            client.Memory(Value(used), committedTells ? Value(committed) : 0);
        }

        public void Dispose()
        {
            used.Dispose();
            committed.Dispose();
        }

        private static long Value(ProfilerRecorder counter)
        {
            return counter.Valid ? counter.LastValue : 0;
        }
    }
}
