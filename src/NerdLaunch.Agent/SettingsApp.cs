using NerdLaunch.Core;
using NerdLaunch.Windows;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Agent;

internal static class SettingsApp
{
    /// <summary>
    /// Starts the settings app, which sits in the App folder. If it is already
    /// open, it brings its own window forward.
    /// </summary>
    public static void Open()
    {
        var path = AppInfo.SettingsExePath;
        if (!File.Exists(path) || ShellLauncher.Open(path) != 0)
        {
            MessageBoxW(0, AgentStrings.SettingsAppMissing, AgentStrings.AppName, MB_OK | MB_ICONINFORMATION);
        }
    }
}
