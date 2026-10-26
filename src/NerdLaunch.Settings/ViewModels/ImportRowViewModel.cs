using CommunityToolkit.Mvvm.ComponentModel;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Services;

namespace NerdLaunch.Settings.ViewModels;

/// <summary>
/// One binding on the import review screen. Shows everything it would run,
/// in full, before the user decides to turn it on.
/// </summary>
internal sealed partial class ImportRowViewModel(KeyBinding binding) : ObservableObject
{
    public KeyBinding Binding => binding;

    public string Name => binding.DisplayName;

    public IReadOnlyList<string> KeyCaps => binding.Shortcut.KeyCaps;

    public string ShortcutSpeech => Strings.Speak(binding.Shortcut);

    public string TypeName => Strings.TypeName(binding.Action.Type);

    public string Target => binding.Action.Target;

    public string? ArgumentsText => string.IsNullOrEmpty(binding.Action.Arguments) || binding.Action.Type is not (ActionType.App or ActionType.Command)
        ? null
        : Strings.Format("ImportReview_Arguments", binding.Action.Arguments);

    public bool HasArguments => ArgumentsText is not null;

    public string? StartInText => string.IsNullOrEmpty(binding.Action.WorkingDirectory) || binding.Action.Type is not (ActionType.App or ActionType.Command)
        ? null
        : Strings.Format("ImportReview_StartIn", binding.Action.WorkingDirectory);

    public bool HasStartIn => StartInText is not null;

    public bool RunsAsAdmin => binding.Action.RunAsAdmin && binding.Action.Type is ActionType.App or ActionType.Command;

    public bool HidesWindow => binding.Action.HideWindow && binding.Action.Type == ActionType.Command;

    public static string RunsAsAdminLabel => Strings.Get("ImportReview_RunsAsAdmin");

    public static string HidesWindowLabel => Strings.Get("ImportReview_HidesWindow");

    public string TurnOnName => Strings.Format("ImportReview_TurnOn", Name);

    /// <summary>Off until the user turns it on.</summary>
    [ObservableProperty]
    public partial bool TurnOn { get; set; }
}
