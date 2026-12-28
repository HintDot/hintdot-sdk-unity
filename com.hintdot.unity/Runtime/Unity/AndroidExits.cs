using System;
using System.Collections.Generic;
using HintDotSdk.Core;
#if UNITY_ANDROID && !UNITY_EDITOR
using System.Threading;
using UnityEngine;
#endif

namespace HintDotSdk
{
    /*
     * Android's records of how earlier runs of the game ended (ApplicationExitInfo, Android 11 and later). Our own
     * process needs no permission for them. Only the reason, the time, the process id and the importance are read:
     * neither the thread dump nor the description leaves the device.
     */
    internal static class AndroidExits
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        /* The first Android that keeps the records. */
        private const int FirstApi = 30;

        /* A player who starts the game often still finds the last session's run among these. */
        private const int MostRecords = 16;

        /* This run's process id, 0 below Android 11 or when it cannot be read: then no records are asked for. */
        internal static int ProcessId()
        {
            try
            {
                using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                using (var process = new AndroidJavaClass("android.os.Process"))
                {
                    return version.GetStatic<int>("SDK_INT") < FirstApi ? 0 : process.CallStatic<int>("myPid");
                }
            }
            catch (Exception e)
            {
                /* Analytics never breaks the game. */
                Debug.LogWarning(UnityLog.Prefix + "Could not read the game's process id: " + e.Message);
                return 0;
            }
        }

        /* Reads the records on the thread that made it, Unity's main one: another thread is not attached to Java. */
        internal static Func<IReadOnlyList<ProcessExit>> Reader()
        {
            int main = Thread.CurrentThread.ManagedThreadId;
            return () => Thread.CurrentThread.ManagedThreadId == main ? Read() : null;
        }

        /* A Java exception goes to the caller, which logs it and goes on without records. */
        private static IReadOnlyList<ProcessExit> Read()
        {
            var exits = new List<ProcessExit>();
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var manager = activity.Call<AndroidJavaObject>("getSystemService", "activity"))
            using (var records = manager.Call<AndroidJavaObject>("getHistoricalProcessExitReasons",
                       activity.Call<string>("getPackageName"), 0, MostRecords))
            {
                int count = records.Call<int>("size");
                for (int i = 0; i < count; i++)
                {
                    using (var record = records.Call<AndroidJavaObject>("get", i))
                    {
                        exits.Add(new ProcessExit
                        {
                            ProcessId = record.Call<int>("getPid"),
                            At = DateTimeOffset.FromUnixTimeMilliseconds(record.Call<long>("getTimestamp")).UtcDateTime,
                            Reason = record.Call<int>("getReason"),
                            Importance = record.Call<int>("getImportance"),
                        });
                    }
                }
            }

            return exits;
        }
#else
        internal static int ProcessId()
        {
            return 0;
        }

        internal static Func<IReadOnlyList<ProcessExit>> Reader()
        {
            return null;
        }
#endif
    }
}
