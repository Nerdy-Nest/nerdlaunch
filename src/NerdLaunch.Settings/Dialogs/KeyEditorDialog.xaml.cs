using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NerdLaunch.Settings.Services;
using NerdLaunch.Settings.ViewModels;

namespace NerdLaunch.Settings.Dialogs;

/// <summary>
/// Add key / Edit key. Shortcut, action, name, more options and Test; Save
/// is enabled once the shortcut is set and the action is valid.
/// </summary>
internal sealed partial class KeyEditorDialog : ContentDialog
{
    public KeyEditorDialog(KeyEditorViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();

        PrimaryButtonText = Strings.Get("Editor_Save");
        CloseButtonText = Strings.Get("Cancel");
    }

    public KeyEditorViewModel ViewModel { get; }

    private void OnClosing(ContentDialog sender, ContentDialogClosingEventArgs args) => Recorder.StopListening();

    private void OnClearShortcutClick(object sender, RoutedEventArgs e)
    {
        ViewModel.ClearShortcut();
        Recorder.Focus(FocusState.Programmatic);
    }

    private void OnUseSuggestionClick(object sender, RoutedEventArgs e) => ViewModel.UseSuggestion();

    private void OnTypeChecked(object sender, RoutedEventArgs e) => ViewModel.TypeIndex = TagOf(sender);

    private void OnIfRunningChecked(object sender, RoutedEventArgs e) => ViewModel.IfRunningIndex = TagOf(sender);

    // When More options opens and grows, scroll so its options can be seen.
    private void OnMoreOptionsSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (MoreOptions.IsExpanded && e.NewSize.Height > e.PreviousSize.Height)
        {
            MoreOptions.StartBringIntoView();
        }
    }

    private void OnTestClick(object sender, RoutedEventArgs e) => ViewModel.Test();

    private async void OnBrowseAppClick(object sender, RoutedEventArgs e)
    {
        if (await Pickers.PickFileAsync(".exe", ".lnk") is { } path)
        {
            ViewModel.Target = path;
        }
    }

    private async void OnBrowseProgramClick(object sender, RoutedEventArgs e)
    {
        if (await Pickers.PickFileAsync(".exe", ".bat", ".cmd", ".ps1") is { } path)
        {
            ViewModel.Target = path;
        }
    }

    private async void OnChooseFileClick(object sender, RoutedEventArgs e)
    {
        if (await Pickers.PickFileAsync() is { } path)
        {
            ViewModel.Target = path;
        }
    }

    private async void OnChooseFolderClick(object sender, RoutedEventArgs e)
    {
        if (await Pickers.PickFolderAsync() is { } path)
        {
            ViewModel.Target = path;
        }
    }

    // The app tile opens the same installed apps list as the Installed apps button.
    private void OnAppTileClick(object sender, RoutedEventArgs e) => AppsFlyout.ShowAt(AppTile);

    private async void OnInstalledAppsOpening(object sender, object e) => await ViewModel.LoadAppsAsync();

    private void OnInstalledAppClick(object sender, ItemClickEventArgs e)
    {
        ViewModel.UseInstalledApp((InstalledAppItem)e.ClickedItem);
        AppsFlyout.Hide();
    }

    private static int TagOf(object sender) =>
        int.Parse((string)((FrameworkElement)sender).Tag, CultureInfo.InvariantCulture);
}
