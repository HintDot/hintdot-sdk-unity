using System;
using System.Collections.Generic;
using HintDotSdk.Core;
using UnityEngine;

namespace HintDotSdk
{
    /// <summary>
    /// The SDK's entry point. Started automatically by a
    /// <c>Resources/HintDotSettings</c> asset (<see cref="HintDotSettingsAsset"/>) or by <see cref="Init"/>.
    /// </summary>
    /// <remarks>
    /// <see cref="Track"/>, the level calls, <see cref="SetConsent"/>, <see cref="SetOptOut"/>, <see cref="SendFeedback"/>
    /// and <see cref="Flush"/> may be called from any thread and never throw. Before <see cref="Init"/> they are held in memory
    /// (at most 1000 events) and replayed when it runs, timed at that moment. After the game quits
    /// they are ignored.
    /// </remarks>
    public static class HintDot
    {
        /// <summary>The package version, sent as <c>unity/&lt;version&gt;</c>. Matches <c>package.json</c>.</summary>
        public const string Version = "0.1.0-rc.7";

        private static readonly object Gate = new object();
        private static readonly PendingCalls Pending = new PendingCalls();

        private static HintDotClient client;
        private static ErrorHook errorHook;
        private static bool silent;

        /// <summary>True once <see cref="Init"/> has started the SDK in this run.</summary>
        public static bool IsInitialized
        {
            get
            {
                lock (Gate)
                {
                    return client != null;
                }
            }
        }

        /// <summary>
        /// The player's stored answer. Before <see cref="Init"/>, the answer given to
        /// <see cref="SetConsent"/> so far, or <see cref="HintDotConsent.Unknown"/>.
        /// </summary>
        public static HintDotConsent Consent
        {
            get
            {
                lock (Gate)
                {
                    if (client != null)
                    {
                        return client.Consent;
                    }

                    bool? answer = Pending.Consent;
                    return answer.HasValue ? answer.Value ? HintDotConsent.Granted : HintDotConsent.Denied : HintDotConsent.Unknown;
                }
            }
        }

        /// <summary>
        /// True while the player has opted out of all collection (<see cref="SetOptOut"/>). Before
        /// <see cref="Init"/>, the choice given so far, or <c>false</c>.
        /// </summary>
        public static bool OptedOut
        {
            get
            {
                lock (Gate)
                {
                    return client != null ? client.OptedOut : Pending.OptOut == true;
                }
            }
        }

        /// <summary>
        /// What is queued and how sending goes, for a debug overlay: the default value before
        /// <see cref="Init"/> and when the build has no key. Reads the queue folder, so call
        /// it about once a second, not every frame. Any thread, never throws.
        /// </summary>
        public static HintDotStatus Status()
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
            }

            return current?.Status() ?? default;
        }

        /// <summary>
        /// Starts the SDK with the key of the running build (<see cref="BuildKeys"/>): loads the stored
        /// state, recovers a session the last run left open and starts a new one, then replays the calls
        /// made before. Main thread only. A second call is ignored with a warning.
        /// </summary>
        /// <remarks>
        /// When the running build is a debug or playtest build and its key is empty, the SDK stays off
        /// for this run with a console warning: every call is dropped and no other key is used.
        /// </remarks>
        /// <exception cref="ArgumentException">
        /// <paramref name="settings"/> is null, the endpoint is empty, or this is a release build and
        /// <see cref="HintDotSettings.ApiKey"/> is empty
        /// </exception>
        public static void Init(HintDotSettings settings)
        {
            if (settings == null || string.IsNullOrWhiteSpace(settings.Endpoint))
            {
                throw new ArgumentException("An endpoint is required.");
            }

            BuildKind kind = BuildKeys.Current;
            string key = BuildKeys.For(settings, kind);
            if (key.Length == 0 && kind == BuildKind.Release)
            {
                throw new ArgumentException("The release API key is required.");
            }

            bool debug = Debug.isDebugBuild;
            var log = new UnityLog(debug);
            lock (Gate)
            {
                if (client != null || silent)
                {
                    log.Warn("HintDot.Init was called again; the SDK is already set up.");
                    return;
                }

                if (key.Length == 0)
                {
                    /* Logged in every build: a playtest build is not a debug build, and UnityLog would stay quiet. */
                    Debug.LogWarning(UnityLog.Prefix + "No " + kind + " API key is set: this " + kind
                                     + " build sends nothing. Fill it in the HintDotSettings or leave analytics off here.");
                    silent = true;
                    Pending.Clear();
                    return;
                }

                HintDotRunner runner = HintDotRunner.Create(log);
                Dictionary<string, object> device = DeviceInfo.Read();
                var started = new HintDotClient(
                    new HintDotConfig
                    {
                        ApiKey = key,
                        Endpoint = settings.Endpoint.Trim(),
                        Mode = settings.Mode,
                        AppVersion = Application.version,
                        Build = Application.buildGUID,
                        Platform = DeviceInfo.Platform(Application.platform),
                        Sdk = "unity/" + Version,
                        Engine = "unity",
                        EngineVersion = Application.unityVersion,
                        Debug = debug,
                        ReportLevel = settings.ReportLevel,
                        VerboseLog = settings.VerboseLog,
                        /* Play Mode's frame rate says nothing about players' machines. */
                        CollectFps = settings.CollectFps && !Application.isEditor,
                        /* Leaving Play mode quits too, and must not stall the Editor: the send starts, nothing waits. */
                        QuitSendWait = Application.isEditor ? TimeSpan.Zero : HintDotConfig.DefaultQuitSendWait,
                    },
                    new HintDotHost
                    {
                        Transport = new UnityTransport(),
                        /* UnityWebRequest answers in the player loop, which a waiting quit blocks. A browser has no threads. */
                        QuitTransport = Browser ? null : new HttpClientTransport(HintDotConfig.DefaultQuitSendWait),
                        IsOnline = () => runner.Online,
                        DataDirectory = Application.persistentDataPath,
                        Log = log,
                        DeviceProps = () => new Dictionary<string, object>(device),
                        CrashFolder = CrashFolder(),
                        /* A browser player has no threads: the queue is written at each frame, and a frozen page has no one to watch it. */
                        BackgroundWrites = !Browser,
                        WatchHangs = !Application.isEditor && !Browser,
                    });
                started.Start();
                Pending.ReplayInto(started, log);
                runner.Attach(started, OnQuitting);
                errorHook = new ErrorHook(started);
                errorHook.Attach();
                client = started;
            }
        }

        /// <summary>
        /// Queues a custom event. A name or property that breaks the server's rules
        /// (<c>^[A-Za-z0-9_.:-]{1,64}$</c>, at most 30 properties, values cut to 256 characters) drops
        /// the event with a console warning in the Editor and development builds.
        /// </summary>
        /// <param name="name">the event name</param>
        /// <param name="props">custom properties, may be <c>null</c>. Copied, so it may be reused</param>
        public static void Track(string name, IDictionary<string, object> props = null)
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
                if (current == null)
                {
                    if (!silent)
                    {
                        Pending.Track(name, props);
                    }

                    return;
                }
            }

            current.Track(name, props);
        }

        /// <summary>The recommended <c>level_start</c> event with <c>level</c>.</summary>
        public static void LevelStart(string level)
        {
            Track(HintDotClient.LevelStartEvent, new Dictionary<string, object> { ["level"] = level });
        }

        /// <summary>The recommended <c>level_complete</c> event with <c>level</c> and, when given, <c>time_sec</c>.</summary>
        public static void LevelComplete(string level, double? timeSec = null)
        {
            var props = new Dictionary<string, object> { ["level"] = level };
            if (timeSec.HasValue)
            {
                props["time_sec"] = timeSec.Value;
            }

            Track(HintDotClient.LevelCompleteEvent, props);
        }

        /// <summary>The recommended <c>level_fail</c> event with <c>level</c> and, when given, <c>reason</c>.</summary>
        public static void LevelFail(string level, string reason = null)
        {
            var props = new Dictionary<string, object> { ["level"] = level };
            if (reason != null)
            {
                props["reason"] = reason;
            }

            Track(HintDotClient.LevelFailEvent, props);
        }

        /// <summary>
        /// Records the player's answer from the game's consent dialog. It is stored, so later launches keep it.
        /// In full mode nothing is collected before the answer: <c>true</c> makes a new install id and starts its
        /// first session then, with <c>first_launch</c>, <c>false</c> deletes the install id and its queue after an
        /// earlier <c>true</c> and stops collecting. Ask before the game starts: what the player does before the
        /// answer is not sent. In anonymous mode the answer changes nothing sent.
        /// </summary>
        public static void SetConsent(bool granted)
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
                if (current == null)
                {
                    if (!silent)
                    {
                        Pending.SetConsent(granted);
                    }

                    return;
                }
            }

            current.SetConsent(granted);
        }

        /// <summary>
        /// The player's "do not count me", for the game's settings or privacy screen. <c>true</c> deletes
        /// everything queued and stored about the player and sends nothing, also on later launches.
        /// Consent answers are ignored meanwhile. <c>false</c> starts again as on a first launch, with no consent
        /// answer. Meant for anonymous mode: in full mode <see cref="SetConsent"/> with <c>false</c> already stops
        /// collecting.
        /// </summary>
        public static void SetOptOut(bool optedOut)
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
                if (current == null)
                {
                    if (!silent)
                    {
                        Pending.SetOptOut(optedOut);
                    }

                    return;
                }
            }

            current.SetOptOut(optedOut);
        }

        /// <summary>
        /// Marks a load the game blocks on, such as a scene load: <c>true</c> before it, <c>false</c> after it. The
        /// seconds with any loading in them are left out of the session's frame rate. Optional: a game that never calls
        /// it is measured whole. Ignored before <see cref="Init"/>, when there is no session to measure.
        /// </summary>
        public static void SetLoading(bool loading)
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
            }

            current?.SetLoading(loading);
        }

        /// <summary>A bug report, for <see cref="SendFeedback"/>.</summary>
        public const string FeedbackBug = FeedbackRules.Bug;

        /// <summary>Any other message, for <see cref="SendFeedback"/>.</summary>
        public const string FeedbackOther = FeedbackRules.Other;

        /// <summary>
        /// Sends a message the player wrote in the game's own feedback form, at once rather than at the send interval.
        /// The SDK draws no form: the game shows its own, with an "Attach technical details" check that is off until the
        /// player ticks it, and the list of what it attaches under it: game version, platform and the last lines of
        /// the game log.
        /// </summary>
        /// <remarks>
        /// With consent, or in anonymous mode, the message belongs to the player's session like any event, so the
        /// Feedback screen shows what the player did before it. Without consent it is still sent, as the message
        /// alone: no install id, session or device, and the version and platform only when the player attached the
        /// details. A text that is empty is not sent, one over 4,096 characters is cut, a category other than
        /// <see cref="FeedbackBug"/> or <see cref="FeedbackOther"/> is left out, and more than 5 messages a minute are
        /// dropped, each with a console warning. Ignored before <see cref="Init"/>.
        /// </remarks>
        /// <param name="text">what the player wrote</param>
        /// <param name="category"><see cref="FeedbackBug"/>, <see cref="FeedbackOther"/> or <c>null</c></param>
        /// <param name="props">the game's own properties (the level, a save slot), may be <c>null</c>. Copied</param>
        /// <param name="attachDetails">true when the player ticked "Attach technical details": the last 4,096
        /// characters of the game's log go with the message, every absolute path cut to its file name</param>
        public static void SendFeedback(string text, string category = null, IDictionary<string, object> props = null,
            bool attachDetails = false)
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
            }

            if (current == null)
            {
                Debug.LogWarning(UnityLog.Prefix + "HintDot.SendFeedback was called before HintDot.Init: the message is not sent.");
                return;
            }

            current.SendFeedback(text, category, props, attachDetails);
        }

        /// <summary>Sends the queued events on the next frame instead of waiting for the interval.</summary>
        public static void Flush()
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
            }

            current?.Flush();
        }

        /* True in a WebGL player: one thread, no quit callback, the data folder in the browser's IndexedDB. */
        internal static bool Browser => Application.platform == RuntimePlatform.WebGLPlayer;

        /* Unity's crash handler writes a report only for a Windows player. The Editor's go elsewhere.
           The type exists only in the Windows player's engine assemblies: a build for any other target
           (WebGL, Android, macOS) would not compile it. */
        private static string CrashFolder()
        {
#if !UNITY_STANDALONE_WIN
            return null;
#else
            if (Application.platform != RuntimePlatform.WindowsPlayer)
            {
                return null;
            }

            try
            {
                return UnityEngine.Windows.CrashReporting.crashReportFolder;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning(UnityLog.Prefix + "Could not read the crash report folder: " + e.Message);
                return null;
            }
#endif
        }

        private static void OnQuitting()
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
                errorHook?.Detach();
            }

            current?.Quit();
        }

        /* With domain reload off, statics survive between play sessions in the Editor: start clean. */
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            lock (Gate)
            {
                errorHook?.Detach();
                errorHook = null;
                client?.Quit();
                client = null;
                silent = false;
                Pending.Clear();
            }
        }
    }
}
