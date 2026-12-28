using System;
using HintDotSdk.Core;
using UnityEngine;
#if UNITY_STANDALONE_LINUX && !UNITY_EDITOR
using System.IO;
#endif
#if (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX || UNITY_STANDALONE_LINUX) && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif

namespace HintDotSdk
{
    /*
     * When the operating system started the game's process. Unity's own clock is no answer: it starts with the
     * engine, up to a second later (measured 2026-12-25). Read in desktop players only.
     */
    internal static class ProcessStart
    {
        /* How far the system may seem later than the engine's clock before it is taken for wrong: its own precision. */
        private const double ToleranceMs = 50;

        /*
         * The process's age in milliseconds. Null in the Editor, on a phone, a console or in a browser, when the
         * system call fails, and when the answer is younger than the engine: the device clock was changed since.
         */
        internal static long? AgeMs()
        {
            try
            {
                return Plausible(Read(), Time.realtimeSinceStartupAsDouble * 1000);
            }
            catch (Exception e)
            {
                /* A missing library or entry point too: analytics never breaks the game. */
                Debug.LogWarning(UnityLog.Prefix + "Could not read when the game started: " + e.Message);
                return null;
            }
        }

        internal static long? Plausible(long? ageMs, double engineMs)
        {
            return ageMs >= engineMs - ToleranceMs ? ageMs : null;
        }

#if UNITY_STANDALONE_WIN && !UNITY_EDITOR
        private static long? Read()
        {
            if (!GetProcessTimes(GetCurrentProcess(), out long created, out _, out _, out _))
            {
                return null;
            }

            return (DateTime.UtcNow.ToFileTimeUtc() - created) / TimeSpan.TicksPerMillisecond;
        }

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool GetProcessTimes(IntPtr process, out long created, out long exited, out long kernel,
            out long user);
#elif UNITY_STANDALONE_LINUX && !UNITY_EDITOR
        /* _SC_CLK_TCK. */
        private const int ClockTicks = 2;

        private static long? Read()
        {
            return ProcessAge.FromLinux(File.ReadAllText("/proc/self/stat"), File.ReadAllText("/proc/uptime"),
                sysconf(ClockTicks).ToInt64());
        }

        [DllImport("libc")]
        private static extern IntPtr sysconf(int name);
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
        /* CTL_KERN, KERN_PROC, KERN_PROC_PID. */
        private const int Kernel = 1;
        private const int Process = 14;
        private const int ById = 1;

        /* struct kinfo_proc is 648 bytes and begins with the start time: 8 bytes of seconds, 4 of microseconds. */
        private const int InfoBytes = 648;

        private static long? Read()
        {
            var info = new byte[InfoBytes];
            var size = new IntPtr(info.Length);
            int[] name = { Kernel, Process, ById, getpid() };
            if (sysctl(name, (uint)name.Length, info, ref size, IntPtr.Zero, IntPtr.Zero) != 0 || size.ToInt64() < 12)
            {
                return null;
            }

            long startedMs = BitConverter.ToInt64(info, 0) * 1000 + BitConverter.ToInt32(info, 8) / 1000;
            return startedMs > 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - startedMs : (long?)null;
        }

        [DllImport("libc")]
        private static extern int getpid();

        [DllImport("libc")]
        private static extern int sysctl(int[] name, uint nameLength, byte[] value, ref IntPtr valueSize, IntPtr newValue,
            IntPtr newSize);
#else
        private static long? Read()
        {
            return null;
        }
#endif
    }
}
