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
    public KeysPage()
    {
        // Shared with the sidebar, which refreshes it from status.json.
        ViewModel = App.Keys;
        InitializeComponent();

        InvalidFileInfoBar.Title = Strings.Get("ConfigInvalid_Title");
        // Stays open while nothing can be saved here.
        var cantWrite = App.Config.CantWriteFolder;
        SaveFailedInfoBar.IsClosable = !cantWrite;
        SaveFailedInfoBar.Title = Strings.Get(cantWrite ? "CantWrite_Title" : "SaveFailed_Title");
        SaveFailedInfoBar.Message = cantWrite ? Strings.Format("CantWrite_Message", App.Config.Folder) : Strings.Get("SaveFailed_Message");
    }

    internal KeysViewModel ViewModel { get; }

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

    // The agent writes status.json when it starts, which updates the window. Look
    // once more a little later, in case it couldn't write the file.
    private async void OnStartAgentClick(object sender, RoutedEventArgs e)
    {
        ConfigService.StartAgent();
        await Task.Delay(TimeSpan.FromSeconds(2));
        App.AgentWatcher.Check();
    }

    private async Task EditAsync(BindingCardViewModel? card)
    {
        var editor = new KeyEditorViewModel(card?.Binding, ViewModel.Bindings);
        var dialog = new KeyEditorDialog(editor);
        await DialogService.ShowBelowTitleBarAsync(dialog, XamlRoot);
        if (dialog.IsSaved)
        {
            ViewModel.Save(editor.ToBinding());
        }
    }

    private static BindingCardViewModel CardOf(object sender) =>
        (BindingCardViewModel)((FrameworkElement)sender).DataContext;
}
