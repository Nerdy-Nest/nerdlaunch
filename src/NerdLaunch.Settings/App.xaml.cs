using Microsoft.UI.Xaml;
using NerdLaunch.Settings.Services;

namespace NerdLaunch.Settings;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();
    }

    /// <summary>The one window. Null until launched.</summary>
    public static MainWindow? Window { get; private set; }

    internal static ConfigService Config { get; } = new();

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Window = new MainWindow();
        Window.Activate();
    }

    /// <summary>
    /// Shows the window again when a second copy of the app is started.
    /// Safe to call from any thread.
    /// </summary>
    public static void BringToFront()
    {
        var window = Window;
        window?.DispatcherQueue.TryEnqueue(window.BringToFront);
    }
}
