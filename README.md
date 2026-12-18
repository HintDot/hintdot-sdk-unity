# HintDot SDK for Unity

[HintDot](https://hintdot.com) analytics for Unity games: sessions, levels, custom events, errors,
crashes and hardware, queued on disk for offline play. Unity 2022.3 or later.

## Platforms

- **Supported:** Windows, macOS and Linux players and dedicated servers, and the Editor on them.
- **Crash reports** come only from Windows players, the one case where Unity's crash handler writes
  a report.
- **WebGL:** works without threads. The queue is kept in the browser's IndexedDB, and leaving the tab
  sends what is queued. There is no freeze watch.
- **Not supported yet:** Android and iOS. Nothing blocks a build for them, but the SDK is not tested
  there, and iOS shows up as `iphoneplayer` instead of `ios`.

## Install

Package Manager → **+** → **Install package from git URL**:

```
https://github.com/HintDot/hintdot-sdk-unity.git?path=com.hintdot.unity#<version>
```

Replace `<version>` with a tag from [Releases](https://github.com/HintDot/hintdot-sdk-unity/releases),
such as `v0.1.0`: the newest one marked Latest, or a pre-release to try what comes next. A tag keeps
the version fixed until you change it. Drop `#<version>` to follow `main`.

## Set up

1. **Assets → Create → HintDot → Settings**, saved as `Resources/HintDotSettings.asset`.
2. Paste the keys from the app's Setup screen in HintDot: `ApiKey` for release builds, and if you want
   them, `PlaytestApiKey` (builds with the scripting define `HINTDOT_PLAYTEST`) and `DebugApiKey` (the
   Editor and development builds). A build kind with an empty key sends nothing.
3. Set `Endpoint` to `https://api.hintdot.com`.

With `AutoInitialize` on, the SDK starts before the first scene loads. Turn it off to call
`HintDot.Init(settings)` yourself.

```csharp
using HintDotSdk;

HintDot.LevelStart("cave");
HintDot.LevelComplete("cave", timeSec: 312);
HintDot.Track("item_bought", new Dictionary<string, object> { ["item"] = "sword", ["price"] = 120 });
HintDot.SetConsent(true);   // full mode: nothing collected before this, the session starts here
HintDot.SetOptOut(true);    // "do not count me" in the settings: nothing is sent at all
HintDot.SetLoading(true);   // before a scene load, false after it: left out of the frame rate
HintDot.SendFeedback(text, HintDot.FeedbackBug, props, attachDetails); // from the game's own feedback form
```

`SendFeedback` takes what the player wrote, `FeedbackBug` or `FeedbackOther`, and whether the player ticked "Attach
technical details" in the game's form (off until ticked): then the last lines of the Unity log go with the message.
Without consent the message is still sent, alone, with no id or session. The Basic sample has such a form.

Each session's frame rate and quality level go with its end, outside the Editor. `CollectFps` in the
settings turns it off.

These calls may come from any thread and never throw. Problems go to the console with a `[HintDot]`
prefix.

**Window → Package Manager → HintDot → Samples → Basic** imports a ready scene: open `Basic.unity`,
paste the debug key into `DebugApiKey` of `HintDotSampleSettings` beside it and press Play. Its menu
has a button per call and starts the SDK from that asset, with the verbose log on. When the game's own
`Resources/HintDotSettings` has already started the SDK, the menu uses it as it is.

## Debugging

- `VerboseLog` in the settings logs every event queued or dropped and every send's outcome to the
  console, in any build where it is on. Off by default.
- `HintDot.Status()` returns the events queued, the last send's HTTP status and time, the next
  try during a backoff, and a stop for an unknown key. It reads the queue folder: call it about once a
  second. The sample menu shows it at the top.

## Layout

- `com.hintdot.unity/Runtime/Unity`: the Unity layer.
- `com.hintdot.unity/Runtime/Plugins/HintDot.Core.dll`: the engine-free core, built from
  [HintDot/hintdot-sdk-csharp](https://github.com/HintDot/hintdot-sdk-csharp), with its XML docs and
  PDB. `scripts/update-core.ps1 -Ref <tag>` rebuilds it from a release tag of that repository, cloned
  from GitHub, and checks the PDB against the tagged sources.
- `com.hintdot.unity/Tests/Runtime`: play-mode tests. They run in the Test Runner of a project that
  lists the package in `"testables"`.
- `dotnet/`: a compile check outside the Editor, against the installed engine's DLLs.
  `dotnet build dotnet/HintDot.Unity.Tests` compiles the Unity layer, the sample and the play-mode
  tests. It runs no tests: they need the Editor.

## Contributing and security

Issues are welcome. For pull requests see [CONTRIBUTING.md](CONTRIBUTING.md). Report a
vulnerability privately as described in [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE)
