using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Dispatching;
using Microsoft.UI.Xaml.Media;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Shortcuts;
using NerdLaunch.Settings.Services;
using NerdLaunch.Windows;

namespace NerdLaunch.Settings.ViewModels;

/// <summary>
/// The Add / Edit key dialog. Works on a copy; nothing is saved until Save.
/// </summary>
internal sealed partial class KeyEditorViewModel : ObservableObject
{
    private readonly KeyBinding _original;
    private readonly IReadOnlyList<KeyBinding> _allBindings;
    private List<InstalledAppItem>? _allApps;

    public KeyEditorViewModel(KeyBinding? existing, IReadOnlyList<KeyBinding> allBindings)
    {
        IsNew = existing is null;
        _original = existing?.Copy() ?? new KeyBinding();
        _allBindings = allBindings;

        var action = _original.Action;
        Shortcut = existing?.Shortcut;
        TypeIndex = (int)action.Type;
        Target = action.Target;
        Arguments = action.Arguments ?? "";
        WorkingDirectory = action.WorkingDirectory ?? "";
        RunAsAdmin = action.RunAsAdmin;
        HideWindow = action.HideWindow;
        IfRunningIndex = action.IfRunning == IfRunning.Switch || IsNew ? 0 : 1;
        Name = _original.Name;

        SuggestedShortcut = ShortcutChecks.NextSuggestion(allBindings.Where(b => b.Id != _original.Id));
        Validate();
    }

    public bool IsNew { get; }

    public string Title => Strings.Get(IsNew ? "Editor_AddTitle" : "Editor_EditTitle");

    // Shortcut

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowSuggestion), nameof(HasShortcut))]
    public partial Shortcut? Shortcut { get; set; }

    public bool HasShortcut => Shortcut is not null;

    [ObservableProperty]
    public partial IReadOnlyList<string> ShortcutWarnings { get; private set; } = [];

    public Shortcut? SuggestedShortcut { get; }

    public bool ShowSuggestion => Shortcut is null && SuggestedShortcut is not null;

    public string SuggestionText => SuggestedShortcut is null ? "" : Strings.Format("Editor_Suggestion", SuggestedShortcut);

    // Action

    /// <summary>The selected <see cref="ActionType"/>, as an index for RadioButtons.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsApp), nameof(IsFile), nameof(IsUrl), nameof(IsCommand), nameof(ShowArguments), nameof(ShowMoreOptions), nameof(TargetHeader), nameof(TargetPlaceholder))]
    public partial int TypeIndex { get; set; }

    public ActionType Type => (ActionType)TypeIndex;

    public bool IsApp => Type == ActionType.App;

    public bool IsFile => Type == ActionType.File;

    public bool IsUrl => Type == ActionType.Url;

    public bool IsCommand => Type == ActionType.Command;

    public bool ShowArguments => Type is ActionType.App or ActionType.Command;

    public bool ShowMoreOptions => Type is ActionType.App or ActionType.Command;

    public string TargetHeader => Strings.Get($"TargetHeader_{Type}");

    public string TargetPlaceholder => Strings.Get($"TargetPlaceholder_{Type}");

    [ObservableProperty]
    public partial string Target { get; set; } = "";

    [ObservableProperty]
    public partial string Arguments { get; set; } = "";

    [ObservableProperty]
    public partial string WorkingDirectory { get; set; } = "";

    [ObservableProperty]
    public partial bool RunAsAdmin { get; set; }

    [ObservableProperty]
    public partial bool HideWindow { get; set; }

    /// <summary>0: switch to it, 1: start another.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSwitchIfRunning), nameof(IsNewIfRunning))]
    public partial int IfRunningIndex { get; set; }

    public bool IsSwitchIfRunning => IfRunningIndex == 0;

    public bool IsNewIfRunning => IfRunningIndex == 1;

    [ObservableProperty]
    public partial string Name { get; set; } = "";

    [ObservableProperty]
    public partial string NamePlaceholder { get; private set; } = "";

    // Validation and test

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTargetError))]
    public partial string? TargetError { get; private set; }

    public bool HasTargetError => TargetError is not null;

    [ObservableProperty]
    public partial bool CanSave { get; private set; }

    [ObservableProperty]
    public partial bool CanTest { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasTestResult))]
    public partial string? TestResult { get; private set; }

    public bool HasTestResult => TestResult is not null;

    // Installed apps

    public ObservableCollection<InstalledAppItem> Apps { get; } = [];

    [ObservableProperty]
    public partial bool IsLoadingApps { get; private set; }

    [ObservableProperty]
    public partial string AppSearch { get; set; } = "";

    public KeyBinding ToBinding()
    {
        var binding = _original.Copy();
        binding.Name = Name.Trim();
        binding.Shortcut = Shortcut ?? new Shortcut();
        binding.Action = new LaunchAction
        {
            Type = Type,
            Target = Target.Trim(),
            Arguments = ShowArguments && Arguments.Trim().Length > 0 ? Arguments.Trim() : null,
            WorkingDirectory = ShowMoreOptions && WorkingDirectory.Trim().Length > 0 ? WorkingDirectory.Trim() : null,
            RunAsAdmin = ShowMoreOptions && RunAsAdmin,
            IfRunning = IsApp && IfRunningIndex == 0 ? IfRunning.Switch : IfRunning.New,
            HideWindow = IsCommand && HideWindow,
        };
        return binding;
    }

    public void UseSuggestion() => Shortcut = SuggestedShortcut;

    public void ClearShortcut() => Shortcut = null;

    /// <summary>
    /// Runs the action once, the same way the agent would.
    /// </summary>
    public void Test()
    {
        var error = ActionRunner.Run(ToBinding().Action);
        TestResult = error is null ? Strings.Get("Test_Worked") : Strings.Format("Test_Failed", Strings.Describe(error));
    }

    public void UseInstalledApp(InstalledAppItem app)
    {
        Target = app.Target;
        if (string.IsNullOrWhiteSpace(Name))
        {
            Name = app.Name;
        }
    }

    /// <summary>
    /// Lists the Start menu's apps (once), then their icons.
    /// </summary>
    public async Task LoadAppsAsync()
    {
        if (_allApps is not null || IsLoadingApps)
        {
            return;
        }

        IsLoadingApps = true;
        var apps = await Task.Run(InstalledApps.List);
        var items = apps.Select(app => new InstalledAppItem(app)).ToList();
        _allApps = items;
        FilterApps();
        IsLoadingApps = false;

        // Fill in icons one by one as they load, so the list is usable straight away.
        var dispatcher = DispatcherQueue.GetForCurrentThread();
        await Task.Run(() =>
        {
            foreach (var item in items)
            {
                var pixels = ShellIcons.Get(item.Target, 32);
                dispatcher.TryEnqueue(() => item.Icon = IconCache.ToImage(pixels));
            }
        });
    }

    partial void OnShortcutChanged(Shortcut? value) => Validate();

    partial void OnTypeIndexChanged(int value) => Validate();

    partial void OnTargetChanged(string value) => Validate();

    partial void OnArgumentsChanged(string value) => Validate();

    partial void OnWorkingDirectoryChanged(string value) => Validate();

    partial void OnNameChanged(string value) => Validate();

    partial void OnAppSearchChanged(string value) => FilterApps();

    private void Validate()
    {
        var binding = ToBinding();
        var problems = ConfigValidator.ValidateBinding(binding);

        ShortcutWarnings = Shortcut is null ? [] : ShortcutChecks.Check(Shortcut, _allBindings, _original.Id).Select(DescribeWarning).ToList();

        var targetProblem = problems.FirstOrDefault(p => p.Path.EndsWith(".action.target", StringComparison.Ordinal));
        TargetError = targetProblem is null || targetProblem.Kind == ConfigProblemKind.MissingTarget
            ? null
            : Strings.Describe(targetProblem.Kind);

        CanTest = !problems.Any(p => p.Path.Contains(".action.", StringComparison.Ordinal));
        CanSave = Shortcut is not null && problems.Count == 0;
        NamePlaceholder = string.IsNullOrWhiteSpace(binding.Action.Target) ? Strings.Get("Editor_NameOptional") : binding.Action.TargetName;
        TestResult = null;
    }

    private static string DescribeWarning(ShortcutWarning warning) => warning.Kind switch
    {
        ShortcutWarningKind.UsedByOtherBinding => Strings.Format("ShortcutWarning_UsedByOtherBinding", warning.OtherBinding?.DisplayName ?? ""),
        ShortcutWarningKind.WindowsShortcut => Strings.Get("ShortcutWarning_WindowsShortcut"),
        _ => Strings.Get("ShortcutWarning_TakesOverCommonKey"),
    };

    private void FilterApps()
    {
        Apps.Clear();
        foreach (var app in _allApps ?? [])
        {
            if (app.Name.Contains(AppSearch.Trim(), StringComparison.CurrentCultureIgnoreCase))
            {
                Apps.Add(app);
            }
        }
    }
}

/// <summary>
/// One entry in the installed apps list.
/// </summary>
internal sealed partial class InstalledAppItem(InstalledApp app) : ObservableObject
{
    public string Name => app.Name;

    public string Target => app.Target;

    [ObservableProperty]
    public partial ImageSource? Icon { get; set; }
}
