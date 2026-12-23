using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using NerdLaunch.Settings.Services;
using NerdLaunch.Settings.ViewModels;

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

    /// <summary>
    /// The keys and the agent's state, shared by the Keys page and the status
    /// in the sidebar. Set when launched, before the window is made.
    /// </summary>
    internal static KeysViewModel Keys { get; private set; } = null!;

    /// <summary>Tells <see cref="Keys"/> when the agent starts, stops or changes. The window disposes it when it closes.</summary>
    internal static AgentWatcher AgentWatcher { get; private set; } = null!;

    protected override void OnLaunched(LaunchActivatedEventArgs args)
    {
        Keys = new KeysViewModel(Config);
        AgentWatcher = new AgentWatcher(DispatcherQueue.GetForCurrentThread());
        AgentWatcher.Changed += (_, _) => Keys.RefreshStatus();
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
