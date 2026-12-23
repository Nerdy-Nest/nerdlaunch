using System.Globalization;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using NerdLaunch.Settings.Services;
using NerdLaunch.Settings.ViewModels;
using Windows.System;

namespace NerdLaunch.Settings.Dialogs;

/// <summary>
/// Add key / Edit key. Shortcut, action, name, more options and Test; Save
/// is enabled once the shortcut is set and the action is valid.
/// </summary>
internal sealed partial class KeyEditorDialog : ContentDialog
{
    // The action choice, in ActionType order.
    private readonly RadioButton[] _types;

    public KeyEditorDialog(KeyEditorViewModel viewModel)
    {
        ViewModel = viewModel;
        InitializeComponent();
        _types = [TypeApp, TypeFile, TypeUrl, TypeCommand];

        SaveButton.Content = Strings.Get("Editor_Save");
        CancelButton.Content = Strings.Get("Cancel");
    }

    public KeyEditorViewModel ViewModel { get; }

    /// <summary>True once the dialog has closed with Save rather than Cancel or Escape.</summary>
    public bool IsSaved { get; private set; }

    // Enter saves from any field, as it does in dialogs with built-in buttons.
    // Not while the shortcut box is listening, nor for an Enter still held down
    // from opening the dialog. A focused button handles Enter itself.
    private void OnKeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key == VirtualKey.Enter && !e.KeyStatus.WasKeyDown && !Recorder.IsListening && ViewModel.CanSave)
        {
            e.Handled = true;
            Save();
        }
    }

    private void OnSaveClick(object sender, RoutedEventArgs e) => Save();

    private void OnCancelClick(object sender, RoutedEventArgs e) => Hide();

    private void Save()
    {
        IsSaved = true;
        Hide();
    }

    private void OnClosing(ContentDialog sender, ContentDialogClosingEventArgs args) => Recorder.StopListening();

    private void OnClearShortcutClick(object sender, RoutedEventArgs e)
    {
        ViewModel.ClearShortcut();
        Recorder.Focus(FocusState.Programmatic);
    }

    private void OnUseSuggestionClick(object sender, RoutedEventArgs e) => ViewModel.UseSuggestion();

    private void OnTypeChecked(object sender, RoutedEventArgs e) => ViewModel.TypeIndex = TagOf(sender);

    // Tab goes to the chosen action type, not always the first one.
    private void OnTypesGettingFocus(UIElement sender, GettingFocusEventArgs e)
    {
        if (e.InputDevice == FocusInputDeviceKind.Keyboard && !_types.Contains(e.OldFocusedElement))
        {
            e.TrySetNewFocusedElement(_types[ViewModel.TypeIndex]);
        }
    }

    private void OnTypesPreviewKeyDown(object sender, KeyRoutedEventArgs e)
    {
        var step = e.Key switch
        {
            VirtualKey.Left or VirtualKey.Up => -1,
            VirtualKey.Right or VirtualKey.Down => 1,
            _ => 0,
        };

        if (step != 0)
        {
            var next = _types[(ViewModel.TypeIndex + step + _types.Length) % _types.Length];
            next.IsChecked = true;
            next.Focus(FocusState.Keyboard);
            e.Handled = true;
        }
    }

    private void OnIfRunningChecked(object sender, RoutedEventArgs e) => ViewModel.IfRunningIndex = TagOf(sender);

    // When More options opens and grows, scroll so its options can be seen.
    private void OnMoreOptionsSizeChanged(object sender, SizeChangedEventArgs e)
    {
        // Not when it is first drawn, already open.
        if (MoreOptions.IsExpanded && e.PreviousSize.Height > 0 && e.NewSize.Height > e.PreviousSize.Height)
        {
            MoreOptions.StartBringIntoView();
        }
    }

    private void OnTestClick(object sender, RoutedEventArgs e) => ViewModel.Test();

    private async void OnBrowseAppClick(object sender, RoutedEventArgs e)
    {
        if (await Pickers.PickFileAsync(".exe", ".lnk") is { } path)
        {
            ViewModel.UseAppFile(path);
        }
    }

    private void OnAppPathLostFocus(object sender, RoutedEventArgs e) => ViewModel.UpdateAppIcon();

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

    private void OnInstalledAppsClick(object sender, RoutedEventArgs e) => AppsFlyout.ShowAt(AppTile);

    private async void OnInstalledAppsOpening(object sender, object e) => await ViewModel.LoadAppsAsync();

    private void OnInstalledAppClick(object sender, ItemClickEventArgs e)
    {
        ViewModel.UseInstalledApp((InstalledAppItem)e.ClickedItem);
        AppsFlyout.Hide();
    }

    private static int TagOf(object sender) =>
        int.Parse((string)((FrameworkElement)sender).Tag, CultureInfo.InvariantCulture);
}
