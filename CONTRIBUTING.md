# Contributing

Thanks for helping. NerdLaunch is meant to stay small enough that someone who knows C# can read all of it in an afternoon and check its privacy promises, so the rules below matter as much as the code.

## Rules

- **No networking code.** No `HttpClient`, sockets, WebView2, or packages that connect anywhere. CI fails if any appear.
- **No keyboard hooks.** Hotkeys use `RegisterHotKey` only: no `SetWindowsHookEx`, raw input, clipboard or screen capture.
- **The agent stays small.** `NerdLaunch.Agent` is Native AOT, plain Win32, with no UI framework and no NuGet packages.
- **No new packages without discussion.** Open an issue first and say what the built-in alternative would cost. Every package is listed in `Directory.Packages.props` and explained in the README.
- **Core stays free of Windows APIs.** `NerdLaunch.Core` targets plain `net10.0` so a future macOS app can follow the same rules and read the same `config.json`.
- **Every user-facing string in the settings app goes in** `src/NerdLaunch.Settings/Strings/en-US/Resources.resw`. The agent's few strings are in `AgentStrings.cs`.
- **Tests for every Core change**, in `tests/NerdLaunch.Core.Tests`.
- **Actions only run from a registered key or the Test button.** Nothing else (command-line switches, messages, files) may trigger one.

## Layout

| Folder | What's in it |
| --- | --- |
| `src/NerdLaunch.Core` | Config model, load and save, validation, shortcuts, import and export. No Windows APIs. |
| `src/NerdLaunch.Windows` | Hand-written Win32 interop shared by both programs: hotkeys, launching, icons, the Run key. |
| `src/NerdLaunch.Agent` | The tray agent (`NerdLaunch.exe`). |
| `src/NerdLaunch.Settings` | The WinUI 3 settings window. |
| `tests/NerdLaunch.Core.Tests` | xUnit tests for Core. |
| `installer` | The Inno Setup script. |
| `docs/BRIEF.md` | The original design brief. |

## Building

You need Windows, the .NET 10 SDK, and Visual Studio's "Desktop development with C++" workload (plus the ARM64 build tools for Arm builds).

```powershell
dotnet build -c Release -p:Platform=x64
dotnet test --project tests/NerdLaunch.Core.Tests
./scripts/check-no-network.ps1
./scripts/publish.ps1 -Rid win-x64      # agent + settings in artifacts/publish/win-x64
./scripts/package.ps1 -Rid win-x64      # installer + portable zip in artifacts/release (needs Inno Setup)
```

Set `DOTNET_CLI_TELEMETRY_OPTOUT=1` and `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` to keep the build tools from sending usage data.

## Commits and pull requests

Small commits with plain messages: the history is part of what people review. Say in the pull request how you checked the change, and include a screenshot for anything visible.

## Releases

Pushing a `v*` tag (for example `v1.0.1`) runs `.github/workflows/release.yml`. It builds both architectures, makes the installers and zips, and publishes a release with SHA-256 checksums and build provenance attestations. Update `CHANGELOG.md` and the version in `Directory.Build.props` first.
