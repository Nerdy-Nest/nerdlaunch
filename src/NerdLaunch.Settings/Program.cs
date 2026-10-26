using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.Windows.AppLifecycle;
using Microsoft.Windows.ApplicationModel.Resources;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Settings;

/// <summary>
/// Replaces the generated Main so that only one copy of the settings app runs.
/// A second start hands over to the first one, which brings its window forward.
/// </summary>
public static class Program
{
    private const string InstanceKey = "main";

    private static App? s_app;

    [STAThread]
    private static int Main()
    {
        WinRT.ComWrappersSupport.InitializeComWrappers();

        if (Environment.IsPrivilegedProcess)
        {
            var strings = new ResourceLoader();
            MessageBoxW(0, strings.GetString("RunningElevated"), strings.GetString("AppName"), MB_OK | MB_ICONINFORMATION);
            return 1;
        }

        var mainInstance = AppInstance.FindOrRegisterForKey(InstanceKey);
        if (!mainInstance.IsCurrent)
        {
            // Let the running copy take the foreground, then hand over and exit.
            AllowSetForegroundWindow(mainInstance.ProcessId);
            var activation = AppInstance.GetCurrent().GetActivatedEventArgs();
            Task.Run(() => mainInstance.RedirectActivationToAsync(activation).AsTask()).Wait();
            return 0;
        }

        mainInstance.Activated += (_, _) => s_app?.BringToFront();

        Application.Start(_ =>
        {
            SynchronizationContext.SetSynchronizationContext(
                new DispatcherQueueSynchronizationContext(DispatcherQueue.GetForCurrentThread()));
            s_app = new App();
        });

        return 0;
    }
}
