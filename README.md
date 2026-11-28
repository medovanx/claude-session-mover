<div align="center">

<img src="docs/icon.png" width="128" alt="Claude Session Mover icon">

# Claude Session Mover

**Make a Claude Desktop session show up in another account's sidebar.**

A small Windows utility that copies a Code-tab session's pointer file between the account/org folders Claude Desktop keeps on disk, so a session created under one account or org also appears in another's sidebar.

[![Release](https://img.shields.io/github/v/release/medovanx/claude-session-mover?style=flat-square&color=16a34a)](https://github.com/medovanx/claude-session-mover/releases/latest)
[![CI](https://img.shields.io/github/actions/workflow/status/medovanx/claude-session-mover/ci.yml?branch=main&style=flat-square&label=CI)](https://github.com/medovanx/claude-session-mover/actions/workflows/ci.yml)
[![License: MIT](https://img.shields.io/badge/license-MIT-16a34a?style=flat-square)](LICENSE)
![Windows 10 | 11](https://img.shields.io/badge/Windows-10%20%7C%2011-16a34a?style=flat-square&logo=windows)
![.NET 11](https://img.shields.io/badge/.NET-11-16a34a?style=flat-square&logo=dotnet)

<img src="docs/screenshots/main-window.png" alt="Claude Session Mover's main window: account tabs, the sessions list, and the destination picker" width="860">

<sub>Session titles, folders and the data path are blurred.</sub>

</div>

---

## Why

Claude Desktop's Code tab sidebar only lists the sessions sitting under whichever account and organization you're currently signed in as. Switch accounts, or switch organization under the same account, and sessions created under the other one vanish from the sidebar — even though their transcripts are still on disk and `claude --resume <id>` can still open them from a terminal. This is tracked upstream as [anthropics/claude-code#74662](https://github.com/anthropics/claude-code/issues/74662); as of writing there is no official fix, and the built-in `claude://resume` deep link only recovers CLI-created sessions, not ones created in Desktop.

Claude Session Mover is the same fix several people in that thread were scripting by hand, wrapped in a small UI: it finds a session's `local_<id>.json` pointer file wherever it lives and copies it into another account/org folder. The copy never touches the original, so the session keeps showing under its first account too.

## Features

- **Finds every account/org folder** Claude Desktop keeps under `%LocalAppData%\Claude-Data\<profile>\claude-code-sessions`, with how many sessions each one holds.
- **Lists each session** with its title, working folder, model, size and last activity. Click a column header to sort by it, click again to reverse.
- **No raw GUIDs.** Each account/org folder shows as "Account 1", "Account 2 – Org 2", and so on, instead of its GUIDs. Right-click a tab for **Rename this account/org…**, to something like "Personal" or "Work" — kept in a small file next to the tool, never inside Claude's own data.
- **Never touches your credentials.** Claude Desktop keeps no plaintext account email or org name on disk — only an encrypted OAuth token cache. This tool does not read or decrypt it; see [How it works](#how-it-works).
- **Copies with one click**, into any other account/org folder, with multi-select for several sessions at once. A session already present at the destination is skipped unless you tick "Overwrite".
- **Delete session…** removes the selected session(s) the same way Claude Desktop itself does — a pointer file removed and a tombstone left behind, so a running Desktop app recognizes the deletion. Confirms first; cannot be undone.
- **Delete this account/org (if empty)…**, on the tab's right-click menu, removes an account/org folder once it holds no sessions. Confirms first, shows the exact path, and refuses if the folder still has sessions in it.
- **No admin rights, no network access.** It only reads and writes inside your own `Claude-Data` folder.

## Install

1. Download **`ClaudeSessionMover.exe`** from the [latest release](https://github.com/medovanx/claude-session-mover/releases/latest). It's a single self-contained file.
2. Put it somewhere permanent and run it. Close Claude Desktop first if you're about to copy a session that's currently open, so nothing is mid-write.
3. After copying, restart Claude Desktop (or switch Code tabs) for the sidebar to pick up the change.

The exe is self-contained, so you don't need to install .NET.

## Usage

1. Pick the **source account/org** tab — the one the session currently lives under.
2. Select one or more **sessions** in the list.
3. Pick the **destination account/org** at the bottom.
4. Click **Copy to destination**.

## How it works

Claude Desktop keeps each session as a JSON file named `local_<guid>.json`, holding its title, working folder, model and metadata — no account or org id inside the file itself. Which account's sidebar shows it is decided purely by the folder it sits in: `claude-code-sessions\<accountGuid>\<orgGuid>\`. Copying the file into another `<accountGuid>\<orgGuid>\` folder is therefore enough to make it appear there too; nothing else needs to change.

The account's email and organization name are not stored anywhere in that folder, or in plaintext anywhere else on disk — only inside `config.json`'s encrypted OAuth token cache, which Claude Desktop decrypts for its own UI through the OS's per-user credential store. This tool deliberately does not decrypt that cache: doing so would extract a live, reusable API bearer token, not just a display name, and that's a materially riskier capability to ship than reading session metadata. Instead each account/org folder gets a plain numbered name, which you can rename to whatever you actually call that account.

## Build from source

Requires the .NET 11 SDK on Windows.

```bash
dotnet build ClaudeSessionMover.slnx -c Release
```

```bash
dotnet test ClaudeSessionMover.slnx
```

```bash
dotnet publish src/ClaudeSessionMover/ClaudeSessionMover.csproj -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeAllContentForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -o publish
```

`IncludeAllContentForSelfExtract` is required: WPF's `DirectWriteForwarder.dll` is mixed-mode and fails to load from inside the bundle.

Pushing a `vX.Y.Z` tag that matches `<Version>` in `Directory.Build.props` runs the release workflow, which tests, publishes this exe and creates the GitHub release with notes from `CHANGELOG.md`.

### Project structure

```
Claude Session Mover/
├── src/
│   ├── ClaudeSessionMover.Core/   Finding and copying session files (no Windows or UI code)
│   └── ClaudeSessionMover/        The WPF UI (Windows 11 Fluent theme)
└── tests/
    └── ClaudeSessionMover.Core.Tests/
```

## License

MIT — see [LICENSE](LICENSE).
