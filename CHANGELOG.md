# Changelog

All notable changes to Claude Session Mover are listed here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and versions follow [Semantic Versioning](https://semver.org/).

## [1.0.4] - 2026-11-28

### Changed
- The source account/org list is now a row of tabs across the top instead of a wide list on the left — the sessions list gets the full window width.
- New icon: a simple, bold double-chevron mark on a terracotta gradient — legible at every size from a 16px taskbar icon up, and it finally shows in the title bar and taskbar (the window wasn't loading the embedded icon before).

## [1.0.3] - 2026-11-28

### Changed
- Reverted the folder-guessed account/org names from 1.0.2 — back to plain "Account N" / "Account N – Org M", per feedback that the guesses were more confusing than the hashes they replaced. Manual rename is still there.

### Added
- **Delete (if empty)…** for an account/org folder with zero sessions — confirms first, shows the full path, deletes the folder (and its parent account folder too, if that was its last org), and is refused if the folder still has sessions.
- Click a column header in the sessions list to sort by it (title, folder, model, last activity, archived); click again to reverse.

## [1.0.2] - 2026-11-28

### Changed
- Account/org folders are now named automatically from the project folder their sessions work in most (e.g. "MTA Conquer"), instead of a generic "Account N" — no manual rename needed for an account that has sessions. Renaming is still available for an empty account, or to override the guess.
- Confirmed there is no plaintext account email/org name anywhere on disk to read automatically: Claude Desktop keeps it only inside an encrypted OAuth token cache. This tool will not decrypt that cache — doing so would extract a live, reusable API credential, which is a materially different and riskier capability than reading session metadata.

## [1.0.1] - 2026-11-28

### Changed
- Account/org folders no longer show their raw GUIDs. Each one gets a default "Account 1", "Account 2 – Org 2" name, and can be renamed (double-click, or the **Rename…** button) to something like "Personal" or "Work" — kept in a small local file next to the tool, never inside Claude's own data.

## [1.0.0] - 2026-11-28

The first release.

### Added
- Lists every account/org folder Claude Desktop keeps under `%LocalAppData%\Claude-Data\<profile>\claude-code-sessions`, with a session count for each.
- Shows every session in the selected account/org: title, working folder, model and last activity.
- Copies a session's pointer file into another account/org folder, so it shows up in that account's sidebar — a workaround for [anthropics/claude-code#74662](https://github.com/anthropics/claude-code/issues/74662).
- Never touches the source file; an existing destination file is skipped unless "Overwrite" is checked.
- Multi-select copy, and a Refresh button for when the Desktop app is adding sessions live.

[1.0.4]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.4
[1.0.3]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.3
[1.0.2]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.2
[1.0.1]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.1
[1.0.0]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.0
