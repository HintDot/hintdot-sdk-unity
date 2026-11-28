using System;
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
        private volatile bool online = true;

        /* Read by the dispatcher. internetReachability itself is read on the main thread only. */
        internal bool Online => online;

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
        internal void Attach(HintDotClient attached, Action onQuit)
        {
            client = attached;
            quitting = onQuit;
        }

        private void Update()
        {
            ReadReachability();
            Safely(c => c.Tick());
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            Safely(c => c.OnFocus(hasFocus));
        }

        private void OnApplicationPause(bool paused)
        {
            Safely(c => c.OnPause(paused));
        }

        private void OnApplicationQuit()
        {
            Safely(_ => quitting?.Invoke());
        }

        private void ReadReachability()
        {
            online = Application.internetReachability != NetworkReachability.NotReachable;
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
