using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace NerdLaunch.Settings.Services;

/// <summary>
/// Shows ContentDialogs with the window's root and theme (dialogs don't pick
/// up the app theme on their own).
/// </summary>
internal static class DialogService
{
    public static Task<ContentDialogResult> ShowAsync(ContentDialog dialog, XamlRoot root)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(root);

        dialog.XamlRoot = root;
        dialog.Style = (Style)Application.Current.Resources["DefaultContentDialogStyle"];
        if (root.Content is FrameworkElement content)
        {
            dialog.RequestedTheme = content.ActualTheme;
        }

        return dialog.ShowAsync().AsTask();
    }

    /// <summary>
    /// A simple message with an OK button.
    /// </summary>
    public static Task ShowMessageAsync(XamlRoot root, string title, string message) =>
        ShowAsync(new ContentDialog
        {
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            CloseButtonText = Strings.Get("OK"),
            DefaultButton = ContentDialogButton.Close,
        }, root);

    /// <summary>
    /// Asks a yes/no question. Returns true for <paramref name="confirmText"/>.
    /// </summary>
    public static async Task<bool> ConfirmAsync(XamlRoot root, string title, string message, string confirmText)
    {
        var result = await ShowAsync(new ContentDialog
        {
            Title = title,
            Content = new TextBlock { Text = message, TextWrapping = TextWrapping.Wrap },
            PrimaryButtonText = confirmText,
            CloseButtonText = Strings.Get("Cancel"),
            DefaultButton = ContentDialogButton.Close,
        }, root);

        return result == ContentDialogResult.Primary;
    }
}
