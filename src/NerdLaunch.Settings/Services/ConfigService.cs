using NerdLaunch.Core;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Status;
using NerdLaunch.Windows;

namespace NerdLaunch.Settings.Services;

/// <summary>
/// The settings app's view of config.json and status.json.
/// Every change goes through <see cref="Update"/>: read the file fresh (the
/// agent may have paused from the tray), apply the change, save, and ask the
/// agent to reload.
/// </summary>
internal sealed class ConfigService
{
    private readonly ConfigStore _store = new(AppInfo.SettingsFolder);
    private readonly StatusStore _statusStore = new(AppInfo.SettingsFolder);

    public ConfigService()
    {
        Loaded = _store.Load();
        FirstLoad = Loaded;

        // Said when the window opens rather than after setting up a key.
        CantWriteFolder = AppInfo.IsPortable && !_store.CanWrite();
        SaveFailed = CantWriteFolder;
    }

    /// <summary>Raised after every load or save.</summary>
    public event EventHandler? Changed;

    /// <summary>How config.json loaded when the window opened (to report a broken file once).</summary>
    public ConfigLoadResult FirstLoad { get; }

    public ConfigLoadResult Loaded { get; private set; }

    public AppConfig Config => Loaded.Config;

    public bool IsReadOnly => Loaded.IsReadOnly;

    /// <summary>
    /// This portable copy is somewhere nothing can be saved, such as a read-only drive.
    /// </summary>
    public bool CantWriteFolder { get; }

    /// <summary>True when the last save failed, or none can work.</summary>
    public bool SaveFailed { get; private set; }

    public static string AgentExePath => Path.Combine(AppContext.BaseDirectory, "NerdLaunch.exe");

    public string Folder => _store.Folder;

    /// <summary>
    /// Applies <paramref name="change"/> to the latest config and saves it.
    /// Returns false if it couldn't be saved.
    /// </summary>
    public bool Update(Action<AppConfig> change, bool reloadAgent = true)
    {
        ArgumentNullException.ThrowIfNull(change);

        var fresh = _store.Load();
        if (fresh.IsReadOnly)
        {
            Loaded = fresh;
            Changed?.Invoke(this, EventArgs.Empty);
            return false;
        }

        change(fresh.Config);
        try
        {
            _store.Save(fresh.Config);
            SaveFailed = false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SaveFailed = true;
            Changed?.Invoke(this, EventArgs.Empty);
            return false;
        }

        Loaded = new ConfigLoadResult(ConfigLoadStatus.Loaded, fresh.Config, ConfigValidator.Validate(fresh.Config));
        if (reloadAgent)
        {
            AgentMessages.Send(AgentCommand.Reload);
        }

        Changed?.Invoke(this, EventArgs.Empty);
        return true;
    }

    /// <summary>
    /// Reads config.json again, for a change made outside this window (Pause
    /// from the tray). If the file can't be opened right now, keeps what was
    /// last read rather than showing no keys.
    /// </summary>
    public void Reload()
    {
        var fresh = _store.Load();
        if (fresh.Status != ConfigLoadStatus.Unreadable)
        {
            Loaded = fresh;
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public AgentStatus? ReadStatus() => _statusStore.Load();

    public static bool IsAgentRunning => AgentMessages.IsAgentRunning();

    public static void StartAgent() => ShellLauncher.Open(AgentExePath);
}
