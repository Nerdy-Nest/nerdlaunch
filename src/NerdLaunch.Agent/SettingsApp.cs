using NerdLaunch.Windows;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Agent;

internal static class SettingsApp
{
    private const string ExeName = "NerdLaunch.Settings.exe";

    /// <summary>
    /// Starts the settings app, which sits next to the agent. If it is already
    /// open, it brings its own window forward.
    /// </summary>
    public static void Open()
    {
        var path = Path.Combine(AppContext.BaseDirectory, ExeName);
        if (!File.Exists(path) || ShellLauncher.Open(path) != 0)
        {
            MessageBoxW(0, AgentStrings.SettingsAppMissing, AgentStrings.AppName, MB_OK | MB_ICONINFORMATION);
        }
    }
}
