# NerdLaunch

Turn any keyboard or macropad into a launcher: press a key combination and NerdLaunch opens the app, file, folder, website or command you picked.

NerdLaunch never connects to the internet. Your keys and settings stay on this PC.

> Work in progress. See [docs/BRIEF.md](docs/BRIEF.md) for the plan.

## Packages

| Package | Used by | Why |
| --- | --- | --- |
| Microsoft.WindowsAppSDK.WinUI | Settings app | WinUI 3: Fluent controls, Mica and theme support. Only the WinUI component is referenced, not the full Windows App SDK metapackage, which also pulls in AI, ML, Search and Widgets. |
| CommunityToolkit.Mvvm | Settings app | Generates the property-changed and command boilerplate for view models. The built-in alternative is writing INotifyPropertyChanged by hand for every property. Microsoft-maintained, MIT, no dependencies on .NET 8+. |
| xunit.v3 | Tests only | Unit tests for Core. Not shipped. It depends on the test platform's telemetry extension; set `TESTINGPLATFORM_TELEMETRY_OPTOUT=1` (CI does) to turn that off. |

The agent (`NerdLaunch.exe`) uses no packages.

## Licence

MIT. See [LICENSE](LICENSE).
