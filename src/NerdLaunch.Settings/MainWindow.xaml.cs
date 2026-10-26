using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Pages;
using NerdLaunch.Settings.Services;
using Windows.Graphics;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Settings;

public sealed partial class MainWindow : Window
{
    private const int DefaultWidth = 960;
    private const int DefaultHeight = 640;
    private const int MinimumWidth = 640;
    private const int MinimumHeight = 480;

    public MainWindow()
    {
        InitializeComponent();

        Title = Strings.Get("AppName");
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(AppTitleBar);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "nerdlaunch.ico"));

        // AppWindow sizes are in physical pixels, so scale the effective-pixel sizes.
        var scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        AppWindow.Resize(new SizeInt32((int)(DefaultWidth * scale), (int)(DefaultHeight * scale)));
        if (AppWindow.Presenter is OverlappedPresenter presenter)
        {
            presenter.PreferredMinimumWidth = (int)(MinimumWidth * scale);
            presenter.PreferredMinimumHeight = (int)(MinimumHeight * scale);
        }

        RestoreBounds(App.Config.Config.Settings.Window);
        ApplyTheme(App.Config.Config.Settings.Theme);
        AppWindow.Closing += OnClosing;

        NavView.SelectedItem = KeysItem;
    }

    public void BringToFront()
    {
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Minimized } presenter)
        {
            presenter.Restore();
        }

        Activate();
    }

    /// <summary>
    /// Light, dark or the Windows setting, for the content and the title bar buttons.
    /// </summary>
    public void ApplyTheme(AppTheme theme)
    {
        if (Content is FrameworkElement root)
        {
            root.RequestedTheme = theme switch
            {
                AppTheme.Light => ElementTheme.Light,
                AppTheme.Dark => ElementTheme.Dark,
                _ => ElementTheme.Default,
            };
        }

        AppWindow.TitleBar.PreferredTheme = theme switch
        {
            AppTheme.Light => TitleBarTheme.Light,
            AppTheme.Dark => TitleBarTheme.Dark,
            _ => TitleBarTheme.UseDefaultAppMode,
        };
    }

    /// <summary>
    /// Puts the window where it was last time, if that is still on a screen.
    /// </summary>
    private void RestoreBounds(WindowBounds? bounds)
    {
        if (bounds is null || bounds.Width <= 0 || bounds.Height <= 0)
        {
            return;
        }

        var rect = new RectInt32(bounds.X, bounds.Y, bounds.Width, bounds.Height);
        if (DisplayArea.GetFromRect(rect, DisplayAreaFallback.None) is not null)
        {
            AppWindow.MoveAndResize(rect);
        }
    }

    private void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        // Remember the normal size, not a minimised or maximised one.
        if (AppWindow.Presenter is OverlappedPresenter { State: OverlappedPresenterState.Restored })
        {
            var position = AppWindow.Position;
            var size = AppWindow.Size;
            App.Config.Update(
                config => config.Settings.Window = new WindowBounds { X = position.X, Y = position.Y, Width = size.Width, Height = size.Height },
                reloadAgent: false);
        }
    }

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        var page = args.IsSettingsSelected ? typeof(SettingsPage) : typeof(KeysPage);
        if (ContentFrame.CurrentSourcePageType != page)
        {
            ContentFrame.Navigate(page);
        }
    }
}
