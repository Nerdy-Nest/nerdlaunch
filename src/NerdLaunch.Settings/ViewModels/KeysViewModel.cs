using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Status;
using NerdLaunch.Settings.Services;

namespace NerdLaunch.Settings.ViewModels;

/// <summary>
/// The Keys page: one card per binding, Pause all, and anything the user
/// should know (the agent isn't running, the file couldn't be saved...).
/// </summary>
internal sealed partial class KeysViewModel : ObservableObject
{
    private readonly ConfigService _config;
    private AgentStatus? _status;
    private bool _agentRunning;

    public KeysViewModel(ConfigService config)
    {
        _config = config;
        _config.Changed += (_, _) => Refresh();

        if (config.FirstLoad.Status == ConfigLoadStatus.Invalid)
        {
            InvalidFileMessage = Strings.Format("ConfigInvalid_Message", Path.GetFileName(config.FirstLoad.InvalidFileMovedTo));
        }

        _status = config.ReadStatus();
        _agentRunning = ConfigService.IsAgentRunning;
        Refresh();
    }

    public ObservableCollection<BindingCardViewModel> Cards { get; } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasCards))]
    public partial bool IsEmpty { get; private set; }

    public bool HasCards => !IsEmpty;

    [ObservableProperty]
    public partial bool IsPaused { get; private set; }

    [ObservableProperty]
    public partial string StatusText { get; private set; } = "";

    [ObservableProperty]
    public partial bool IsAgentMissing { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    public partial bool IsNewerVersion { get; private set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEdit))]
    public partial bool IsUnreadable { get; private set; }

    [ObservableProperty]
    public partial bool SaveFailed { get; private set; }

    /// <summary>Set when config.json was broken and moved aside when this window opened.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasInvalidFile))]
    public partial string? InvalidFileMessage { get; private set; }

    public bool HasInvalidFile => InvalidFileMessage is not null;

    public bool CanEdit => !IsNewerVersion && !IsUnreadable;

    public IReadOnlyList<KeyBinding> Bindings => _config.Config.Bindings;

    /// <summary>
    /// Re-reads status.json and checks the agent is running. Called on a timer.
    /// </summary>
    public void RefreshStatus()
    {
        var status = _config.ReadStatus();
        var running = ConfigService.IsAgentRunning;
        if (running != _agentRunning || status?.UpdatedAt != _status?.UpdatedAt)
        {
            _status = status;
            _agentRunning = running;

            // Pausing from the tray saves config.json in the agent, so read it
            // again to show the change.
            if (running && status is not null && status.Paused != _config.Config.Settings.Paused)
            {
                _config.Reload();
            }

            Refresh();
        }
    }

    public void SetPaused(bool paused) => _config.Update(c => c.Settings.Paused = paused);

    public void SetEnabled(BindingCardViewModel card, bool enabled) =>
        Change(card, (config, index) => config.Bindings[index].Enabled = enabled);

    public void Duplicate(BindingCardViewModel card) =>
        Change(card, (config, index) => config.Bindings.Insert(index + 1, config.Bindings[index].Copy(newId: true)));

    public void Move(BindingCardViewModel card, int offset) =>
        Change(card, (config, index) =>
        {
            var target = index + offset;
            if (target >= 0 && target < config.Bindings.Count)
            {
                var binding = config.Bindings[index];
                config.Bindings.RemoveAt(index);
                config.Bindings.Insert(target, binding);
            }
        });

    public void Delete(BindingCardViewModel card) =>
        Change(card, (config, index) => config.Bindings.RemoveAt(index));

    /// <summary>
    /// Saves a binding from the editor: replaces the one with the same id, or adds it at the end.
    /// </summary>
    public void Save(KeyBinding binding) =>
        _config.Update(config =>
        {
            var index = config.Bindings.FindIndex(b => b.Id == binding.Id);
            if (index >= 0)
            {
                config.Bindings[index] = binding;
            }
            else
            {
                config.Bindings.Add(binding);
            }
        });

    private void Change(BindingCardViewModel card, Action<AppConfig, int> change) =>
        _config.Update(config =>
        {
            var index = config.Bindings.FindIndex(b => b.Id == card.Binding.Id);
            if (index >= 0)
            {
                change(config, index);
            }
        });

    /// <summary>
    /// Brings the cards in line with the config, keeping existing cards (and
    /// keyboard focus) where the binding is still there.
    /// </summary>
    private void Refresh()
    {
        var loaded = _config.Loaded;
        var bindings = loaded.Config.Bindings;

        IsNewerVersion = loaded.Status == ConfigLoadStatus.NewerVersion;
        IsUnreadable = loaded.Status == ConfigLoadStatus.Unreadable;
        SaveFailed = _config.SaveFailed;
        IsPaused = loaded.Config.Settings.Paused;
        IsAgentMissing = !_agentRunning;
        IsEmpty = bindings.Count == 0;

        for (var i = 0; i < bindings.Count; i++)
        {
            var binding = bindings[i];
            var existing = Cards.Select((card, index) => (card, index)).FirstOrDefault(c => c.card.Binding.Id == binding.Id);
            BindingCardViewModel card;
            if (existing.card is null)
            {
                card = new BindingCardViewModel(this, binding);
                Cards.Insert(i, card);
            }
            else
            {
                card = existing.card;
                if (existing.index != i)
                {
                    Cards.Move(existing.index, i);
                }
            }

            card.Update(binding, WarningFor(binding, loaded.Problems, bindings), i > 0, i < bindings.Count - 1, CanEdit);
        }

        while (Cards.Count > bindings.Count)
        {
            Cards.RemoveAt(Cards.Count - 1);
        }

        StatusText = StatusTextFor();
    }

    private string StatusTextFor()
    {
        if (!_agentRunning)
        {
            return Strings.Get("Status_NotRunning");
        }

        if (IsPaused)
        {
            return Strings.Get("Status_Paused");
        }

        var active = _status?.ActiveCount ?? 0;
        return active switch
        {
            0 => Strings.Get("Status_NoKeys"),
            1 => Strings.Get("Status_OneKey"),
            _ => Strings.Format("Status_Keys", active),
        };
    }

    /// <summary>
    /// The one thing to say on a card, most important first: invalid settings,
    /// a shortcut that couldn't be registered, a missing target, then the last failed run.
    /// </summary>
    private string? WarningFor(KeyBinding binding, IReadOnlyList<ConfigProblem> problems, IReadOnlyList<KeyBinding> bindings)
    {
        var problem = problems.FirstOrDefault(p => p.BindingId == binding.Id);
        if (problem is not null)
        {
            return Strings.Describe(problem.Kind);
        }

        // status.json is only current while the agent runs.
        var status = _agentRunning ? _status?.Bindings.FirstOrDefault(s => s.Id == binding.Id) : null;
        switch (status?.Hotkey)
        {
            case HotkeyState.InUseByOtherApp:
                return Strings.Get("Warning_InUseByOtherApp");
            case HotkeyState.UsedByOtherBinding:
                var other = bindings.FirstOrDefault(b => b.Id != binding.Id && b.Enabled && b.Shortcut.Equals(binding.Shortcut));
                return Strings.Format("Warning_UsedByOtherBinding", other?.DisplayName ?? "");
            case HotkeyState.Failed:
                return Strings.Format("Warning_Failed", status.ErrorCode ?? 0);
        }

        if (TargetIsMissing(binding.Action))
        {
            return Strings.Format("Warning_TargetMissing", Path.GetFileName(binding.Action.Target.TrimEnd('\\')));
        }

        return status?.LastActionError is { } error
            ? Strings.Format("Warning_LastRunFailed", Strings.Describe(error))
            : null;
    }

    private static bool TargetIsMissing(LaunchAction action)
    {
        var target = action.Target.Trim();
        return action.Type is ActionType.App or ActionType.File or ActionType.Command
            && Path.IsPathFullyQualified(target)
            && !File.Exists(target)
            && !Directory.Exists(target);
    }
}
