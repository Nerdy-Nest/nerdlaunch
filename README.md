# NerdLaunch

Turn any keyboard or macropad into a launcher. Press a key combination and NerdLaunch opens the app, file, folder, website or command you picked.

![The Keys page, with five keys set up](docs/screenshots/keys.png)

**NerdLaunch never connects to the internet.** Your keys and settings stay on this PC. It doesn't see your typing either: Windows only tells it about the key combinations you set up. See [PRIVACY.md](PRIVACY.md).

## Install

1. Download the installer from [Releases](https://github.com/Nerdy-Nest/nerdlaunch/releases): `Setup-x64` for most PCs, `Setup-arm64` for Windows on Arm.
2. Run it, keep the suggested folder or pick another, and choose **Install**, then **Finish**. It installs just for you, so it never asks for administrator rights; a folder that needs them, such as `C:\Program Files`, can't be used. Later versions update NerdLaunch where it is, without asking again.
3. NerdLaunch starts in the notification area (by the clock). Click its icon to open the settings.

Needs Windows 10 (22H2) or Windows 11.

**"Windows protected your PC"**: the installers aren't code-signed yet, so SmartScreen may warn you. Choose **More info**, then **Run anyway**. To check your download is exactly the one the release built, compare its checksum with the one in the release notes:

```powershell
Get-FileHash .\NerdLaunch-1.1.0-Setup-x64.exe -Algorithm SHA256
```

Prefer not to install? Extract the whole **portable** zip to any folder you can change files in and start `NerdLaunch.exe`. It keeps your keys and settings in a `Data` folder next to it, so you can move the folder or carry it on a USB stick. To update it, quit NerdLaunch and extract the new zip over the old one; `Data` stays. To remove it, turn off **Start with Windows** if you used it, quit, and delete the folder.

## Set up a key

1. Open NerdLaunch and choose **Add key**.
2. Press the key on your macropad (or any key combination on your keyboard).
3. Choose what it opens: an app, a file or folder, a website, or a command.
4. Save. The key works straight away, with the window closed.

![Editing a key](docs/screenshots/edit-key.png)

Turn on **Start with Windows** in Settings so your keys work after you restart.

### With a Nerdy Nest macropad and Custom Drive

[Custom Drive](https://custom-drive.nerdy-nest.com) is the web driver for the Nerdy Nest boards that don't come with a web driver of their own. The browser can't open apps, so the two work together:

1. In Custom Drive, set a macropad key to a spare key such as **F13** to **F24**, or **Ctrl+Alt+F13** and up. Nothing else on your PC uses these.
2. In NerdLaunch, add a key and press that macropad key. NerdLaunch suggests the next free one if you haven't set it up yet.

NerdLaunch never talks to the macropad itself, so it works with any keyboard, macropad or tool that can send a key combination, including boards that have their own driver software.

## Good to know

- **Pause all** (in the window or the tray menu) stops every key until you resume.
- If another app already uses a combination, the key shows "In use by another app"; your other keys keep working.
- **Import keys** shows everything a shared file would run, in full, before anything is saved, and imported keys arrive turned off.
- Run as administrator always asks through the normal Windows prompt. NerdLaunch itself never runs as administrator.
- Your keys are in one readable file, `%APPDATA%\NerdyNest\NerdLaunch\config.json` (in a portable copy, `Data\config.json` next to `NerdLaunch.exe`). Settings has **Export keys** for backups.
- An installed and a portable copy, or two portable ones, keep separate keys and don't affect each other's settings. If both run and use the same combination, the one that started first gets it and the other shows "In use by another app". Only one of them can start with Windows: the last one you turned it on in.
- There is no log file unless you turn on **Write a troubleshooting log** in Settings. It goes in the same folder as `troubleshooting.log`, holds only the kind of action and the error code (never paths, arguments, web addresses or names), and stays under 1 MB.

![Settings](docs/screenshots/settings.png)

## Uninstall

Use **Settings > Apps > Installed apps > NerdLaunch > Uninstall**. It removes the app and its "Start with Windows" entry, and asks before deleting your keys and settings.

## Build from source

You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0), and Visual Studio's "Desktop development with C++" workload (both programs are compiled with Native AOT).

```powershell
git clone https://github.com/Nerdy-Nest/nerdlaunch
cd nerdlaunch
./scripts/publish.ps1
```

The app is then in `artifacts/publish/win-x64`; start `NerdLaunch.exe` there. `scripts/package.ps1` makes the installer and zip (needs [Inno Setup](https://jrsoftware.org/isinfo.php)). See [CONTRIBUTING.md](CONTRIBUTING.md) for how the code is laid out and the rules it follows.

## How it's built

Two small programs, so only a few MB stay in memory:

- **`NerdLaunch.exe`**, the tray agent: always running, plain Win32 compiled with Native AOT, under 3 MB on disk and about 4 MB of memory. It registers your keys with `RegisterHotKey` and opens things with `ShellExecuteEx`, the same way Explorer does.
- **`NerdLaunch.Settings.exe`**, the window: WinUI 3, also compiled with Native AOT, runs only while it's open. It is in the `App` folder next to `NerdLaunch.exe`, with the WinUI files it needs.

The installer is about 17 MB and the installed app about 64 MB, most of it WinUI itself. Because both programs are Native AOT, the install folder has no separate .NET runtime and none of .NET's networking libraries.

The agent uses no packages. The settings app and tests use these:

| Package | Used by | Why |
| --- | --- | --- |
| Microsoft.WindowsAppSDK.WinUI | Settings app | WinUI 3: Fluent controls, Mica and theme support. Only the WinUI component is referenced, not the full Windows App SDK metapackage, which also pulls in AI, ML, Search and Widgets. |
| CommunityToolkit.Mvvm | Settings app | Generates the property-changed and command boilerplate for view models. The built-in alternative is writing INotifyPropertyChanged by hand for every property. Microsoft-maintained, MIT, no dependencies on .NET 8+. |
| xunit.v3 | Tests only | Unit tests for Core. Not shipped. It depends on the test platform's telemetry extension; set `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` (CI does) to turn that off. |

Every build runs a check that fails if any networking code or package appears, and if a networking library or WebView2 file ends up in the install folder ([scripts/check-no-network.ps1](scripts/check-no-network.ps1)). The WinUI package brings WebView2 along so that apps can show web pages; NerdLaunch never does, and leaves those files out.

## Security

Found a security problem? Please report it privately; see [SECURITY.md](SECURITY.md).

## Licence

MIT. See [LICENSE](LICENSE).
