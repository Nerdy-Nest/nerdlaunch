# Changelog

## Unreleased

- The portable zip is now truly portable: your keys and settings are kept in a `Data` folder next to `NerdLaunch.exe`, and nothing is read from or written to your Windows user profile. It says so if its folder can't be written to. If you used the 1.0.0 zip, your keys are still in `%APPDATA%\NerdyNest\NerdLaunch`: extract this zip to a new folder and copy `config.json` from there into its `Data` folder before you start it, or use **Export keys** in the old copy and **Import keys** in the new one.
- You can choose where NerdLaunch is installed. The suggested folder is the same as before, it still never asks for administrator rights, and updates stay in the folder you chose. A folder you can't write to, or that has other files in it, is refused with the reason.
- A tidy install folder: just `NerdLaunch.exe`, the licence and the uninstaller, with everything else in an `App` folder. It has about 45 files instead of 460. If you pinned the settings window to the taskbar, pin it again after updating.
- WinUI's language files are installed in English only, like the rest of NerdLaunch. On a Windows in another language, some texts that come from WinUI itself are now in English; others can still be in your language.
- A shorter installer: choose Install, then Finish. The licence page is gone; the licence is installed with the app as `LICENSE.txt`.
- **Start with Windows** shows as on only when it starts the copy you're looking at.
- A cleaner, calmer settings window: a fixed sidebar with NerdLaunch's status at the bottom, the page title in the title bar, a summary of your keys at a glance, roomier key cards, and settings grouped into cards. The key editor is wider, and shows an app from the Start menu by its icon and name instead of its id. The minimise, maximise and close buttons are now easy to see in the light theme.
- A more polished settings window: the page is a rounded panel floating on the window's backdrop, the page title has room around it and is never cut off, and the minimise, maximise and close buttons are rounded buttons in the same row, with Windows' snap layouts still there. Spacing, corners and icon sizes now match on every page and dialog, long warnings wrap instead of being cut off, and the dialogs open below the title bar.
- A simpler Add/Edit key dialog that fits without scrolling at the window's normal size. The app is one tile, whose **Change** menu offers your installed apps or a file; an app chosen as a file shows its path below, to check or edit. Arguments moved into **More options**, which opens by itself when a key already uses any of them. The kinds of action are one segmented choice, and Test, Save and Cancel sit in a calmer footer.
- The settings window shows changes straight away (keys paused from the tray, a shortcut being recorded, NerdLaunch stopping or starting) instead of up to 2 seconds later, and does nothing in the background while it's idle.
- The settings window's minimum size (640 × 480) and its remembered size and place work again. They had stopped working in the Native AOT build.
- A much smaller download and install: the installer goes from about 45 MB to 17 MB and the installed app from about 170 MB to 64 MB. The settings window is now compiled with Native AOT like the tray agent, so the install folder no longer carries a copy of the .NET runtime (which included its networking libraries, unused), and WebView2, which NerdLaunch never uses, is left out. The window also opens faster and uses less memory. Building now fails if a networking library or WebView2 file ends up in the install folder.
- F16 and F17 can be recorded in the key editor, alone or with modifiers. Pressing them did nothing before, though a key already set to one worked.
- New setting: **Write a troubleshooting log** (off by default). It writes `troubleshooting.log` in the settings folder with only action types and error codes, never paths, arguments, web addresses or names, and stays under 1 MB.
- A slow launch (a UAC prompt, a network folder that doesn't answer) no longer holds up the other keys or the tray menu. Pressing a key again while its action is still starting does nothing, instead of opening it again later.
- If the settings file is locked for a moment when NerdLaunch reloads it, the keys keep working instead of all being turned off.
- A broken settings file that can't be moved aside no longer stops NerdLaunch; it is left untouched and read-only until it can be.
- An unexpected error while handling one message no longer closes the tray agent.
- Pausing or resuming from the tray now shows in an open settings window.
- Closing the settings window no longer makes Windows record a crash. That came with the new window buttons above and was never in a release.

## 1.0.0 (2026-10-27)

The first release.

- Press a key combination to open an app (including Store apps and Start menu shortcuts), a file or folder, a website, or a command.
- Record a shortcut by pressing the key on your macropad. NerdLaunch suggests a free one (F13 to F24, then Ctrl+Alt+F13 to F24) and warns about combinations Windows or typing already use.
- "If already open: switch to it" brings an open app forward instead of starting another copy.
- Run as administrator through the normal Windows prompt, and run commands with their window hidden.
- Pause all keys from the window or the tray.
- Quiet notifications when a key can't open its target, and warnings on the key itself.
- Start with Windows (off by default).
- Export and import keys. Imported keys are shown in full and arrive turned off.
- Light, dark and system theme; follows your accent colour.
- No network connections, no telemetry, no keyboard hooks.
- Per-user installer for x64 and Arm64 that never asks for admin rights, plus portable zips.
