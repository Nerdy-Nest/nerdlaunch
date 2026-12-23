using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Pages;
using NerdLaunch.Settings.Services;
using NerdLaunch.Settings.ViewModels;
using Windows.Graphics;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Settings;

public sealed partial class MainWindow : Window
{
    private const int DefaultWidth = 1000;
    private const int DefaultHeight = 700;
    private const int MinimumWidth = 640;
    private const int MinimumHeight = 480;

    // Below this width the sidebar shows only icons, so the keys have room.
    private const double CompactBelowWidth = 820;
    private const double SidebarWidth = 192;
    private const double CompactSidebarWidth = 68;

    // Made here rather than cast from AppWindow.Presenter: under Native AOT that
    // cast fails, and the minimum size and remembered place silently stop working.
    private readonly OverlappedPresenter _presenter = OverlappedPresenter.Create();
    private bool? _isCompact;

    public MainWindow()
    {
        InitializeComponent();

        Title = Strings.Get("AppName");
        AppNameText.Text = Title;
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(DragRegion);
        // The window's buttons are drawn in the page's header row instead of Windows' own.
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Collapsed;
        AppWindow.SetPresenter(_presenter);
        Caption.Attach(this, _presenter);
        AppWindow.SetIcon(Path.Combine(AppContext.BaseDirectory, "Assets", "nerdlaunch.ico"));

        // AppWindow sizes are in physical pixels, so scale the effective-pixel sizes.
        var scale = GetDpiForWindow(WinRT.Interop.WindowNative.GetWindowHandle(this)) / 96.0;
        AppWindow.Resize(new SizeInt32((int)(DefaultWidth * scale), (int)(DefaultHeight * scale)));
        _presenter.PreferredMinimumWidth = (int)(MinimumWidth * scale);
        _presenter.PreferredMinimumHeight = (int)(MinimumHeight * scale);

        RestoreBounds(App.Config.Config.Settings.Window);
        ApplyTheme(App.Config.Config.Settings.Theme);
        AppWindow.Closing += OnClosing;

        Activated += OnActivated;

        NavList.SelectedItem = KeysItem;
    }

    internal KeysViewModel Keys { get; } = App.Keys;

    public void BringToFront()
    {
        if (_presenter.State == OverlappedPresenterState.Minimized)
        {
            _presenter.Restore();
        }

        Activate();
    }

    /// <summary>
    /// Light, dark or the Windows setting, for the content and the window frame.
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

    /// <summary>
    /// Checks on the agent when the window first opens, and on coming back to
    /// it, in case the watcher missed a change.
    /// </summary>
    private void OnActivated(object sender, WindowActivatedEventArgs args)
    {
        if (args.WindowActivationState != WindowActivationState.Deactivated)
        {
            App.AgentWatcher.Check();
        }
    }

    private void OnClosing(AppWindow sender, AppWindowClosingEventArgs args)
    {
        Activated -= OnActivated;
        App.AgentWatcher.Dispose();

        // Remember the normal size, not a minimised or maximised one.
        if (_presenter.State == OverlappedPresenterState.Restored)
        {
            var position = AppWindow.Position;
            var size = AppWindow.Size;
            App.Config.Update(
                config => config.Settings.Window = new WindowBounds { X = position.X, Y = position.Y, Width = size.Width, Height = size.Height },
                reloadAgent: false);
        }
    }

    private void OnNavigationSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        // Keep one page selected: clicking the selected page again doesn't clear it.
        if (NavList.SelectedItem is null)
        {
            NavList.SelectedItem = e.RemovedItems.FirstOrDefault() ?? KeysItem;
            return;
        }

        var isSettings = ReferenceEquals(NavList.SelectedItem, SettingsItem);
        PageTitle.Text = isSettings ? SettingsLabel.Text : KeysLabel.Text;

        var page = isSettings ? typeof(SettingsPage) : typeof(KeysPage);
        if (ContentFrame.CurrentSourcePageType != page)
        {
            ContentFrame.Navigate(page);
        }
    }

    /// <summary>
    /// A narrow window keeps only the icons in the sidebar; their names move to tooltips.
    /// </summary>
    private void OnRootSizeChanged(object sender, SizeChangedEventArgs e)
    {
        var compact = e.NewSize.Width < CompactBelowWidth;
        if (compact == _isCompact)
        {
            return;
        }

        _isCompact = compact;
        var labels = compact ? Visibility.Collapsed : Visibility.Visible;
        SidebarColumn.Width = new GridLength(compact ? CompactSidebarWidth : SidebarWidth);
        AppNameText.Visibility = labels;
        KeysLabel.Visibility = labels;
        SettingsLabel.Visibility = labels;
        StatusChipText.Visibility = labels;

        ToolTipService.SetToolTip(KeysItem, compact ? KeysLabel.Text : null);
        ToolTipService.SetToolTip(SettingsItem, compact ? SettingsLabel.Text : null);
    }
}
