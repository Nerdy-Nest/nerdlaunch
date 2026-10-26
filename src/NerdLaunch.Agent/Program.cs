using NerdLaunch.Windows;
using static NerdLaunch.Windows.Interop.Ole32;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Agent;

internal static class Program
{
    private const string MutexName = @"Local\NerdyNest.NerdLaunch.Agent";

    [STAThread]
    private static int Main()
    {
        if (Environment.IsPrivilegedProcess)
        {
            MessageBoxW(0, AgentStrings.RunningElevated, AgentStrings.AppName, MB_OK | MB_ICONINFORMATION);
            return 1;
        }

        // ShellExecuteEx and shell shortcuts need COM on this thread. "Already
        // initialised" (from [STAThread]) is fine, so the result isn't checked.
        _ = CoInitializeEx(0, COINIT_APARTMENTTHREADED | COINIT_DISABLE_OLE1DDE);

        using var instance = SingleInstance.TryAcquire(MutexName);
        if (instance is null)
        {
            // Already running: starting the agent again only opens the settings app.
            SettingsApp.Open();
            return 0;
        }

        using var tray = new TrayWindow();
        return TrayWindow.RunMessageLoop();
    }
}
