using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Dialogs;
using NerdLaunch.Settings.Services;
using NerdLaunch.Settings.ViewModels;

namespace NerdLaunch.Settings.Pages;

public sealed partial class KeysPage : Page
{
    private readonly DispatcherQueueTimer _statusTimer;

    public KeysPage()
    {
        ViewModel = new KeysViewModel(App.Config);
        InitializeComponent();

        InvalidFileInfoBar.Title = Strings.Get("ConfigInvalid_Title");
        SaveFailedInfoBar.Title = Strings.Get("SaveFailed_Title");
        SaveFailedInfoBar.Message = Strings.Get("SaveFailed_Message");

        // status.json changes when the agent registers hotkeys or an action fails.
        _statusTimer = DispatcherQueue.CreateTimer();
        _statusTimer.Interval = TimeSpan.FromSeconds(2);
        _statusTimer.Tick += (_, _) => ViewModel.RefreshStatus();
    }

    internal KeysViewModel ViewModel { get; }

    private void OnLoaded(object sender, RoutedEventArgs e) => _statusTimer.Start();

    private void OnUnloaded(object sender, RoutedEventArgs e) => _statusTimer.Stop();

    private async void OnAddClick(object sender, RoutedEventArgs e) => await EditAsync(null);

    private async void OnCardClick(object sender, ItemClickEventArgs e)
    {
        if (ViewModel.CanEdit)
        {
            await EditAsync((BindingCardViewModel)e.ClickedItem);
        }
    }

    private async void OnEditClick(object sender, RoutedEventArgs e) => await EditAsync(CardOf(sender));

    private void OnDuplicateClick(object sender, RoutedEventArgs e) => ViewModel.Duplicate(CardOf(sender));

    private void OnMoveUpClick(object sender, RoutedEventArgs e) => ViewModel.Move(CardOf(sender), -1);

    private void OnMoveDownClick(object sender, RoutedEventArgs e) => ViewModel.Move(CardOf(sender), 1);

    private async void OnDeleteClick(object sender, RoutedEventArgs e)
    {
        var card = CardOf(sender);
        if (await DialogService.ConfirmAsync(XamlRoot, Strings.Format("Delete_Title", card.Name), Strings.Get("Delete_Message"), Strings.Get("Delete_Confirm")))
        {
            ViewModel.Delete(card);
        }
    }

    private void OnPauseClick(object sender, RoutedEventArgs e) =>
        ViewModel.SetPaused(((ToggleButton)sender).IsChecked == true);

    private void OnStartAgentClick(object sender, RoutedEventArgs e) => ConfigService.StartAgent();

    private async Task EditAsync(BindingCardViewModel? card)
    {
        var editor = new KeyEditorViewModel(card?.Binding, ViewModel.Bindings);
        var dialog = new KeyEditorDialog(editor);
        if (await DialogService.ShowAsync(dialog, XamlRoot) == ContentDialogResult.Primary)
        {
            ViewModel.Save(editor.ToBinding());
        }
    }

    private static BindingCardViewModel CardOf(object sender) =>
        (BindingCardViewModel)((FrameworkElement)sender).DataContext;
}
