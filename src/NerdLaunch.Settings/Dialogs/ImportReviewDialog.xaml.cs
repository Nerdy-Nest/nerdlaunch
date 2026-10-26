using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Services;
using NerdLaunch.Settings.ViewModels;

namespace NerdLaunch.Settings.Dialogs;

/// <summary>
/// Shows every imported binding in full (target, arguments, start folder,
/// "runs as administrator") before anything is saved. Each one is off until
/// the user turns it on.
/// </summary>
internal sealed partial class ImportReviewDialog : ContentDialog
{
    public ImportReviewDialog(IEnumerable<KeyBinding> bindings)
    {
        Rows = bindings.Select(b => new ImportRowViewModel(b)).ToList();
        InitializeComponent();

        Title = Strings.Get("ImportReview_Title");
        PrimaryButtonText = Strings.Get("ImportReview_Import");
        CloseButtonText = Strings.Get("Cancel");
    }

    public IReadOnlyList<ImportRowViewModel> Rows { get; }

    /// <summary>
    /// The bindings to add, each turned on only if the user chose to.
    /// </summary>
    public IEnumerable<KeyBinding> ChosenBindings => Rows.Select(row =>
    {
        row.Binding.Enabled = row.TurnOn;
        return row.Binding;
    });

    private void OnTurnAllOnClick(object sender, RoutedEventArgs e)
    {
        foreach (var row in Rows)
        {
            row.TurnOn = true;
        }
    }
}
