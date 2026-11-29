# Changelog

## 0.1.0

First public release, with HintDot.Core 0.1.0.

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
