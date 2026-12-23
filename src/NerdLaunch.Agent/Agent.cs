using System.Globalization;
using NerdLaunch.Core;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Logging;
using NerdLaunch.Core.Shortcuts;
using NerdLaunch.Core.Status;
using NerdLaunch.Windows;
using static NerdLaunch.Windows.Interop.User32;
using static NerdLaunch.Windows.Interop.Win32Errors;

namespace NerdLaunch.Agent;

/// <summary>
/// What the agent does: loads config.json, registers a hotkey for each enabled
/// binding, runs the action when one is pressed, and writes status.json for the
/// settings app. Everything here runs on the agent's UI thread; only the
/// actions themselves run on the <see cref="ActionWorker"/> thread.
/// </summary>
internal sealed class Agent : IDisposable
{
    /// <summary>
    /// If the settings app suspends hotkeys to record one and never resumes them
    /// (it crashed, say), resume on our own after this long.
    /// </summary>
    private const uint SuspendTimeoutMs = 2 * 60 * 1000;

    private const nuint SuspendTimerId = 1;

    private readonly nint _hwnd;
    private readonly TrayIcon _tray;
    private readonly ConfigStore _configStore = new(AppInfo.SettingsFolder);
    private readonly StatusStore _statusStore = new(AppInfo.SettingsFolder);
    private readonly TroubleshootingLog _log = new(AppInfo.SettingsFolder);

    // Hotkey id (from WM_HOTKEY) -> the binding it runs.
    private readonly Dictionary<int, KeyBinding> _registered = [];

    // The last failure of each binding's action, kept until it next runs fine.
    private readonly Dictionary<Guid, ActionError> _lastErrors = [];

    // Bindings whose action the worker hasn't finished yet.
    private readonly HashSet<Guid> _launching = [];

    private readonly ActionWorker _worker;

    private ConfigLoadResult _loaded = new(ConfigLoadStatus.NotFound, new AppConfig(), []);
    private AgentStatus _status = new();
    private bool _suspended;

    public Agent(nint hwnd, TrayIcon tray)
    {
        _hwnd = hwnd;
        _tray = tray;
        _worker = new ActionWorker(hwnd, _log);
    }

    public bool IsPaused => _loaded.Config.Settings.Paused;

    public void Start()
    {
        Load(isReload: false);
        NotifyAboutKeysInUse();

        // A portable copy may be on a read-only drive or in a protected folder.
        if (AppInfo.IsPortable && !_configStore.CanWrite())
        {
            _tray.Notify(AgentStrings.CantWriteTitle, AgentStrings.CantWrite);
        }
    }

    /// <summary>
    /// Reads config.json again. Sent by the settings app after it saves.
    /// </summary>
    public void Reload() => Load(isReload: true);

    /// <summary>
    /// Hands the binding's action to the worker thread. A press while that
    /// binding's last press is still launching is dropped, so presses made
    /// during a slow launch don't all open at once when it finishes.
    /// </summary>
    public void OnHotkey(int id)
    {
        if (_registered.TryGetValue(id, out var binding) && _launching.Add(binding.Id))
        {
            _worker.Run(new Launch(binding.Id, binding.DisplayName, binding.Action));
        }
    }

    /// <summary>
    /// Reports the actions the worker has run: clears or records each
    /// binding's last error, and notifies about failures.
    /// </summary>
    public void OnActionsDone()
    {
        foreach (var launch in _worker.TakeFinished())
        {
            _launching.Remove(launch.BindingId);

            if (launch.Error is not { } error)
            {
                if (_lastErrors.Remove(launch.BindingId))
                {
                    UpdateBindingError(launch.BindingId, null);
                }

                continue;
            }

            _log.ActionFailed(launch.Action.Type, error.Kind, error.ErrorCode);
            _lastErrors[launch.BindingId] = error;
            UpdateBindingError(launch.BindingId, error);
            if (_loaded.Config.Settings.NotifyOnError)
            {
                _tray.Notify(Format(AgentStrings.ActionFailedTitle, launch.Name), Describe(error));
            }
        }
    }

    /// <summary>
    /// Pauses or resumes every hotkey, and remembers the choice in config.json.
    /// </summary>
    public void TogglePause()
    {
        _loaded.Config.Settings.Paused = !IsPaused;
        if (!_loaded.IsReadOnly)
        {
            try
            {
                _configStore.Save(_loaded.Config);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Still paused for now; it just won't be remembered.
            }
        }

        RegisterAll();
    }

    /// <summary>
    /// Lets go of every hotkey while the settings app records a shortcut, so
    /// the key being recorded reaches it.
    /// </summary>
    public void Suspend()
    {
        _suspended = true;
        SetTimer(_hwnd, SuspendTimerId, SuspendTimeoutMs, 0);
        RegisterAll();
    }

    public void Resume()
    {
        KillTimer(_hwnd, SuspendTimerId);
        if (_suspended)
        {
            _suspended = false;
            RegisterAll();
        }
    }

    public void OnTimer(nuint timerId)
    {
        if (timerId == SuspendTimerId)
        {
            Resume();
        }
    }

    /// <summary>
    /// Records an exception the window procedure caught, if the log is on.
    /// </summary>
    public void OnUnexpectedError(Exception exception) => _log.UnexpectedError(exception);

    public void Dispose()
    {
        _worker.Dispose();
        KillTimer(_hwnd, SuspendTimerId);
        UnregisterAll();
    }

    private void Load(bool isReload)
    {
        var loaded = _configStore.Load();

        switch (loaded.Status)
        {
            case ConfigLoadStatus.Invalid:
                _tray.Notify(AgentStrings.ConfigInvalidTitle, Format(AgentStrings.ConfigInvalid, Path.GetFileName(loaded.InvalidFileMovedTo)));
                break;
            case ConfigLoadStatus.NewerVersion:
                _tray.Notify(AgentStrings.ConfigNewerTitle, AgentStrings.ConfigNewer);
                break;
            case ConfigLoadStatus.Unreadable when isReload:
                // Likely locked for a moment. Keep the keys that were working
                // rather than dropping them all, but still report the status;
                // it is read-only, so pausing won't save over the file.
                _tray.Notify(AgentStrings.ConfigUnreadableTitle, AgentStrings.ConfigUnreadableKeptKeys);
                loaded = loaded with { Config = _loaded.Config, Problems = _loaded.Problems };
                break;
            case ConfigLoadStatus.Unreadable:
                _tray.Notify(AgentStrings.ConfigUnreadableTitle, AgentStrings.ConfigUnreadable);
                break;
        }

        // Said while the log setting from before still applies: a file that
        // can't be used brings the defaults, with the log off.
        if (loaded.Status is ConfigLoadStatus.Invalid or ConfigLoadStatus.NewerVersion or ConfigLoadStatus.Unreadable)
        {
            _log.ConfigNotLoaded(loaded.Status);
        }

        _log.Enabled = loaded.Config.Settings.TroubleshootingLog;
        foreach (var problem in loaded.Problems)
        {
            _log.ConfigProblemFound(problem.Kind);
        }

        _loaded = loaded;
        RegisterAll();
    }

    private void RegisterAll()
    {
        UnregisterAll();

        var config = _loaded.Config;
        _status = new AgentStatus
        {
            UpdatedAt = DateTimeOffset.UtcNow,
            Paused = config.Settings.Paused,
            Suspended = _suspended,
            ConfigStatus = _loaded.Status,
            InvalidConfigMovedTo = _loaded.InvalidFileMovedTo,
        };

        var bindingsWithProblems = _loaded.Problems.Select(p => p.BindingId).ToHashSet();
        var shortcutsTaken = new HashSet<Shortcut>();
        var nextId = 1;

        foreach (var binding in config.Bindings)
        {
            var status = new BindingStatus { Id = binding.Id, LastActionError = _lastErrors.GetValueOrDefault(binding.Id) };

            if (!binding.Enabled)
            {
                status.Hotkey = HotkeyState.Disabled;
            }
            else if (bindingsWithProblems.Contains(binding.Id))
            {
                status.Hotkey = HotkeyState.InvalidBinding;
            }
            else if (!shortcutsTaken.Add(binding.Shortcut))
            {
                status.Hotkey = HotkeyState.UsedByOtherBinding;
            }
            else if (config.Settings.Paused || _suspended)
            {
                status.Hotkey = HotkeyState.Paused;
            }
            else
            {
                var id = nextId++;
                var error = Hotkeys.Register(_hwnd, id, binding.Shortcut);
                if (error == 0)
                {
                    _registered[id] = binding;
                    status.Hotkey = HotkeyState.Registered;
                }
                else
                {
                    status.Hotkey = error == ERROR_HOTKEY_ALREADY_REGISTERED ? HotkeyState.InUseByOtherApp : HotkeyState.Failed;
                    status.ErrorCode = error == ERROR_HOTKEY_ALREADY_REGISTERED ? null : error;
                    _log.HotkeyFailed(status.Hotkey, status.ErrorCode);
                }
            }

            _status.Bindings.Add(status);
        }

        UpdateTray();
        WriteStatus();
    }

    private void UnregisterAll()
    {
        foreach (var id in _registered.Keys)
        {
            Hotkeys.Unregister(_hwnd, id);
        }

        _registered.Clear();
    }

    private void UpdateTray()
    {
        var paused = IsPaused || _suspended;
        var active = _status.ActiveCount;
        var tooltip = paused ? AgentStrings.TooltipPaused
            : active == 0 ? AgentStrings.TooltipNoKeys
            : active == 1 ? AgentStrings.TooltipOneKey
            : Format(AgentStrings.TooltipKeys, active);

        if (AppInfo.IsPortable)
        {
            tooltip = Format(AgentStrings.TooltipPortable, tooltip);
        }

        _tray.SetState(paused, tooltip);
    }

    private void NotifyAboutKeysInUse()
    {
        var inUse = _status.Bindings.Count(b => b.Hotkey == HotkeyState.InUseByOtherApp);
        if (inUse > 0 && _loaded.Config.Settings.NotifyOnError)
        {
            _tray.Notify(AgentStrings.KeysInUseTitle, inUse == 1 ? AgentStrings.OneKeyInUse : Format(AgentStrings.KeysInUse, inUse));
        }
    }

    private void UpdateBindingError(Guid bindingId, ActionError? error)
    {
        var status = _status.Bindings.FirstOrDefault(b => b.Id == bindingId);
        if (status is not null)
        {
            status.LastActionError = error;
            _status.UpdatedAt = DateTimeOffset.UtcNow;
            WriteStatus();
        }
    }

    private void WriteStatus()
    {
        try
        {
            _statusStore.Save(_status);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // The settings app shows slightly old status until the next write.
        }
    }

    private static string Describe(ActionError error) => error.Kind switch
    {
        ActionErrorKind.NotFound => AgentStrings.ActionNotFound,
        ActionErrorKind.Cancelled => AgentStrings.ActionCancelled,
        ActionErrorKind.NoAssociation => AgentStrings.ActionNoAssociation,
        ActionErrorKind.AccessDenied => AgentStrings.ActionAccessDenied,
        ActionErrorKind.InvalidBinding => AgentStrings.ActionInvalidBinding,
        _ => Format(AgentStrings.ActionOther, error.ErrorCode ?? 0),
    };

    private static string Format(string format, object? value) =>
        string.Format(CultureInfo.InvariantCulture, format, value);
}
