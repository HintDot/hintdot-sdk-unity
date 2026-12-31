using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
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
        public const string Version = "0.1.0-rc.10";

        private static readonly object Gate = new object();
        private static readonly PendingCalls Pending = new PendingCalls();

        private static HintDotClient client;
        private static HintDotRunner runner;
        private static ILog sdkLog;

        /* The settings' screenshot size and quality, the quality clamped at Init. */
        private static HintDotScreenshotSize screenshotSize = HintDotScreenshotSize.Medium;
        private static int screenshotQuality = HintDotSettings.DefaultScreenshotQuality;

        /* Which picture is kept when a capture, an edit and a send overlap: a capture ending after either keeps nothing. */
        private static readonly ScreenshotSlot Screenshots = new ScreenshotSlot(Gate);
        private static ErrorHook errorHook;
        private static bool silent;

        /* The marks of the game's start, from the engine's first moment: Init and GameReady may come in any order. */
        private static StartReadings startReadings = new StartReadings(() => null);

        /* The game's save provider, kept from before Init and handed to the client it starts. */
        private static Func<HintDotSave> saveProvider;
        private static Func<CancellationToken, Task<HintDotSave>> asyncSaveProvider;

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
                    startReadings.HandTo(null);
                    return;
                }

                HintDotRunner created = HintDotRunner.Create(log);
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
                        /* Play Mode's frame rate, memory and start say nothing about players' machines. */
                        CollectFps = settings.CollectFps && !Application.isEditor,
                        CollectMemory = settings.CollectMemory && !Application.isEditor,
                        CollectStartup = settings.CollectStartup && !Application.isEditor,
                        SaveFilesOnWifiOnly = settings.SaveFilesOnWifiOnly,
                        MaxFeedbackFilesMb = settings.MaxFeedbackFilesMb,
                        /* Leaving Play mode quits too, and must not stall the Editor: the send starts, nothing waits. */
                        QuitSendWait = Application.isEditor ? TimeSpan.Zero : HintDotConfig.DefaultQuitSendWait,
                    },
                    new HintDotHost
                    {
                        Transport = new UnityTransport(log),
                        /* UnityWebRequest answers in the player loop, which a waiting quit blocks. A browser has no threads. */
                        QuitTransport = Browser ? null : new HttpClientTransport(HintDotConfig.DefaultQuitSendWait),
                        IsOnline = () => created.Online,
                        IsUnmetered = () => created.Unmetered,
                        DataDirectory = Application.persistentDataPath,
                        Log = log,
                        DeviceProps = () => new Dictionary<string, object>(device),
                        CrashFolder = CrashFolder(),
                        /* A browser player has no threads: the queue is written at each frame, and a frozen page has no one to watch it. */
                        BackgroundWrites = !Browser,
                        WatchHangs = !Application.isEditor && !Browser,
                        ProcessId = AndroidExits.ProcessId(),
                        RecentExits = AndroidExits.Reader(),
                    });
                started.Start();
                /* Before the replayed calls: a "yes" among them must not let in what came before it. */
                startReadings.HandTo(started);
                if (asyncSaveProvider != null)
                {
                    started.SetFeedbackSaveProviderAsync(asyncSaveProvider);
                }
                else
                {
                    started.SetFeedbackSaveProvider(saveProvider);
                }

                Pending.ReplayInto(started, log);
                created.Attach(started, OnQuitting, settings.CollectMemory && !Application.isEditor);
                errorHook = new ErrorHook(started);
                errorHook.Attach();
                client = started;
                runner = created;
                sdkLog = log;
                screenshotSize = settings.ScreenshotSize;
                screenshotQuality = Mathf.Clamp(settings.ScreenshotQuality, 1, 100);
                if (debug || settings.VerboseLog)
                {
                    log.Info(StartLine.For(settings.Mode, started.Consent, started.OptedOut));
                }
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
        /// seconds with any loading in them are left out of the session's frame rate, and a freeze during it is marked as
        /// loading. Optional: a game that never calls it is measured whole. Ignored before <see cref="Init"/>, when there is no session to measure.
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

        /// <summary>
        /// Tells the SDK that the player can play now, usually when the main menu is up. The time from the start of
        /// the game's process to this call goes on the session's end, and HintDot shows it beside the time to the
        /// first frame, with the share of players who left or crashed before it. Optional: a game that never calls it
        /// has the time to the first frame only.
        /// </summary>
        /// <remarks>
        /// Only the first call of a launch counts, so it may be called each time the menu opens. Called before
        /// <see cref="Init"/> it keeps its own time. Nothing is sent of a launch that began without the player's consent
        /// in full mode, also when they give it before this call. Any thread, never throws.
        /// </remarks>
        public static void GameReady()
        {
            startReadings.GameReady();
        }

        internal static void OnFirstFrame()
        {
            startReadings.FirstFrame();
        }

        /// <summary>A bug report, for <see cref="SendFeedback"/>.</summary>
        public const string FeedbackBug = FeedbackRules.Bug;

        /// <summary>An idea for the game, for <see cref="SendFeedback"/>.</summary>
        public const string FeedbackIdea = FeedbackRules.Idea;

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
        /// <param name="attachScreenshot">true when the player ticked "Attach screenshot": the frame
        /// <see cref="CaptureFeedbackScreenshot"/> took goes with the message. Without a capture the text goes alone</param>
        /// <param name="attachSave">true when the player ticked "Attach save": the save
        /// <see cref="CaptureFeedbackSave"/> took goes after the message. Without a capture the text goes alone</param>
        public static void SendFeedback(string text, string category = null, IDictionary<string, object> props = null,
            bool attachDetails = false, bool attachScreenshot = false, bool attachSave = false)
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
            }

            Screenshots.Sent();
            if (current == null)
            {
                Debug.LogWarning(UnityLog.Prefix + "HintDot.SendFeedback was called before HintDot.Init: the message is not sent.");
                return;
            }

            current.SendFeedback(text, category, props, attachDetails, attachScreenshot, attachSave);
        }

        /// <summary>
        /// Registers the game's save provider, which <see cref="CaptureFeedbackSave"/> calls on the main thread: it
        /// returns the player's save (<see cref="HintDotSave.FromBytes"/> or <see cref="HintDotSave.FromFile"/>), or
        /// <c>null</c> when there is none now. A game that can serialise its state at any moment returns a fresh
        /// snapshot, so the developer loads the game where the player was. One that cannot returns its last checkpoint,
        /// and the message's session shows what the player did after it. May be called before <see cref="Init"/>.
        /// <c>null</c> removes it.
        /// </summary>
        public static void SetFeedbackSaveProvider(Func<HintDotSave> provider)
        {
            HintDotClient current;
            lock (Gate)
            {
                saveProvider = provider;
                asyncSaveProvider = null;
                current = client;
            }

            current?.SetFeedbackSaveProvider(provider);
        }

        /// <summary>
        /// As <see cref="SetFeedbackSaveProvider"/>, for a game that needs time to make its save, seconds or minutes: the
        /// provider starts it and returns at once, so the game never freezes, and its task ends with the save, or with
        /// <c>null</c> when there is none. The form opens and the message goes without waiting. When the player sends
        /// first, the save follows its message as soon as it is there. A game that quits before that loses the save, not
        /// the message. Replaces the other kind of provider, <c>null</c> removes it. May be called before <see cref="Init"/>.
        /// </summary>
        /// <param name="provider">called on the main thread by <see cref="CaptureFeedbackSave"/>. Its token is cancelled
        /// when nobody needs the save any more: the player closed the form (<see cref="DiscardFeedback"/>) or sent
        /// without it. The game may then stop and end the task as cancelled. The task may end on any thread</param>
        public static void SetFeedbackSaveProviderAsync(Func<CancellationToken, Task<HintDotSave>> provider)
        {
            HintDotClient current;
            lock (Gate)
            {
                asyncSaveProvider = provider;
                saveProvider = null;
                current = client;
            }

            current?.SetFeedbackSaveProviderAsync(provider);
        }

        /// <summary>
        /// The player closed the form without sending: drops the picture and the save the captures took, from memory and
        /// from disk, at once. A capture still running keeps nothing, and a save the game is still making is told to
        /// stop. A message already sent keeps its files. Does nothing before <see cref="Init"/>. Thread-safe.
        /// </summary>
        public static void DiscardFeedback()
        {
            HintDotClient current;
            lock (Gate)
            {
                current = client;
            }

            if (current == null)
            {
                return;
            }

            Screenshots.Replace(Keeper(current), null);
            current.DiscardFeedback();
        }

        /// <summary>
        /// Takes the player's save for the next <see cref="SendFeedback"/> with <c>attachSave</c>. Call it with
        /// <see cref="CaptureFeedbackScreenshot"/>, when the player presses the game's "report a bug" button: by the
        /// time they send, a checkpoint may have been written over. The provider runs now, on this thread. The save is
        /// then copied and gzip-compressed on a worker thread, so a large file never stalls a frame.
        /// </summary>
        /// <remarks>
        /// A save may hold the player's name or what they typed, so the game's form offers an "Attach save" check, off
        /// until the player ticks it, with the size <paramref name="captured"/> gives. The service takes up to 50 MB
        /// after compression: it refuses a larger one, with a console warning, and the message still goes. The save
        /// is uploaded after its message, over Wi-Fi only by default (<see cref="HintDotSettings.SaveFilesOnWifiOnly"/>).
        /// Without consent it is kept in memory only. A save the developer downloads came through the game's public
        /// key: load it as the player's word, never with a deserializer that can run code (<c>BinaryFormatter</c>).
        /// Ignored, with a warning, before <see cref="Init"/>.
        /// </remarks>
        /// <param name="captured">called on the main thread with the save's size in bytes after compression, or -1 when
        /// there is none (no provider, or it failed). May be <c>null</c></param>
        public static void CaptureFeedbackSave(Action<long> captured = null)
        {
            HintDotClient current;
            HintDotRunner host;
            lock (Gate)
            {
                current = client;
                host = runner;
            }

            if (current == null || host == null)
            {
                Debug.LogWarning(UnityLog.Prefix
                                 + "HintDot.CaptureFeedbackSave was called before HintDot.Init: no save is taken.");
                captured?.Invoke(-1);
                return;
            }

            current.CaptureFeedbackSave(captured == null ? (Action<long>)null : size => host.RunOnMainThread(() => captured(size)));
        }

        /// <summary>
        /// Takes the frame for the next <see cref="SendFeedback"/> with <c>attachScreenshot</c>. Call it when the player
        /// presses the game's "report a bug" button, before the game draws its form, so the picture shows what the
        /// player saw. The frame is taken at the end of this frame, scaled to at most
        /// <see cref="HintDotSettings.ScreenshotSize"/> on the long side (1280 pixels by default) and kept in memory as a
        /// JPEG. A new capture replaces the kept one. Every <see cref="SendFeedback"/> drops it,
        /// sent or not, and a capture still running when a message is sent keeps nothing.
        /// </summary>
        /// <remarks>
        /// Only what the game renders is in it: the on-screen keyboard and system notifications are not. A frame may
        /// show the player's name or a chat, so the game's form offers an "Attach screenshot" check, ticked by
        /// default, with the picture shown beside it: the player sees what goes and can untick it. The size and JPEG quality come from
        /// <see cref="HintDotSettings.ScreenshotSize"/> and <see cref="HintDotSettings.ScreenshotQuality"/>. Without consent the picture is never written to disk.
        /// A failed capture logs a console warning, and the message then goes without a picture. Ignored, with a
        /// warning, before <see cref="Init"/>. Call it on the main thread.
        /// </remarks>
        /// <param name="captured">called on the main thread with the scaled frame for the form's preview, which the
        /// caller then owns and destroys, or with <c>null</c> when the capture failed. May be <c>null</c></param>
        public static void CaptureFeedbackScreenshot(Action<Texture2D> captured = null)
        {
            HintDotClient current;
            HintDotRunner host;
            ILog log;
            HintDotScreenshotSize size;
            int quality;
            lock (Gate)
            {
                current = client;
                host = runner;
                log = sdkLog;
                size = screenshotSize;
                quality = screenshotQuality;
            }

            if (current == null || host == null)
            {
                Debug.LogWarning(UnityLog.Prefix
                                 + "HintDot.CaptureFeedbackScreenshot was called before HintDot.Init: no picture is taken.");
                captured?.Invoke(null);
                return;
            }

            host.StartCoroutine(ScreenshotCapture.Run(log, size, quality, captured, Screenshots.StartCapture(Keeper(current))));
        }

        /// <summary>
        /// Replaces the picture <see cref="CaptureFeedbackScreenshot"/> took with the player's edited one, the marks
        /// burned in, for the next <see cref="SendFeedback"/> with <c>attachScreenshot</c>. The original is dropped, so
        /// a part the player hid never leaves the device. Pass <see cref="HintDotScreenshotMarkup.Texture"/>, or any
        /// readable texture.
        /// </summary>
        /// <remarks>
        /// Encoded as JPEG at once, on the calling thread, with <see cref="HintDotSettings.ScreenshotQuality"/>, so a
        /// send right after carries the marks. A Medium picture costs a hitch of tens of milliseconds, a moment the
        /// player is in the game's form anyway. A capture still running keeps nothing. A texture that is not readable or
        /// cannot be encoded drops the picture with a console warning: the message then goes without one, never with
        /// the original. Ignored, with a warning, before <see cref="Init"/>. Call it on the main thread.
        /// </remarks>
        /// <param name="edited">the edited picture, not changed or kept, or <c>null</c> to drop the picture</param>
        public static void SetFeedbackScreenshot(Texture2D edited)
        {
            HintDotClient current;
            ILog log;
            int quality;
            lock (Gate)
            {
                current = client;
                log = sdkLog;
                quality = screenshotQuality;
            }

            if (current == null)
            {
                Debug.LogWarning(UnityLog.Prefix
                                 + "HintDot.SetFeedbackScreenshot was called before HintDot.Init: the picture is not kept.");
                return;
            }

            byte[] jpeg = edited == null ? null : ScreenshotCapture.EncodeEdited(log, edited, quality);
            Screenshots.Replace(Keeper(current), jpeg);
        }

        /* Keeps a picture in `current` while it is still the started client. Called under Gate. */
        private static Action<byte[]> Keeper(HintDotClient current)
        {
            return jpeg =>
            {
                if (client == current)
                {
                    current.KeepScreenshot(jpeg);
                }
            };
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
                runner = null;
                sdkLog = null;
                screenshotSize = HintDotScreenshotSize.Medium;
                screenshotQuality = HintDotSettings.DefaultScreenshotQuality;
                silent = false;
                Pending.Clear();
                var age = new ProcessAge(ProcessStart.AgeMs());
                startReadings = new StartReadings(() => age.Ms);
            }
        }
    }
}
