using Microsoft.UI.Windowing;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.Windows.ApplicationModel.Resources;
using NerdLaunch.Settings.Pages;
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

        Title = new ResourceLoader().GetString("AppName");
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

    private void OnNavigationSelectionChanged(NavigationView sender, NavigationViewSelectionChangedEventArgs args)
    {
        var page = args.IsSettingsSelected ? typeof(SettingsPage) : typeof(KeysPage);
        if (ContentFrame.CurrentSourcePageType != page)
        {
            ContentFrame.Navigate(page);
        }
    }
}
