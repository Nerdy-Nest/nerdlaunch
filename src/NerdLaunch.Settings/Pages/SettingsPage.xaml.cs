using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Dialogs;
using NerdLaunch.Settings.Services;
using NerdLaunch.Settings.ViewModels;

namespace NerdLaunch.Settings.Pages;

public sealed partial class SettingsPage : Page
{
    private const string ExportExtension = ".json";

    public SettingsPage()
    {
        ViewModel = new SettingsViewModel(App.Config);
        InitializeComponent();
    }

    internal SettingsViewModel ViewModel { get; }

    private async void OnExportClick(object sender, RoutedEventArgs e)
    {
        var path = await Pickers.PickSaveFileAsync(Strings.Get("Export_FileName"), Strings.Get("Export_FileType"), ExportExtension);
        if (path is not null)
        {
            await File.WriteAllTextAsync(path, BindingsExchange.Export(ViewModel.Bindings));
        }
    }

    /// <summary>
    /// Reads the file, rejects it if it isn't valid, then shows every binding
    /// for review. Nothing is saved unless the user chooses Import.
    /// </summary>
    private async void OnImportClick(object sender, RoutedEventArgs e)
    {
        var path = await Pickers.PickFileAsync(ExportExtension);
        if (path is null)
        {
            return;
        }

        ImportResult result;
        try
        {
            using var stream = File.OpenRead(path);
            result = BindingsExchange.Import(stream, ViewModel.Bindings.Select(b => b.Id));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            await DialogService.ShowMessageAsync(XamlRoot, Strings.Get("Import_ErrorTitle"), Strings.Get("Import_ReadFailed"));
            return;
        }

        if (result.Error is { } error)
        {
            var message = error == ImportError.InvalidBindings
                ? Strings.Format("Import_InvalidBindings", Strings.Describe(result.Problems![0].Kind))
                : Strings.Get($"Import_{error}");
            await DialogService.ShowMessageAsync(XamlRoot, Strings.Get("Import_ErrorTitle"), message);
            return;
        }

        var review = new ImportReviewDialog(result.Bindings);
        if (await DialogService.ShowBelowTitleBarAsync(review, XamlRoot) == ContentDialogResult.Primary)
        {
            App.Config.Update(config => config.Bindings.AddRange(review.ChosenBindings));
        }
    }

    private void OnOpenFolderClick(object sender, RoutedEventArgs e) => ViewModel.OpenSettingsFolder();
}
