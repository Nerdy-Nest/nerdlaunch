using System.Reflection;
using CommunityToolkit.Mvvm.ComponentModel;
using NerdLaunch.Core;
using NerdLaunch.Core.Config;
using NerdLaunch.Settings.Services;
using NerdLaunch.Windows;

namespace NerdLaunch.Settings.ViewModels;

/// <summary>
/// The Settings page.
/// </summary>
internal sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ConfigService _config;
    private readonly bool _loading;

    public SettingsViewModel(ConfigService config)
    {
        _config = config;

        _loading = true;
        StartWithWindows = StartupRegistration.IsEnabled(ConfigService.AgentExePath);
        NotifyOnError = config.Config.Settings.NotifyOnError;
        TroubleshootingLog = config.Config.Settings.TroubleshootingLog;
        ThemeIndex = (int)config.Config.Settings.Theme;
        _loading = false;
    }

    /// <summary>
    /// Read from the Run key itself, so it is right even if config.json is out of date.
    /// </summary>
    [ObservableProperty]
    public partial bool StartWithWindows { get; set; }

    [ObservableProperty]
    public partial bool NotifyOnError { get; set; }

    /// <summary>The agent writes the log, so it is told to reload when this changes.</summary>
    [ObservableProperty]
    public partial bool TroubleshootingLog { get; set; }

    /// <summary>The selected <see cref="AppTheme"/>, as an index.</summary>
    [ObservableProperty]
    public partial int ThemeIndex { get; set; }

    public bool CanEdit => !_config.IsReadOnly;

    public static string VersionText =>
        Strings.Format("About_Version", typeof(SettingsViewModel).Assembly
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion.Split('+')[0]);

    public static bool IsPortable => AppInfo.IsPortable;

    public static string PortableText => Strings.Format("About_Portable", AppInfo.SettingsFolder);

    public IReadOnlyList<KeyBinding> Bindings => _config.Config.Bindings;

    partial void OnStartWithWindowsChanged(bool value)
    {
        if (_loading)
        {
            return;
        }

        if (value)
        {
            StartupRegistration.Enable(ConfigService.AgentExePath);
        }
        else
        {
            StartupRegistration.Disable(ConfigService.AgentExePath);
        }

        _config.Update(c => c.Settings.StartWithWindows = value, reloadAgent: false);
    }

    partial void OnNotifyOnErrorChanged(bool value)
    {
        if (!_loading)
        {
            _config.Update(c => c.Settings.NotifyOnError = value);
        }
    }

    partial void OnTroubleshootingLogChanged(bool value)
    {
        if (!_loading)
        {
            _config.Update(c => c.Settings.TroubleshootingLog = value);
        }
    }

    partial void OnThemeIndexChanged(int value)
    {
        if (_loading || value < 0)
        {
            return;
        }

        var theme = (AppTheme)value;
        App.Window?.ApplyTheme(theme);
        _config.Update(c => c.Settings.Theme = theme, reloadAgent: false);
    }

    public void OpenSettingsFolder()
    {
        var folder = _config.Folder;
        try
        {
            Directory.CreateDirectory(folder);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // It can't be made. Show the folder it would be in.
            folder = Path.GetDirectoryName(folder)!;
        }

        ShellLauncher.Open(folder);
    }
}
