using System;
using HintDotSdk.Core;
using Unity.Profiling;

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

        internal void Read(HintDotClient client)
        {
            client.Memory(Value(used), Value(committed));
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
