using Microsoft.UI.Xaml;

namespace NerdLaunch.Settings;

public partial class App : Application
{
    private MainWindow? _window;

    public App()
    {
        InitializeComponent();
    }

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        _window = new MainWindow();
        _window.Activate();
    }

    /// <summary>
    /// Shows the window again when a second copy of the app is started.
    /// Safe to call from any thread.
    /// </summary>
    public void BringToFront()
    {
        var window = _window;
        window?.DispatcherQueue.TryEnqueue(window.BringToFront);
    }
}
