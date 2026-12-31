# HintDot SDK for Unity

[HintDot](https://hintdot.com) analytics for Unity games: sessions, levels, custom events, errors,
crashes and hardware, queued on disk for offline play. Unity 2022.3 or later.

## Platforms

- **Supported:** Windows, macOS and Linux players and dedicated servers, and the Editor on them.
- **Crash reports** come only from Windows players, the one case where Unity's crash handler writes
  a report.
- **WebGL:** works without threads. The queue is kept in the browser's IndexedDB, and leaving the tab
  sends what is queued. There is no freeze watch.
- **Android and iOS:** tested with Unity 2022.3 on one phone each, Android 14 and iOS 27. Not tested with Unity 6 there yet.
  On Android 11 and later the next launch also reads why the system closed the game. iOS does not tell it.
- **Apple's privacy manifest:** the package has a `PrivacyInfo.xcprivacy`, which Unity 2022.3.18 and later merges into
  the Xcode project. It declares an install id, product interaction, crash, performance and other diagnostic data, for
  analytics, linked to the player and not used for tracking. The player feedback is sent only when your game calls it, so
  it is not in the file: declare its text, screenshot and save file in your game's own manifest if you use it.

## Install

Package Manager → **+** → **Install package from git URL**:

```
https://github.com/HintDot/hintdot-sdk-unity.git?path=com.hintdot.unity#<version>
```

Replace `<version>` with a tag from [Releases](https://github.com/HintDot/hintdot-sdk-unity/releases),
such as `v0.1.0`: the newest one marked Latest, or a pre-release to try what comes next. A tag keeps
the version fixed until you change it. Drop `#<version>` to follow `main`.

## Set up

1. Create the folder `Assets/Resources`, if there is none. In it choose **Create → HintDot → Settings** and keep the
   name `HintDotSettings`. Any other `Resources` folder inside `Assets` works too.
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
HintDot.GameReady();        // the main menu is up: how long the player waited for it
HintDot.SetFeedbackSaveProvider(() => HintDotSave.FromFile(savePath)); // once: how the SDK gets the player's save
HintDot.CaptureFeedbackScreenshot(preview => { /* show it in the form */ }); // when the player opens the form
HintDot.CaptureFeedbackSave(size => { /* "Attach save (2.3 MB)" */ });     // at the same moment
HintDot.SendFeedback(text, HintDot.FeedbackBug, props, attachDetails, attachScreenshot, attachSave); // from the game's own form
```

`SendFeedback` takes what the player wrote, `FeedbackBug`, `FeedbackIdea` or `FeedbackOther`, and whether the player ticked "Attach
technical details" in the game's form (off until ticked): then the last lines of the Unity log go with the message.
Without consent the message is still sent, alone, with no id or session. A ready window is the
[Feedback Form sample](#a-ready-feedback-window).

`CaptureFeedbackScreenshot` takes the frame when the player presses the game's "report a bug" button, before the form is
drawn, scaled to 1280 pixels on the long side and kept in memory as a JPEG of quality 75 (`ScreenshotSize`, Small
(854 px), Medium (1280 px) or Large (1920 px), and `ScreenshotQuality` in the settings change both. A picture larger than the
service accepts is not sent). `attachScreenshot` sends it with the message
when "Attach screenshot" is ticked. Tick it by default and show the picture beside it: the player sees what goes and can
untick it, since a frame may show a name or a chat. The picture goes after
its message, waits on disk while offline, and never touches the disk without consent. Call it on the main thread.

The player can mark up the picture before sending: circle the bug, or hide a name or a chat under a black box.
`HintDotScreenshotMarkup.Create(preview)` makes an editable copy with pen strokes, boxes and Undo, and
`HintDot.SetFeedbackScreenshot(markup.Texture)` replaces the kept picture with it, the marks burned in and the original
dropped. Let the player draw on the picture shown over the whole screen, not on a thumbnail. The Feedback Form sample
has such an editor: Mark up, or a press on the picture.

The player's save lets you load the game where the player was and replay the bug. `SetFeedbackSaveProvider` registers
how the SDK gets it: `HintDotSave.FromBytes` for a state the game serialises on demand, `HintDotSave.FromFile` for its
last checkpoint. `CaptureFeedbackSave` calls the provider when the player presses "report a bug", so a checkpoint
written later does not replace it, then copies and compresses the save off the main thread and gives its size.
`attachSave` sends it after the message when "Attach save" is ticked. Leave that check off until the player ticks it:
the player does not see what a save holds. The service takes up to 50 MB after compression. The save waits for Wi-Fi
or a cable by default (`SaveFilesOnWifiOnly`), and stays in memory only without consent. A downloaded save came through
the game's public key: load it as the player's word, never with a deserializer that can run code (`BinaryFormatter`).
A game that needs seconds or minutes to make a save gives its last checkpoint (`FromFile`), or makes a new one without
freezing with `SetFeedbackSaveProviderAsync`. The message never waits: the save follows it once it is there, while the
game runs. The token is cancelled when nobody needs the save any more.

```csharp
HintDot.SetFeedbackSaveProviderAsync(async token =>
{
    byte[] world = await SaveWorldAsync(token); // your own saving, off the frame
    return HintDotSave.FromBytes("world.sav", world);
});
```

When the player closes your form without sending, call `HintDot.DiscardFeedback()`: the picture and the save go at once,
from disk too. The Feedback Form sample does it.

How many screenshots and saves one player may store a day is set in the app's settings on HintDot.

Without a connection the pictures and saves wait on the player's disk, up to `MaxFeedbackFilesMb` in the settings (200 MB
by default). Past it the oldest file goes with a console warning, and its message is still sent. Without consent they
wait in memory, at most 25 MB, and are lost when the game quits. How large one file may be is the service's to say: it
refuses a larger one, and the console says why.

Each session's frame rate and quality level go with its end, outside the Editor. `CollectFps` in the
settings turns it off.

So do the memory the game takes (`CollectMemory`) and how long it took to start (`CollectStartup`): from the start of the
process to the first frame, on Windows, macOS and Linux, and to `HintDot.GameReady()`, which the game calls when the player
can play. Without that call HintDot cannot tell who left while the game was loading.

These calls, `CaptureFeedbackScreenshot`, `CaptureFeedbackSave`, `SetFeedbackScreenshot` and the markup aside, may come from any thread and never throw. Problems go to the console with a `[HintDot]`
prefix.

**Window → Package Manager → HintDot → Samples → Basic** imports a ready scene with a button per call. It uses
your `Resources/HintDotSettings`: with `DebugApiKey` filled in, open `Basic.unity` and press Play. When HintDot is not
started, the scene says how to create the settings. If your game calls `HintDot.Init` itself, put your settings asset
into the **Settings** field of the scene's sample menu.

## A ready feedback window

**Window → Package Manager → HintDot → Samples → Feedback Form** imports a window for your game, a Canvas prefab. It is
copied into your `Assets`, so change anything in it. It needs TextMeshPro: the `com.unity.textmeshpro` package, or
Unity 6, where it comes with `com.unity.ugui`. Without it the sample's scripts are left out of the build.

1. Put `HintDotFeedbackForm.prefab` into your scene.
2. Call `form.Open()` from your "report a bug" button, or wire it to the button's `OnClick` in the Inspector.
   `form.Open(props)` adds your own properties, such as the level.
3. Stop your game's controls on the form's `Opened` and give them back on `Closed`, or typing moves the character.
   The window works while the game is paused with `Time.timeScale` at 0.

It takes the screenshot and the save before it shows. The save's row is there when you set a
`SetFeedbackSaveProvider` or `SetFeedbackSaveProviderAsync`. While `HintDot.OptedOut` is true nothing is sent, so hide your button: the window would say that the
message could not be sent.

- **Colours:** open the prefab and change `Themes/HintDotFeedbackDark`: a colour per role, the font and the sprites. The
  prefab repaints at once. Choose `HintDotFeedbackLight` or a copy of your own on the form's **Theme Applier**, or set
  `form.Theme`.
- **Texts:** all in `HintDotFeedbackTexts`. For another language make a copy and set `form.Texts` before it opens.
- **Fonts:** players write in any language. Give your TextMeshPro font fallback fonts for them: a letter it lacks shows
  as a square in the field. The message is sent as written.
- **Input:** the old Input Manager and the Input System package, a mouse, touch and a gamepad. Drawing on the
  screenshot needs a mouse or a finger.

`Demo/FeedbackFormDemo.unity` shows it. It opens without a key. To send, it uses your
`Resources/HintDotSettings`, with `DebugApiKey` filled in. The demo leaves the consent to your game: without it the
message is sent alone, with no session.

## Debugging

- `VerboseLog` in the settings logs every event queued or dropped and every send's outcome to the
  console, in any build where it is on. Off by default.
- When it starts, HintDot writes one line to the console in the Editor and development builds, `VerboseLog` or not:
  whether it collects, and if not, why. In full mode nothing is collected before `HintDot.SetConsent(true)`.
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
