using System;
using System.Collections.Concurrent;
using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// The hidden object that forwards Unity's frame and application events to the
    /// <see cref="HintDotClient"/>. Created by <see cref="HintDot.Init"/>. Survives scene loads.
    /// </summary>
    [AddComponentMenu("")]
    [DisallowMultipleComponent]
    internal sealed class HintDotRunner : MonoBehaviour
    {
        private HintDotClient client;
        private Action quitting;
        private ILog log;
        private MemoryCounters memory;
        private volatile bool online = true;
        private volatile bool unmetered = true;

        /* Calls from other threads that must run on the main thread, run at the next frame. */
        private readonly ConcurrentQueue<Action> mainThread = new ConcurrentQueue<Action>();
        private int quality = -1;

        /* Read by the dispatcher. internetReachability itself is read on the main thread only. */
        internal bool Online => online;

        /* False on mobile data: a feedback save waits for Wi-Fi (HintDotSettings.SaveFilesOnWifiOnly). */
        internal bool Unmetered => unmetered;

        /* Runs `call` on the main thread at the next frame. Any thread. */
        internal void RunOnMainThread(Action call)
        {
            mainThread.Enqueue(call);
        }

        internal static HintDotRunner Create(ILog log)
        {
            var host = new GameObject("[HintDot]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(host);
            HintDotRunner runner = host.AddComponent<HintDotRunner>();
            runner.log = log;
            runner.ReadReachability();
            return runner;
        }

        /* onQuit runs on OnApplicationQuit, which the Editor raises when Play mode stops too. */
        internal void Attach(HintDotClient attached, Action onQuit, bool readMemory = false)
        {
            client = attached;
            quitting = onQuit;
            if (readMemory && memory == null)
            {
                memory = new MemoryCounters();
            }
        }

        private void OnDestroy()
        {
            memory?.Dispose();
            memory = null;
        }

        private void Update()
        {
            ReadReachability();
            while (mainThread.TryDequeue(out Action call))
            {
                try
                {
                    call();
                }
                catch (Exception e)
                {
                    log?.Warn("A HintDot callback threw: " + e.Message);
                }
            }

            Safely(c =>
            {
                ReadQuality(c);
                c.Frame();
                memory?.Read(c);
                c.Tick();
            });
        }

        /* The quality level is handed in when it changes: QualitySettings.names makes an array at each read. */
        private void ReadQuality(HintDotClient c)
        {
            int level = QualitySettings.GetQualityLevel();
            if (level == quality)
            {
                return;
            }

            quality = level;
            string[] names = QualitySettings.names;
            c.SetQuality(level >= 0 && level < names.Length ? names[level] : null);
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            Safely(c => c.OnFocus(hasFocus));
            SendIfLeaving(!hasFocus);
        }

        private void OnApplicationPause(bool paused)
        {
            Safely(c => c.OnPause(paused));
            SendIfLeaving(paused);
        }

        /*
         * A browser gives no quit callback, and a hidden tab runs no frames: the heartbeat that losing focus
         * queued is sent now, not at the next frame, which may come only with the player's next visit.
         */
        private void SendIfLeaving(bool leaving)
        {
            if (leaving && HintDot.Browser)
            {
                Safely(c => c.Tick());
            }
        }

        private void OnApplicationQuit()
        {
            Safely(_ => quitting?.Invoke());
        }

        private void ReadReachability()
        {
            NetworkReachability reachability = Application.internetReachability;
            online = reachability != NetworkReachability.NotReachable;
            /* Wi-Fi or a cable. A desktop on a phone's hotspot reads as this too: the OS does not say. */
            unmetered = reachability == NetworkReachability.ReachableViaLocalAreaNetwork;
        }

        private void Safely(Action<HintDotClient> call)
        {
            if (client == null)
            {
                return;
            }

            try
            {
                call(client);
            }
            catch (Exception e)
            {
                /* The core does not throw by contract. If it ever does, the game still runs. */
                log.Warn("Internal error: " + e);
            }
        }
    }
}
