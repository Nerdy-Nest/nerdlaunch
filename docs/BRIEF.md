# NerdLaunch for Windows — Build Brief

Oct 26, 2026 · @Shahroz

## Overview

Build a small, open-source Windows tray app that turns any keyboard or macropad into a Stream Deck: a key combination runs an action the user picked (open an app, a file or folder, a website, or a command).

- **Name:** NerdLaunch, a Nerdy Nest app kept separate from Custom Drive (the web drivers).
- **Who it's for:** Nerdy Nest customers with a macropad or keyboard set up in Custom Drive, and anyone else who wants hotkey launchers.
- **How it fits with Custom Drive:** the web driver maps a macropad key to an unused key or combination (F13–F24, or Ctrl+Alt+F13 and similar). NerdLaunch listens for those combinations and runs the action. The browser can't launch programs, which is the only reason NerdLaunch exists.
- **No hardware coupling:** NerdLaunch never talks to USB devices. It only sees key combinations, so it works with every board on Custom Drive, and any other keyboard.
- **Platforms:** Windows 10 (22H2) and Windows 11 first. A native macOS app comes later and reads the same config format.
- **Licence and home:** MIT licence, public GitHub repo under the Nerdy Nest account, releases published there.

## Principles

Every decision in the build should trace back to these five rules. When in doubt, pick the option a privacy-minded reviewer would find least surprising.

1. **Private by construction.** The app makes no network connections at all: no telemetry, analytics, crash reporting, update pings or remote config. Nothing leaves the PC.
2. **Sees only what it needs.** Global hotkeys use the Win32 `RegisterHotKey` API, so the app is told only about the combinations the user registered. No low-level keyboard hook, so it can never see other typing.
3. **Small and readable.** Few dependencies, plain code, no clever abstractions. Someone who knows C# should be able to read the whole codebase in an afternoon and check the claims above.
4. **Native Windows look.** WinUI 3 with Fluent controls, Mica backdrop, system light/dark theme and accent colour. It should look like a calm, modern Windows 11 app (a fixed sidebar and clean cards), not a web page in a window.
5. **No surprises.** Runs as the normal user (never asks for admin), starts only if the user enables it, stores settings in one human-readable JSON file, and uninstalls cleanly.

## Technology and dependencies

Native C# on .NET 10 (LTS), split into two programs so only a few MB run in the background: a tiny tray **agent** that is always on, and a WinUI 3 **settings app** that runs only while its window is open. The Mac version will be a separate SwiftUI app sharing only the config format.

- **Agent** (`NerdLaunch.Agent`): plain Win32, no UI framework, compiled with Native AOT. Registers hotkeys, runs actions, owns the tray icon. Target: under 10 MB of memory when idle and under 5 MB on disk.
- **Settings app** (`NerdLaunch.Settings`): the Fluent window described in UI and UX. Started from the tray's Open item, edits `config.json`, and fully exits when its window closes.
- **How they talk:** after saving, the settings app sends the agent a registered window message to reload the config; while the shortcut box is recording, it sends Suspend and then Resume, so the agent doesn't swallow the key being recorded. These messages can only reload, suspend or resume; they can never run an action. The agent writes `status.json` (which hotkeys registered, which failed and why) for the settings app to show. The settings app doesn't poll: Windows tells it when `status.json` is written (a `FileSystemWatcher` on the settings folder) and when the agent's process ends, by quitting or crashing. It also checks when its window is activated.

| Part | Choice | Why |
| --- | --- | --- |
| Language / runtime | C#, .NET 10 LTS | Long support window, well known, easy to audit |
| Agent | Win32 app, Native AOT, `InvariantGlobalization`, trimmed | No runtime to load at start; smallest idle footprint short of C or Rust |
| Tray icon | `Shell_NotifyIcon`, hand-written in the agent | No package needed |
| Settings UI | WinUI 3 (Windows App SDK, latest stable) | Fluent controls, Mica, theme and accent support out of the box |
| App model | Unpackaged, self-contained (`WindowsAppSDKSelfContained=true`); the settings app is Native AOT too | No Store or MSIX signing needed; runs from a per-user folder; no separate .NET runtime (or its unused networking libraries) in the install folder |
| Shared code | `NerdLaunch.Core` (config, validation, shortcuts) and `NerdLaunch.Windows` (Win32 interop), both AOT-compatible | Agent and settings app behave identically |
| MVVM helpers | CommunityToolkit.Mvvm (MIT), settings app only | Removes boilerplate; Microsoft-maintained |
| Settings file | System.Text.Json with source generation | Built in; source generation is required for Native AOT |
| Win32 calls | `LibraryImport` source-generated P/Invoke, hand-written | Only a handful of calls; avoids a large interop package |
| Tests | xUnit | Standard |
| Installer | Inno Setup script, plus a portable zip | Free, readable script, per-user install without admin |

**No other runtime dependencies.** The agent uses nothing beyond .NET itself. Each new package (in either program) needs a line in the README saying what it does and why the built-in option wasn't enough.

## How it works

A key press on the macropad reaches Windows as an ordinary key combination; Windows tells NerdLaunch only when it matches a registered combination, and NerdLaunch runs the matching action.

&#91;embedded content: hotkey flow · 4 steps, 1 branch\]

Only registered combinations ever reach NerdLaunch; all other typing goes straight to the focused app.

**Hotkeys**

- Register each enabled binding with `RegisterHotKey(hwnd, id, modifiers | MOD_NOREPEAT, vk)`. Unregister on disable, edit, pause and exit.
- WinUI 3 windows don't expose a message loop, so create a hidden **message-only window** (`HWND_MESSAGE`) on the UI thread just to receive `WM_HOTKEY`. Don't subclass the main window: the app must keep working while the window is closed.
- Supported keys: F1–F24, A–Z, 0–9, number pad keys, and the media and navigation keys `RegisterHotKey` accepts. Modifiers: Ctrl, Alt, Shift, Win.
- If registration fails because another app owns the combination, show it on that binding ("In use by another app") and keep everything else running.
- **Suggested combinations** for macropads: F13–F24 first, then Ctrl+Alt+F13 onward. Warn (don't block) when a combination is a plain letter or number, or matches a common Windows shortcut (Ctrl+C, Alt+Tab, Win+L and so on).

**Actions** (all launched with `ShellExecuteEx`, the same way Explorer opens things)

| Type | Target | Options |
| --- | --- | --- |
| Open app | `.exe`, `.lnk`, or an installed app from the Start menu | Arguments, start folder, run as administrator (shows the normal UAC prompt), if already open: start another or switch to it |
| Open file or folder | Any path | None |
| Open website | `http`/`https` URL only | None |
| Run command | A program plus arguments (no shell string parsing) | Start folder, hide window, run as administrator |

- "Switch to it" finds a top-level window of a running process with the same executable path and brings it to the front; if none is found, start a new one.
- Installed Store apps: launch through `shell:AppsFolder\<AppUserModelID>`, listed from the Start menu's apps folder.
- Errors (missing file, cancelled UAC) show as a quiet Windows notification and on the binding's row, never as a blocking dialog.

**Tray and lifetime**

- The agent runs one instance only. Starting it again does nothing except open the settings app.
- Tray menu: Open settings, Pause all hotkeys / Resume, Quit. Left-click opens settings.
- The settings app runs one instance only (a second start brings its window forward) and fully exits when its window closes. The agent keeps running.
- If the settings app is started while the agent isn't running, it offers to start it.
- Optional "Start with Windows" writes a value under `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` for the **agent only** (no admin). Off by default.

## Scope

Version 1 is a launcher and nothing more: bindings, the four action types, tray, start with Windows, import and export.

**In v1**

- Add, edit, duplicate, reorder, enable/disable and delete bindings.
- Record a combination by pressing it (the macropad key itself) while the editor is focused.
- Pick targets with the system file picker, a folder picker, or an "Installed apps" list.
- Show each target's own icon in the list.
- Pause all hotkeys from the tray or the window.
- Export and import bindings as a JSON file (see Security for import rules).
- Light, dark and system theme; follows the Windows accent colour.
- English UI, with every string in `.resw` resources so translations can be added later. Until then WinUI's own language files ship in English only, on purpose: they would only mix other languages into an English window. On a Windows in another language those texts fall back to English. WinUI's `.pri` files hold every language in one file and are kept whole, so texts from those can still appear in the user's own.

**Out of scope for v1** (keep the code open to these, don't build them)

- Talking to the macropad over USB, or knowing which device sent a key.
- Per-app profiles (different actions depending on the focused app).
- Multi-action sequences, typing text, media control, OBS or Discord integrations, plugins.
- Cloud sync, accounts, in-app updates, update checks.
- macOS (separate app later, same config format).
- Microsoft Store / MSIX packaging.

## UI and UX

The app should feel calm and modern, in the Windows 11 style: a Mica window with a fixed sidebar, a lighter content layer, and cards with 8 px corners, a hairline stroke, a semi-bold title, quiet secondary text and plenty of space. Use only built-in WinUI 3 controls, theme resources and Segoe Fluent Icons; no custom colours, fonts or images apart from the app icon. The accent colour is always the one set in Windows.

**Window**

- Custom title bar (`ExtendsContentIntoTitleBar`), Mica backdrop, default 1000 × 700, minimum 640 × 480. Remember size and position.
- The page is one lighter rounded panel (8 px corners) floating on the Mica backdrop with an 8 px gap above, below and to its right. The sidebar sits directly on the backdrop.
- Spacing is always 4, 8, 12, 16 or 24 px: cards start 12 px from the panel's edges with 12 px between them (8 px in the list of keys), and have 16 px inside. Icons are 20 px, 16 px in buttons and labels, 12 px for small marks.
- A fixed sidebar (no hamburger button): the app icon and name at the top, then **Keys** and **Settings**, the selected one a rounded tile (40 px tall, 8 px corners) tinted with the accent colour. At the bottom, NerdLaunch's status: "Running" with "5 keys active", "Paused" or "Not running". It is 192 px wide; below a window width of 820 px it shrinks to a 68 px rail of icons, with the names as tooltips.
- The panel's first row (64 px, taller with larger text) is the header: the page title on the left, lined up with the cards, and the minimise, maximise and close buttons on the right, on the same line. The app draws these as three rounded 36 × 40 px buttons, 2 px apart, and gives their places to Windows with `InputNonClientPointerSource`, so clicks, dragging, the system menu and the snap layouts are still Windows' own.

**Keys page**

- A slim summary card: how many keys are **Active**, **Turned off** and **Need attention**, as large numbers. Not a dashboard; nothing else goes in it.
- Then a command row: **Add key** (accent button) and **Pause all** (toggle button).
- One card per binding, in the user's order: target icon in a rounded tile · name (semi-bold) · action summary in secondary text ("Opens Spotify", "Runs backup.ps1") · the shortcut drawn as key caps (`Ctrl` `Alt` `F13`, like Windows shortcut hints) · an on/off `ToggleSwitch` · a `…` menu with Edit, Duplicate, Move up, Move down, Delete. Clicking the card opens Edit.
- A card whose shortcut couldn't be registered or whose target is missing shows a small warning icon and the reason on the card.
- Empty state: "No keys yet", one line on how it works, **Add key**, and a link "Set up your macropad in Custom Drive" (opens the default browser; the app itself still makes no connection).

**Add / edit key** (a `ContentDialog` as tall as its fields, below the title bar so it never covers the window's buttons; it fits without scrolling at the default window size, and in a smaller window or with More options open the fields scroll while the footer stays put)

1. **Shortcut:** a box that says "Press the key on your macropad". It records the next combination pressed while it has focus and shows it as key caps, with a clear button. Inline warnings for conflicts with other bindings or common Windows shortcuts.
2. **Action:** one segmented choice of App, File or folder, Website, Command (radio buttons drawn as segments; Tab stops on the chosen one and the arrow keys change it). The fields below change with the choice (path, URL or program box, picker button). An app is always a tile with its icon and name: "Choose an app" at first, then **Change**. The tile opens a menu with **Installed apps** and **Browse for a file…**. An app from the Start menu shows only the tile, not its `shell:AppsFolder` id; an `.exe` or `.lnk` also shows its path below the tile, to check or edit.
3. **Name:** optional; defaults to the target's name.
4. **More options** (App and Command; an `Expander`, closed unless one of its options is already set): arguments, start folder, run as administrator, hide window (Command), if already open (App).
5. A footer with **Test** on the left, which runs the action once and shows the result beside it, and **Save** and **Cancel** on the right. Enter saves, except while the shortcut box is recording; Escape cancels.

**Settings page**

- Settings are grouped into cards, one row per setting (icon, title, description, control on the right) with a hairline between rows.
- **General:** Start with Windows (toggle) · Notify me when an action fails (toggle) · App theme: Use system setting / Light / Dark · Write a troubleshooting log (toggle).
- **Backup:** Export keys… · Import keys… · Open settings folder.
- **About** card: version, MIT licence, link to the GitHub repo, where the keys and settings are if this is a portable copy, and the line "This app never connects to the internet. Your keys and settings stay on this PC."

**Tray**

- Tooltip shows the name and state ("6 keys active" / "Paused"). Left-click opens the window. Right-click menu: Open, Pause all hotkeys / Resume, Quit.

**Accessibility**

- Every control reachable and usable by keyboard, with visible focus. `AutomationProperties.Name` on icon-only buttons and on key caps ("Control plus Alt plus F13").
- Works with Narrator, high contrast themes, 100–225% scaling and larger text size.
- While the shortcut box is recording, Tab still moves focus out (record Tab only with a modifier), so keyboard users can't get stuck.

## Config file

All settings live in one readable JSON file at `%APPDATA%\NerdyNest\NerdLaunch\config.json`; the future Mac app will use the same schema, so key and action names must stay platform-neutral.

**Portable mode:** the portable zip has a `portable.txt` file next to `NerdLaunch.exe`; the installer never does. When it is there, both programs keep everything they write (`config.json`, its backup, `status.json`, the troubleshooting log) in a `Data` folder there, and never read or write the `%APPDATA%` folder. Nothing is copied between the two; Export and Import do that.

- If the `Data` folder can't be written to, the agent says so when it starts and the Keys page says so for as long as the window is open.
- Each portable folder has its own agent and settings window, separate from an installed copy's. If two copies want the same combination, the first to start gets it and the other shows "In use by another app".
- "Start with Windows" is one Run value for whichever copy last turned it on. The switch is on only if the value starts this copy, so it shows off after the folder moves.

```json
{
  "schemaVersion": 1,
  "settings": {
    "startWithWindows": false,
    "notifyOnError": true,
    "theme": "system",
    "paused": false
  },
  "bindings": [
    {
      "id": "8f3c1a2e-5b7d-4e8a-9c21-7d4e5f6a8b90",
      "name": "Spotify",
      "enabled": true,
      "shortcut": { "modifiers": ["ctrl", "alt"], "key": "F13" },
      "action": {
        "type": "app",
        "target": "C:\\Users\\me\\AppData\\Roaming\\Spotify\\Spotify.exe",
        "arguments": "",
        "workingDirectory": "",
        "runAsAdmin": false,
        "ifRunning": "switch"
      }
    },
    {
      "id": "1b2c3d4e-0000-4000-8000-000000000002",
      "name": "Nerdy Nest",
      "enabled": true,
      "shortcut": { "modifiers": [], "key": "F14" },
      "action": { "type": "url", "target": "https://nerdy-nest.com" }
    }
  ]
}
```

- `action.type`: `app` · `file` (file or folder) · `url` · `command`. `app` targets may also be `shell:AppsFolder\<AppUserModelID>`. `command` adds `hideWindow`.
- `ifRunning` (`app` only): `new` or `switch`. `modifiers`: any of `ctrl`, `alt`, `shift`, `win`. `key`: names like `F13`, `A`, `1`, `Numpad5`, `MediaPlayPause`.
- Write safely: write to `config.json.tmp`, then replace the file, keeping the previous one as `config.json.bak`.
- If the file can't be read, start with no bindings, keep the bad file as `config.json.invalid-<date>`, and tell the user once. Never overwrite it silently.
- A newer `schemaVersion` than the app knows: open read-only and say so, rather than dropping fields.

## Security and privacy

The app can start programs, so the rules below are requirements, not nice-to-haves, and each one should be checkable by reading the code.

**Privacy**

- No networking code at all: no `HttpClient`, sockets, WebView, or packages that phone home. CI fails the build if any of these appear (see Repo and releases).
- No telemetry, analytics, crash reporting, "anonymous usage stats", ads or update checks. The About page states this in one line.
- No keyboard hooks (`SetWindowsHookEx` with `WH_KEYBOARD_LL`), no raw input, no clipboard access, no screen capture.
- No log file by default. An optional "Write a troubleshooting log" setting writes to the settings folder, records only action types and error codes (never paths, arguments or URLs), and caps the file at 1 MB.
- Only stores what the user typed into the app; nothing about the PC, user or other apps.

**Running actions safely**

- Actions run only from a registered hotkey or the Test button. No command-line switch, URL scheme, named pipe or other way for another program to trigger them; the agent's window messages can only reload, suspend or resume.
- Commands run as a program plus an arguments string via `ShellExecuteEx`; never through `cmd /c` with a built string. Users who want a shell can choose `cmd.exe` or `powershell.exe` as the program, visibly.
- "Run as administrator" only ever asks through the normal UAC prompt (`runas` verb). The app itself never runs elevated, and refuses to start if launched elevated (it explains why).
- URLs: only `http` and `https`.

**Importing bindings**

- Imported files may come from other people, so the import screen lists every binding with its full target, arguments and "runs as administrator" flag before anything is saved.
- Imported bindings arrive **disabled**; the user turns them on one by one or with "Enable all" after reviewing.
- Reject files over 1 MB, unknown action types, and anything that fails schema validation, with a clear message.

**Code hygiene**

- Nullable reference types on, warnings as errors, .NET analyzers on.
- Dependabot (or Renovate) for NuGet and GitHub Actions; GitHub's secret scanning and CodeQL enabled on the repo.
- `SECURITY.md` explaining how to report a problem privately.

## Repo and releases

Public repo `Nerdy-Nest/nerdlaunch`, MIT licence, with releases built by GitHub Actions from tagged commits so anyone can see exactly what went into a download.

```
nerdlaunch/
  src/
    NerdLaunch.Agent/      tray agent: Native AOT, no UI framework; hotkeys, actions, tray icon
    NerdLaunch.Settings/   WinUI 3 settings app: pages, dialogs, view models
    NerdLaunch.Core/       no Windows APIs: config model, load/save, validation, shortcut parsing
    NerdLaunch.Windows/    Win32 interop shared by both: RegisterHotKey, message-only window,
                           ShellExecuteEx, icons, Run key, agent messages
  tests/
    NerdLaunch.Core.Tests/ xUnit tests for Core
  installer/
    nerdlaunch.iss         Inno Setup script
    old-files.txt          files an upgrade from the old layout removes
    portable.txt           makes the portable zip portable
  docs/
    BRIEF.md  screenshots/
  README.md  PRIVACY.md  SECURITY.md  CONTRIBUTING.md  LICENSE  CHANGELOG.md
  .github/workflows/build.yml  release.yml
```

- `NerdLaunch.Core` has no Windows-specific code, so the rules (validation, schema, conflict checks) are unit-tested and can be mirrored by the Mac app.
- **README:** what it does, a screenshot, install steps, how to pair it with Custom Drive, the privacy promise in plain words, and how to build from source in three commands.
- **PRIVACY.md:** one page: what is stored, where, and that nothing is sent anywhere.
- **CI (`build.yml`, every push and PR):** restore, build Release x64 and ARM64, run tests, and a "no network" check that fails if source or dependencies reference `System.Net.Http`, `System.Net.Sockets`, `WebView2` or `HttpClient`, or if the publish folder contains a `System.Net.*` assembly or WebView2 file.
- **Releases (`release.yml`, on a `v*` tag):** build x64 and ARM64, produce `Setup-x64.exe`, `Setup-arm64.exe` and portable zips, publish SHA-256 checksums in the release notes, and attach build provenance (GitHub artifact attestations).
- **Install folder:** `NerdLaunch.exe` and `LICENSE.txt` (plus `portable.txt` and `Data` in a portable copy, or the uninstaller in an installed one), and an `App` folder with the settings app and all its files. Windows App SDK files NerdLaunch doesn't use (WebView2, `.winmd` metadata, other languages, push notifications, the bootstrapper) are left out when publishing.
- **Installer:** per-user install to `%LOCALAPPDATA%\Programs\NerdLaunch` or a folder the user picks, Start menu shortcut, no admin prompt. Two pages: the folder with Install, then Finish. An upgrade stays in its folder and doesn't ask. A folder that needs admin rights, holds a portable copy or has other files in it is refused with the reason, and for other files a `NerdLaunch` folder inside it is suggested. In the install folder, Setup and uninstall only remove files NerdLaunch installed. Uninstall removes the app and its Run key, and asks before deleting the settings folder.
- **Code signing:** not in v1. Unsigned builds will show a SmartScreen warning; the README explains "More info → Run anyway" and the checksums. Add an Authenticode certificate (or Azure Trusted Signing) later if it's sold to non-technical buyers.

## Milestones and acceptance

Build in five steps, each ending in something that runs, so problems show up early and each step is a clean commit history for reviewers.

1. **Skeleton:** solution and four projects, an agent with a tray icon (Open settings / Quit) published with Native AOT, an empty WinUI 3 settings window with Mica and NavigationView, single instance for both, CI building and running an empty test project.
2. **Core:** config model, load/save with backup and invalid-file handling, validation, shortcut parsing and formatting, conflict checks, with unit tests.
3. **Agent:** message-only window, register/unregister, the four action types, "switch to it", Pause all, error notifications, `status.json`, Reload / Suspend / Resume messages. Measure idle memory here and keep it under 10 MB.
4. **Settings app:** Keys page cards, Add/Edit dialog with shortcut recording and Test, Settings page, empty state, import review screen, accessibility pass.
5. **Ship:** installer and portable zip (see Portable mode), release workflow with checksums, README, PRIVACY.md, SECURITY.md, screenshots, v1.0.0 tag.

**Done when**

- [ ] A macropad key set to F13 in Custom Drive opens the chosen app within half a second, with the window closed and the app in the tray.
- [ ] With the settings window closed, the agent uses under 10 MB of memory (Task Manager, Details tab) and no CPU while idle.
- [ ] Ctrl+Alt+F13 to F24 and plain F13 to F24 all register and fire; a combination already taken by another app shows a warning on its card and doesn't stop the others.
- [ ] Each action type works, including a Store app, a `.lnk`, a folder, a URL, a command with a hidden window, and run as administrator (UAC prompt appears).
- [ ] "Switch to it" brings an open app forward instead of starting a second copy.
- [ ] Pause all stops every hotkey (the keys reach other apps normally) and Resume restores them.
- [ ] Start with Windows works after a reboot and is fully removed by turning it off or uninstalling.
- [ ] Settings survive a restart; a deliberately broken `config.json` is kept aside and reported, not overwritten.
- [ ] Imported bindings arrive disabled and the review screen shows every target and argument.
- [ ] With network monitoring running (for example Resource Monitor or Wireshark), the app makes no connections during install, use or uninstall.
- [ ] Looks right in light, dark and a high contrast theme, at 100% and 200% scaling; fully usable with keyboard and Narrator.
- [ ] Installs and uninstalls without an admin prompt on Windows 10 22H2 and Windows 11, x64 and ARM64.
- [ ] CI passes, including the no-network check; release assets have published SHA-256 checksums.

## Notes for Claude Code

Export this doc as Markdown into the repo as `docs/BRIEF.md`, and start the session by asking Claude Code to read it and propose a plan for milestone 1 only.

- Add a short `CLAUDE.md` at the repo root with the non-negotiables: no networking code, no keyboard hooks, the agent stays Native AOT with no UI framework or packages, no new packages without asking, Core stays free of Windows APIs, every user-facing string in `.resw`, tests for every Core change.
- Work one milestone per session or branch, and run the app between milestones. UI polish is easier to judge by looking than by reading XAML.
- Ask for small, reviewable commits with plain messages; this history is part of what people will inspect.
- When Claude Code suggests a package, ask what the built-in alternative would cost first.
- **Custom Drive side (separate small change):** add a "NerdLaunch keys" group to the web drivers' key pickers with F13–F24 and Ctrl+Alt+F13–F24, labelled "NerdLaunch 1–24", plus a link to the NerdLaunch download.

**Open questions**

- Name decided: NerdLaunch (NerdDeck and NerdKey stay free for possible hardware). Still to do: check GitHub, the Microsoft Store and a trademark search.
- GitHub account or organisation for the repo, and whether the Mac app later lives in the same repo.
- App icon: an existing Nerdy Nest mark, or a new simple key-cap glyph?
- Code signing: stay unsigned for v1, or budget for a certificate before customer release?
