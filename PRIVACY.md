# Privacy

NerdLaunch makes no network connections. It has no telemetry, analytics, crash reporting, ads, accounts or update checks, and it contains no networking code. Every build checks this ([scripts/check-no-network.ps1](scripts/check-no-network.ps1)).

## What it sees

Only the key combinations you set up. NerdLaunch uses Windows' `RegisterHotKey`, so Windows tells it when one of your combinations is pressed and nothing else. It has no keyboard hook and never sees other typing. It doesn't read your clipboard or screen.

## What it stores

Everything stays in your Windows user profile, or for a portable copy, in its own folder (below):

| What | Where |
| --- | --- |
| Your keys and settings | `%APPDATA%\NerdyNest\NerdLaunch\config.json`, plus `config.json.bak` (the previous version) |
| Which keys are working, and the last error for each | `%APPDATA%\NerdyNest\NerdLaunch\status.json`, written by the tray agent for the settings window |
| A settings file that couldn't be read, kept rather than overwritten | `%APPDATA%\NerdyNest\NerdLaunch\config.json.invalid-<date>` |
| A troubleshooting log, only if you turn on "Write a troubleshooting log" | `%APPDATA%\NerdyNest\NerdLaunch\troubleshooting.log` |
| "Start with Windows", only if you turn it on | The `NerdLaunch` value under `HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Run` |

A portable copy (from the portable zip, which has a `portable.txt` file) keeps all of these files in a `Data` folder next to `NerdLaunch.exe` instead, and never reads or writes the `%APPDATA%` folder. The one thing it can store outside its own folder is the "Start with Windows" value, which holds the folder's location, and only if you turn that on.

It stores only what you type into the app: shortcuts, names, and what each key opens. Nothing about you, your PC or your other apps.

There is no log file unless you turn one on. The troubleshooting log (off by default) records only the time, what kind of thing went wrong and its error code: an action that failed (as app, file, website or command), a key combination that couldn't be registered (not which one), a settings file that couldn't be used, or the type of an internal error. It never records paths, arguments, web addresses or names, and it starts over before it reaches 1 MB. It stays on your PC like everything else; turning the setting off stops it, and you can delete the file at any time.

## Links

The settings window has links (Custom Drive, the source code on GitHub). They open in your web browser only when you click them; NerdLaunch itself doesn't connect.

## Removing it

Uninstalling removes the app and the "Start with Windows" value, and asks whether to delete the settings folder too. You can also delete `%APPDATA%\NerdyNest\NerdLaunch` yourself at any time.

To remove a portable copy, turn off "Start with Windows" if you turned it on, quit NerdLaunch, and delete its folder.
