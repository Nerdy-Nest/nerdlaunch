using Microsoft.UI;
using Microsoft.Windows.Storage.Pickers;

namespace NerdLaunch.Settings.Services;

/// <summary>
/// The system file and folder pickers, owned by the main window.
/// Each returns the chosen path, or null if the user cancelled.
/// </summary>
internal static class Pickers
{
    private static WindowId Owner => App.Window!.AppWindow.Id;

    public static async Task<string?> PickFileAsync(params string[] fileTypes)
    {
        var picker = new FileOpenPicker(Owner) { SuggestedStartLocation = PickerLocationId.ComputerFolder };
        foreach (var type in fileTypes.DefaultIfEmpty("*"))
        {
            picker.FileTypeFilter.Add(type);
        }

        return (await picker.PickSingleFileAsync())?.Path;
    }

    public static async Task<string?> PickFolderAsync()
    {
        var picker = new FolderPicker(Owner) { SuggestedStartLocation = PickerLocationId.ComputerFolder };
        return (await picker.PickSingleFolderAsync())?.Path;
    }

    public static async Task<string?> PickSaveFileAsync(string suggestedName, string fileTypeName, string extension)
    {
        var picker = new FileSavePicker(Owner)
        {
            SuggestedFileName = suggestedName,
            SuggestedStartLocation = PickerLocationId.DocumentsLibrary,
        };
        picker.FileTypeChoices.Add(fileTypeName, [extension]);

        return (await picker.PickSaveFileAsync())?.Path;
    }
}
