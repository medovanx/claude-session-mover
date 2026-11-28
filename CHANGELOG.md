# Changelog

All notable changes to Claude Session Mover are listed here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and versions follow [Semantic Versioning](https://semver.org/).

## [2.0.2] - 2026-11-28

### Added
- A screenshot of the app in the README.
- The first release built and published by the release workflow: one self-contained `ClaudeSessionMover.exe`.

## [2.0.1] - 2026-11-28

### Fixed
- "Copy to destination" now uses the Fluent theme's accent style, so the primary action actually stands out instead of looking like every other button.
- Session rows in the grid are vertically centered instead of sitting flush against the top of each row.
- Account tabs look and behave like tabs: a hover highlight, and the selected one gets a filled background, bold text and an accent underline.
- The single-file exe crashed on launch (`BadImageFormatException` on WPF's mixed-mode `DirectWriteForwarder.dll`). It now publishes with `IncludeAllContentForSelfExtract`, and releases ship one `ClaudeSessionMover.exe`.

### Added
- Pushing a version tag builds, tests and publishes the release exe automatically (`.github/workflows/release.yml`).

## [2.0.0] - 2026-11-28

Rewritten from WinForms to WPF on .NET 11, with a native Windows 11 look.

### Added
- **Delete session…** removes the selected session(s) from an account/org the same way Claude Desktop itself does: it deletes the `local_<id>.json` pointer and leaves a `deleted_<id>` tombstone, so a running Desktop app recognizes it as a real deletion. Confirms first and cannot be undone.
- A **Size** column for each session, sortable like every other column (click a header to sort, click again to reverse).
- Right-click a tab for **Rename this account/org…** and **Delete this account/org (if empty)…** — unambiguously tied to the tab, not floating buttons that looked like they acted on the session list.

### Changed
- Rebuilt the UI in WPF with .NET's Fluent theme (`ThemeMode="System"`), matching the rest of this account's apps (Sunplus Channel Studio): native Windows 11 styling, dark/light aware, Segoe Fluent Icons instead of text-only buttons, and real spacing between sections instead of a cramped WinForms layout.
- Moved to .NET 11 and the latest C# language version.
- The sessions list is a `DataGrid` now, with built-in column sorting and a checkbox column for Archived.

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

[2.0.2]: https://github.com/medovanx/claude-session-mover/releases/tag/v2.0.2
[2.0.1]: https://github.com/medovanx/claude-session-mover/releases/tag/v2.0.1
[2.0.0]: https://github.com/medovanx/claude-session-mover/releases/tag/v2.0.0
[1.0.4]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.4
[1.0.3]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.3
[1.0.2]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.2
[1.0.1]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.1
[1.0.0]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.0
