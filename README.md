# HintDot SDK for Unity

[HintDot](https://hintdot.com) analytics for Unity games: sessions, levels, custom events, errors,
crashes and hardware, queued on disk for offline play. Unity 6.6 or later.

## Platforms

- **Supported:** Windows, macOS and Linux players and dedicated servers, and the Editor on them.
- **Crash reports** come only from Windows players, the one case where Unity's crash handler writes
  a report.
- **Not supported yet:** Android, iOS and WebGL. Nothing blocks a build for them, but the SDK is not
  tested there, and iOS shows up as `iphoneplayer` instead of `ios`. WebGL has no file system for
  the offline queue.

## Install

Package Manager → **+** → **Install package from git URL**:

```
https://github.com/HintDot/hintdot-sdk-unity.git?path=com.hintdot.unity#v0.1.0
```

Drop `#v0.1.0` to follow `main`. A tag keeps the version fixed until you change it.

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
HintDot.SetConsent(true);   // full mode: nothing sent before this, an install id after
HintDot.SetOptOut(true);    // "do not count me" in the settings: nothing is sent at all
```

These calls may come from any thread and never throw. Problems go to the console with a `[HintDot]`
prefix. **Window → Package Manager → HintDot → Samples** has a menu with a button per call.

## Layout

- `com.hintdot.unity/Runtime/Unity`: the Unity layer.
- `com.hintdot.unity/Runtime/Plugins/HintDot.Core.dll`: the engine-free core, built from
  [HintDot/hintdot-sdk-csharp](https://github.com/HintDot/hintdot-sdk-csharp), with its XML docs and
  PDB. `scripts/update-core.ps1 -Ref <tag>` rebuilds it from a release tag of that repository, cloned
  from GitHub, and checks the PDB against the tagged sources.
- `com.hintdot.unity/Tests/Runtime`: play-mode tests. They run in the Test Runner of a project that
  lists the package in `"testables"`.
- `dotnet/HintDot.Unity`: a compile check of the Unity layer outside the Editor, against the installed
  engine's DLLs: `dotnet build dotnet/HintDot.Unity`.

## Contributing and security

Issues are welcome. For pull requests see [CONTRIBUTING.md](CONTRIBUTING.md). Report a
vulnerability privately as described in [SECURITY.md](SECURITY.md).

## License

[MIT](LICENSE)
