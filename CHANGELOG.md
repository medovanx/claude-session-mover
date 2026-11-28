# Changelog

All notable changes to Claude Session Mover are listed here.
The format follows [Keep a Changelog](https://keepachangelog.com/en/1.1.0/) and versions follow [Semantic Versioning](https://semver.org/).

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

[1.0.1]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.1
[1.0.0]: https://github.com/medovanx/claude-session-mover/releases/tag/v1.0.0
