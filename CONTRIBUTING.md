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
| `installer` | The Inno Setup script, the `portable.txt` that makes the portable zip portable, and `old-files.txt`, the files an upgrade from the old layout removes. |
| `docs/BRIEF.md` | The original design brief. |
| `site` | The landing page, nerdlaunch.nerdy-nest.com. |

## Building

You need Windows, the .NET 10 SDK, and Visual Studio's "Desktop development with C++" workload (plus the ARM64 build tools for Arm builds).

```powershell
dotnet build -c Release -p:Platform=x64
dotnet test --project tests/NerdLaunch.Core.Tests
./scripts/check-no-network.ps1
./scripts/publish.ps1 -Rid win-x64      # agent + settings in artifacts/publish/win-x64
./scripts/package.ps1 -Rid win-x64      # installer + portable zip in artifacts/release (needs Inno Setup)
```

The publish folder has `NerdLaunch.exe` and `LICENSE.txt` at the top, and the settings app with everything it needs in `App`. `AppInfo` in Core is the one place that knows this layout; both programs get each other's path, `portable.txt` and `Data` from it. Run the two programs together from the publish folder: in the build output (`bin`) each is in its own project's folder, so they can talk to each other while both are running, but can't start each other.

The programs in `artifacts/publish` use your real settings in `%APPDATA%`. To try something without touching them, extract the portable zip and run that copy.

Set `DOTNET_CLI_TELEMETRY_OPTOUT=1` and `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` to keep the build tools from sending usage data.

`publish.ps1` also checks the agent's 5 MB budget and runs `check-no-network.ps1` on the publish folder, which fails if a networking assembly (`System.Net.*`) or a WebView2 file is in it.

The settings app is published with Native AOT too, so `dotnet run` and a Debug build can work while the published app doesn't: unused code is trimmed away and some mistakes only show when the window opens. After changing the settings app, run `artifacts/publish/win-x64/App/NerdLaunch.Settings.exe` and try what you changed. In particular, don't cast an object that XAML hands back as `object` (a resource from `Resources[...]`, for example) to a WinUI class; its class may have been trimmed and the cast fails. Use XAML (`{ThemeResource}`, visual states) for that instead. The same goes for `AppWindow.Presenter`: `MainWindow` creates its own `OverlappedPresenter` rather than casting that one. And when a WinRT method takes a callback (`DispatcherQueue.TryEnqueue`, for example), pass a lambda, not a WinRT object's own method: `TryEnqueue(() => timer.Start())`, because `TryEnqueue(timer.Start)` fails at run time. Closing the window is another thing to try: some events, such as `LayoutUpdated`, are still raised after the window has closed, and using a WinRT object that closed with it (an `InputNonClientPointerSource`, for example) then crashes the app. Nobody sees that, because the window is already gone, so check that the exit code is 0 and let go of such objects in `Window.Closed`.

Files from the Windows App SDK that NerdLaunch doesn't use are left out of the publish folder by the `LeaveOut*.targets` files next to the settings project, one per kind of file, each saying why it isn't needed. If a new version of the package turns out to need one, delete that `.targets` file. `publish.ps1` fails if anything new lands next to `NerdLaunch.exe`.

## Website

`site` is the landing page for `https://nerdlaunch.nerdy-nest.com`: plain HTML and CSS with no build step. Like the app, it makes no requests to anyone else, so no scripts, analytics, web fonts or pictures from other sites; `site/.htaccess` has a content security policy that makes the browser refuse them.

Its header and footer are the ones Nerdy Nest's other tools share, written out by hand in `site/index.html` and `site/404.html` because the page has no scripts. When those tools change theirs, or the year changes, update both files. The light and dark switch is a checkbox that the stylesheet reads, so it is forgotten when the page is reloaded.

To preview it, open `site/index.html`, or run `python -m http.server -d site` and go to `http://localhost:8000`. Everything the page says must be true of the latest release. Its pictures in `site/img` are cropped from `docs/screenshots`, so update both together. `site/share.jpg`, the picture shown when the page is shared, is drawn by `scripts/site-share.py` in the same style as Nerdy Nest's other tools.

A push doesn't publish it. The "Copy the website to the host" workflow (`.github/workflows/site.yml`) does, started by hand on `main`; the comment at its top lists the settings it needs.

## Commits and pull requests

Small commits with plain messages: the history is part of what people review. Say in the pull request how you checked the change, and include a screenshot for anything visible.

## Releases

Pushing a `v*` tag (for example `v1.0.1`) runs `.github/workflows/release.yml`. It builds both architectures, makes the installers and zips, and publishes a release with SHA-256 checksums and build provenance attestations. Update `CHANGELOG.md` and the version in `Directory.Build.props` first.
