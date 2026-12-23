using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace NerdLaunch.Settings.Services;

/// <summary>
/// Shows ContentDialogs with the window's root and theme (dialogs don't pick
/// up the app theme on their own).
/// </summary>
internal static class DialogService
{
    // The title bar row, and the gap below the page's panel.
    private const double TitleBarHeight = 72;
    private const double BottomGap = 8;
    private const double MaxDialogHeight = 756;

    /// <summary>
    /// Shows a tall dialog below the title bar, so it never covers the window's
    /// minimise, maximise and close buttons, however small the window is.
    /// </summary>
    public static async Task<ContentDialogResult> ShowBelowTitleBarAsync(ContentDialog dialog, XamlRoot root)
    {
        ArgumentNullException.ThrowIfNull(dialog);
        ArgumentNullException.ThrowIfNull(root);

        void Fit()
        {
            dialog.MaxHeight = Math.Min(MaxDialogHeight, root.Size.Height - TitleBarHeight - BottomGap);
            dialog.Margin = new Thickness(0, Math.Max(TitleBarHeight, (root.Size.Height - dialog.MaxHeight) / 2), 0, 0);
        }

        void OnRootChanged(XamlRoot sender, XamlRootChangedEventArgs args) => Fit();

        root.Changed += OnRootChanged;
        try
        {
            var result = ShowAsync(dialog, root);
            Fit(); // After ShowAsync, whose style sets a height of its own.
            return await result;
        }
        finally
        {
            root.Changed -= OnRootChanged;
        }
    }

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
