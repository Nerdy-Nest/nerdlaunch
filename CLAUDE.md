# NerdLaunch

A Windows tray app that runs an action when a registered key combination is pressed. The full spec is [docs/BRIEF.md](docs/BRIEF.md). Work one milestone at a time.

## Non-negotiables

- **No networking code.** No `HttpClient`, `System.Net.Http`, `System.Net.Sockets`, WebView2, or any package that phones home. `scripts/check-no-network.ps1` enforces this in CI.
- **No keyboard hooks.** Hotkeys use `RegisterHotKey` only. No `SetWindowsHookEx`, raw input, clipboard or screen capture.
- **The agent stays small.** `NerdLaunch.Agent` is Native AOT, plain Win32, no UI framework and no NuGet packages.
- **No new packages without asking.** Ask first, and say what the built-in alternative would cost. Every package is listed in `Directory.Packages.props` and explained in the README.
- **Core stays free of Windows APIs.** `NerdLaunch.Core` targets plain `net10.0` so the rules can be mirrored by the Mac app. Win32 interop goes in `NerdLaunch.Windows`.
- **Every user-facing string in the settings app goes in `.resw`.** The agent's few strings live in `AgentStrings.cs`.
- **Tests for every Core change** in `tests/NerdLaunch.Core.Tests`.
- **Never run elevated.** Both programs refuse to start as administrator.

## Style

- Plain, readable C#. No clever abstractions. Someone should be able to read the whole codebase in an afternoon.
- P/Invoke is hand-written with `[LibraryImport]`, declaring only what is used.
- Small commits with plain messages. The history is part of what people review.

## Build

```
dotnet build -c Release -p:Platform=x64
dotnet test --project tests/NerdLaunch.Core.Tests
./scripts/publish.ps1 -Rid win-x64      # agent + settings into artifacts/publish/win-x64
./scripts/package.ps1 -Rid win-x64      # installer + portable zip into artifacts/release (needs Inno Setup)
```

Native AOT needs the Visual Studio "Desktop development with C++" workload (plus the ARM64 build tools for win-arm64).
Set `DOTNET_CLI_TELEMETRY_OPTOUT=1` and `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` to keep the build tools quiet too.
