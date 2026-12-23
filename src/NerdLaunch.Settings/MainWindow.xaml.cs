using Microsoft.UI;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Pages;
using NerdLaunch.Settings.Services;
using NerdLaunch.Settings.ViewModels;
using Windows.Graphics;
using Windows.UI;
using Windows.UI.ViewManagement;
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
    private const double SidebarWidth = 208;
    private const double CompactSidebarWidth = 64;

    private readonly DispatcherQueueTimer _statusTimer;
    private bool? _isCompact;

    public MainWindow()
    {
        InitializeComponent();

        Title = Strings.Get("AppName");
        AppNameText.Text = Title;
        ExtendsContentIntoTitleBar = true;
        SetTitleBar(DragRegion);
        AppWindow.TitleBar.PreferredHeightOption = TitleBarHeightOption.Tall;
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
        Root.ActualThemeChanged += (_, _) => UpdateCaptionButtons();
        AppWindow.Closing += OnClosing;

        // status.json changes when the agent registers hotkeys or an action
        // fails, and the sidebar shows whether the agent is running on every page.
        _statusTimer = DispatcherQueue.CreateTimer();
        _statusTimer.Interval = TimeSpan.FromSeconds(2);
        _statusTimer.Tick += (_, _) => Keys.RefreshStatus();
        _statusTimer.Start();

        NavList.SelectedItem = KeysItem;
    }

    internal KeysViewModel Keys { get; } = App.Keys;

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
        UpdateCaptionButtons();
    }

    /// <summary>
    /// With the content drawn under the title bar, the minimise, maximise and
    /// close buttons keep light-on-dark glyphs whatever the theme, so give them
    /// the theme's own text and hover colours. High contrast keeps the system's.
    /// </summary>
    private void UpdateCaptionButtons()
    {
        var titleBar = AppWindow.TitleBar;
        titleBar.ButtonBackgroundColor = Colors.Transparent;
        titleBar.ButtonInactiveBackgroundColor = Colors.Transparent;

        if (new AccessibilitySettings().HighContrast)
        {
            titleBar.ButtonForegroundColor = null;
            titleBar.ButtonHoverForegroundColor = null;
            titleBar.ButtonHoverBackgroundColor = null;
            titleBar.ButtonPressedForegroundColor = null;
            titleBar.ButtonPressedBackgroundColor = null;
            titleBar.ButtonInactiveForegroundColor = null;
            return;
        }

        // Fluent's TextFillColorPrimary, SubtleFillColorSecondary/Tertiary and
        // TextFillColorDisabled for the window's light or dark theme.
        var dark = Root.ActualTheme == ElementTheme.Dark;
        var text = dark ? Colors.White : Color.FromArgb(0xE4, 0, 0, 0);
        titleBar.ButtonForegroundColor = text;
        titleBar.ButtonHoverForegroundColor = text;
        titleBar.ButtonPressedForegroundColor = text;
        titleBar.ButtonHoverBackgroundColor = dark ? Color.FromArgb(0x0F, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x09, 0, 0, 0);
        titleBar.ButtonPressedBackgroundColor = dark ? Color.FromArgb(0x0A, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x06, 0, 0, 0);
        titleBar.ButtonInactiveForegroundColor = dark ? Color.FromArgb(0x5D, 0xFF, 0xFF, 0xFF) : Color.FromArgb(0x5C, 0, 0, 0);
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
        _statusTimer.Stop();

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
