using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Services;

namespace NerdLaunch.Settings.ViewModels;

/// <summary>
/// One card on the Keys page.
/// </summary>
internal sealed partial class BindingCardViewModel : ObservableObject
{
    private readonly KeysViewModel _owner;

    // True while the card is being filled from the config, so the on/off
    // switch doesn't write its own value straight back.
    private bool _updating;

    public BindingCardViewModel(KeysViewModel owner, KeyBinding binding)
    {
        _owner = owner;
        Binding = binding;
    }

    public KeyBinding Binding { get; private set; }

    [ObservableProperty]
    public partial string Name { get; private set; } = "";

    [ObservableProperty]
    public partial string Summary { get; private set; } = "";

    [ObservableProperty]
    public partial IReadOnlyList<string> KeyCaps { get; private set; } = [];

    /// <summary>"Control plus Alt plus F13", for screen readers.</summary>
    [ObservableProperty]
    public partial string ShortcutSpeech { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasIcon), nameof(ShowGlyph))]
    public partial ImageSource? Icon { get; private set; }

    /// <summary>A Segoe Fluent Icons glyph, shown when there is no target icon.</summary>
    [ObservableProperty]
    public partial string Glyph { get; private set; } = "";

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasWarning))]
    public partial string? Warning { get; private set; }

    [ObservableProperty]
    public partial bool CanMoveUp { get; private set; }

    [ObservableProperty]
    public partial bool CanMoveDown { get; private set; }

    [ObservableProperty]
    public partial bool IsEnabled { get; set; }

    [ObservableProperty]
    public partial bool CanEdit { get; private set; }

    public bool HasIcon => Icon is not null;

    public bool ShowGlyph => Icon is null;

    public bool HasWarning => Warning is not null;

    public string MoreOptionsName => Strings.Format("Card_MoreOptions", Name);

    public string EnableSwitchName => Strings.Format("Card_EnableSwitch", Name);

    public void Update(KeyBinding binding, string? warning, bool canMoveUp, bool canMoveDown, bool canEdit)
    {
        _updating = true;

        Binding = binding;
        Name = binding.DisplayName;
        Summary = SummaryFor(binding);
        KeyCaps = binding.Shortcut.KeyCaps;
        ShortcutSpeech = Strings.Speak(binding.Shortcut);
        Icon = IconCache.For(binding.Action);
        Glyph = binding.Action.Type switch
        {
            ActionType.Url => "\uE774",     // Globe
            ActionType.Command => "\uE756", // CommandPrompt
            ActionType.File when Path.HasExtension(binding.Action.Target) => "\uE8A5", // Document
            ActionType.File => "\uE8B7",    // Folder
            _ => "\uE737",                  // Window
        };
        Warning = warning;
        CanMoveUp = canMoveUp;
        CanMoveDown = canMoveDown;
        CanEdit = canEdit;
        IsEnabled = binding.Enabled;
        OnPropertyChanged(nameof(MoreOptionsName));
        OnPropertyChanged(nameof(EnableSwitchName));

        _updating = false;
    }

    partial void OnIsEnabledChanged(bool value)
    {
        if (!_updating)
        {
            _owner.SetEnabled(this, value);
        }
    }

    /// <summary>
    /// "Opens Spotify", "Runs backup as administrator".
    /// </summary>
    public static string SummaryFor(KeyBinding binding)
    {
        var action = binding.Action;

        // A Start menu app's target is an id ("Microsoft.WindowsCalculator_8wekyb3d8bbwe!App"),
        // so its own name, filled in from the installed apps list, reads better.
        var isStartMenuApp = action.Target.StartsWith(@"shell:AppsFolder\", StringComparison.OrdinalIgnoreCase);
        var target = isStartMenuApp ? binding.DisplayName : action.TargetName;

        var summary = Strings.Format(action.Type == ActionType.Command ? "Summary_Runs" : "Summary_Opens", target);
        return action.RunAsAdmin && action.Type is ActionType.App or ActionType.Command
            ? Strings.Format("Summary_AsAdmin", summary)
            : summary;
    }
}
