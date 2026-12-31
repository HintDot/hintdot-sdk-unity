# Changelog

## 0.1.0-rc.10

- **How often an error came:** an exception thrown in every frame is still sent once per session, and HintDot now shows
  how many times it came in each session. The count goes about once a minute, when the player leaves the game's window
  and when the game quits.
- **A line in the console when HintDot starts**, in the Editor and development builds, and in any build with
  `VerboseLog` on. It says when nothing is collected and why, such as a player who has not answered yet.
- **The samples bring no settings of their own.** Basic and Feedback Form use your `Resources/HintDotSettings`, and say
  how to create it when HintDot is not started. After importing them again, delete `HintDotSampleSettings` and
  `HintDotFeedbackDemoSettings` if they are still in your project.
- **Feedback Form sample:** Escape or a gamepad's B closes the window from its text field too: the first press ends the
  typing and keeps the text, the next one closes. To get it, import the sample again.
- **Feedback Form sample:** the titles and the main buttons are no longer bold. With a font that has no bold typeface,
  TextMesh Pro logged a warning for each of them and cut a long text without "...".

## 0.1.0-rc.9

- **Why Android closed the game:** on Android 11 and later the next launch reads the system's own reason. A session the
  game never closed now tells an "app not responding" (ANR), a crash, a lack of memory and a player who closed the game
  apart. No permission is needed, and no thread dump leaves the device.
- **Freezes the game came back from:** a freeze of 2 seconds or more is reported with its length, and marked when it
  happened between `HintDot.SetLoading(true)` and `SetLoading(false)`. Not in the Editor and not in the browser.
- **iOS builds report the platform `ios`** instead of `iphoneplayer`, and the package carries Apple's privacy manifest
  (`PrivacyInfo.xcprivacy`). Tested on an iPhone with Unity 2022.3.
- **How long the game takes to start:** the end of a launch's first session carries the time from the start of the
  process to the first frame, on Windows, macOS and Linux, and whether it was the first launch of this build. Call
  `HintDot.GameReady()` when the player can play, usually when the main menu is up, to have that time too, and the share
  of players who left while the game was loading. `CollectStartup` in the settings turns it off.
- **The memory the game takes:** each session's end carries the highest and the median memory, read once a second, also
  of a session that ran out of memory and crashed. `CollectMemory` in the settings turns it off.
- **An idea category for feedback:** `HintDot.FeedbackIdea` beside `FeedbackBug` and `FeedbackOther`. The Feedback
  Form sample has Bug, Idea and Other.
- **The app's data deleted on HintDot starts the install again:** every batch names the data epoch it was made for. A batch the server
  refuses as made for deleted data (HTTP 409, `DATA_EPOCH_CHANGED`) drops what was queued but the players' feedback messages, which go again with their screenshots (one written offline after the deletion is kept), ends the open session
  without a `session_end` and starts a new one at the next tick, event or return to the front, with `session_start`,
  `session_num` 1 and `first_launch`, under the same install id. Stability, Retention and the first-session funnel see
  the player again without a restart of the game.
- **A screenshot with a feedback message:** `HintDot.CaptureFeedbackScreenshot` takes the frame when the player opens
  the game's form and hands back a preview, and `SendFeedback(..., attachScreenshot: true)` sends it with the message.
  The frame is scaled to 1280 pixels on the long side and encoded as JPEG off the main thread. It waits on disk while
  offline, and never touches the disk without consent. `ScreenshotSize` (Small 854 px, Medium 1280 px by default
  or Large 1920 px) and `ScreenshotQuality` (1 to 100, 75 by default) in the settings set its size and
  JPEG quality.
- **The player marks up the screenshot** (with HintDot.Core's `ScreenshotMarkup`): `HintDotScreenshotMarkup` draws pen
  strokes and opaque boxes that hide a name or a chat on a copy of the preview, with Undo, and
  `HintDot.SetFeedbackScreenshot` replaces the kept picture with the edited one, encoded at once. The original is
  dropped, so a hidden part never leaves the device.
- **A ready feedback window, the Feedback Form sample:** a Canvas prefab to put into your game, with the category, the
  text, the screenshot and its editor (a pen, Hide, Undo, Clear, Done), and checks for the screenshot, the save and the
  technical details. Its colours, font and sprites are in one theme asset, dark and light ones come with it, and its
  texts in another. It needs TextMeshPro.
- **The verbose log names the server that gave no answer,** so a forgotten port shows, and says that a message without
  consent is still waiting to be sent.
- **A save that takes the game long:** `HintDot.SetFeedbackSaveProviderAsync` takes a provider that returns a task, so a save
  of seconds or minutes never freezes the game. The message goes at once and the save follows it. A token tells the
  game when nobody needs the save any more.
- **`HintDot.DiscardFeedback`:** call it when the player closes the form without sending. The picture and the save go at
  once, from disk too.
- **Feedback files wait by size, not by number:** any number of screenshots and saves waits for a connection, up to
  `MaxFeedbackFilesMb` in the settings, 200 MB by default, where before it was 3 screenshots and 1 save. Past it the
  oldest file goes and its message is still sent. Without consent they wait in memory, at most 25 MB. The SDK no longer
  checks how large a file is: the service does, and the console shows its reason.
- **The Basic sample's feedback form is gone.** Its button sends a test message at once.
- **A save file with a feedback message:** `HintDot.SetFeedbackSaveProvider` registers the game's provider (it may be
  called before `Init`), `HintDot.CaptureFeedbackSave` takes the save with the screenshot and reports its size on the
  main thread, and `SendFeedback(..., attachSave: true)` sends it after the message. The save is compressed off the
  main thread and uploaded from disk with `UploadHandlerFile`, up to 50 MB after compression. `SaveFilesOnWifiOnly` in
  the settings, on by default, holds it on mobile data. The Feedback Form sample offers "Attach save" with its
  size, off until the player ticks it.

## 0.1.0-rc.8

- **`app_update` says what changed** (with HintDot.Core 0.1.0-rc.7): a new property `changed` with the value `version`
  (a new version number) or `rebuild` (a new build of the same version).
- **The full version in every batch:** `unity/0.1.0-rc.8`, so a session shows which release it ran.

## 0.1.0-rc.7

- **A session's end reaches the server when the game quits** (with HintDot.Core 0.1.0-rc.6), not on the next launch. The
  quit sends `session_end` and the last queued events and waits for the answer up to 2 seconds, usually only as long as
  the request takes. Offline it does not wait, and the next launch sends them as before. Leaving Play mode in the Editor
  sends without waiting. WebGL is unchanged. Without consent or after an opt-out the quit sends only the player's
  feedback messages.
- **A "no" never lets its events go when the queue's file is held open** by another program: they are kept out of
  sending, also after a restart and a later "yes" (with HintDot.Core 0.1.0-rc.6).
- **The Basic sample has a Quit button**, a quit through the game's own menu.

## 0.1.0-rc.6

- **Events go to `/v1/events`** (with HintDot.Core 0.1.0-rc.5), not `/api/v1/events`. The endpoint stays
  `https://api.hintdot.com`, and the service still accepts the old path from earlier versions.
- **Player feedback** (with HintDot.Core 0.1.0-rc.5): `HintDot.SendFeedback(text, HintDot.FeedbackBug, props,
  attachDetails)` sends a message the player wrote in the game's own form, at once. The game draws its form, with an
  "Attach technical details" check that is off until the player ticks it. Ticked, the message carries the last lines
  of the Unity log, every absolute path cut to its file name. Without consent the message is still sent, alone: no
  install id, session or device. The Basic sample has a "Send feedback" form that shows how to wire one.
- **Paths in a crash's log** (with HintDot.Core 0.1.0-rc.5): every absolute path is cut to its file name wherever the
  disk is mounted (`/media/<user>/…`), and a URL keeps its address without the query, where before it was cut to its
  last part.
- **Nothing before the player answers** (with HintDot.Core 0.1.0-rc.5): full mode no longer keeps events in memory until
  the consent answer. They are dropped, and `SetConsent(true)` starts the install's first session at that moment.
  Ask before the game starts. `HintDot.Status()` has no `Held` count.
- **Android version without the firmware build:** `os_version` is `Android 14 (API 34)`, as the Flutter SDK sends,
  not `Android OS 14 / API-34 (UP1A.231005.007/A528BXXSBGYI3)`. One Android version is one row in reports again.
- **Calls before `Init` keep their order:** an event tracked before `SetConsent(true)` is dropped, as after `Init`.
  An opt-out before `Init` still wins over the rest.

## 0.1.0-rc.5

Changes since rc.4, with HintDot.Core 0.1.0-rc.4:

- **Level counts:** `LevelStart`, `LevelComplete` and `LevelFail` send which attempt of the level it is and how
  often the player passed it before, kept across launches. The Levels screen tells first tries from replays with
  them, without reading the player's whole history.
- **Frame rate:** each session's median FPS, its 5th percentile and its share of slow seconds are sent with
  its end, with the quality level (`QualitySettings`). Seconds the game was unfocused or paused are left
  out. Never counted in the Editor. `CollectFps` in the settings turns it off.
- **`HintDot.SetLoading(bool)`:** around a scene load, so its seconds are left out of the frame rate.
- **Errors and warnings from Unity's log:** `Debug.LogError`, failed assertions and warnings, Unity's own
  included (`BoxCollider does not support negative scale or size.`), are sent besides exceptions. **Report
  Level** in the settings picks what is sent: `None`, `Exceptions`, `Errors`, `Warnings` (the default) or `Logs`
  (every `Debug.Log`). Each distinct line is sent once per session. The SDK's own `[HintDot]` lines never are.
- **Breaking: Report Errors is gone from the settings.** Report Level `None` sends no error, `Exceptions` only
  unhandled exceptions, as Report Errors did. A settings asset with Report Errors off reads as the default,
  `Warnings`: set the level again.
- **Fix: engaged time was about 3% short at 60 FPS**, more at higher frame rates.

## 0.1.0-rc.4

Changes since rc.3, still with HintDot.Core 0.1.0-rc.3:

- **WebGL:** the SDK runs in a browser. It starts no thread there, sends what is queued when the player
  leaves the tab, and reports the platform as `webgl`.
- **Builds for every target compile:** the crash report folder is read only in a Windows player build.
  A build for macOS, Linux or WebGL no longer fails on a type only the Windows engine has.

## 0.1.0-rc.3

Changes since rc.2, with HintDot.Core 0.1.0-rc.3:

- **Level events go at once:** `LevelStart`, `LevelComplete` and `LevelFail` are sent on the next frame,
  not at the 30-second interval, so a player who quits right after a level still sends it.
- **`HintDot.Flush()` is never lost:** a flush asked while a request is in flight, during a backoff or
  offline is kept and sends as soon as sending is allowed again.

## 0.1.0-rc.2

Changes since rc.1, with HintDot.Core 0.1.0-rc.2:

- **Unity 2022.3 or later**, was 6.6.
- **Verbose log:** `VerboseLog` in the settings logs every event queued, held or dropped and every send's
  outcome to the console, in any build.
- **`HintDot.Status()`:** the events queued and held, the last send and the next try.
- **Basic sample:** a ready scene with a button per call and the send status. Paste the debug key into
  `HintDotSampleSettings` and press Play. The menu scales with the screen height.

## 0.1.0-rc.1

First release candidate, with HintDot.Core 0.1.0-rc.1. Unity 6.6 or later.

- **Sessions** from the game's lifecycle with recovery of a lost end, `heartbeat`, levels and custom
  events.
- **Consent modes.** Full mode sends nothing until the player answers: before the answer the events
  are held in memory only. `SetConsent(true)` sends them under the new install id in the same session,
  so a player who agrees is one player, not two. `SetConsent(false)` drops them and stops collecting,
  on later launches too. Anonymous mode uses an id renewed each UTC week and is the developer's choice
  for the whole game, not a fallback after a refusal. An opt-out stops collecting.
- **Errors:** C# exceptions with parsed stack frames, native crash reports on Windows, freeze reports.
- **Hardware facts** on `session_start`.
- **One key per build kind:** Editor and development, playtest, release.
- **Disk queue** for offline play. A full queue (10 MB) drops ordinary events first and keeps
  `session_start`, `session_end` and `crash`.
