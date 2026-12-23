namespace NerdLaunch.Core;

/// <summary>
/// Names and locations shared by the agent and the settings app.
/// </summary>
public static class AppInfo
{
    public const string Name = "NerdLaunch";

    public const string ConfigFileName = "config.json";

    public const string StatusFileName = "status.json";

    /// <summary>Only written when the troubleshooting log is turned on.</summary>
    public const string LogFileName = "troubleshooting.log";

    /// <summary>
    /// The settings folder, relative to the user's roaming app data folder
    /// (%APPDATA% on Windows).
    /// </summary>
    public static readonly string SettingsFolderRelativePath = Path.Combine("NerdyNest", "NerdLaunch");

    /// <summary>
    /// The full path of the settings folder for the current user.
    /// </summary>
    public static string SettingsFolder =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFolderRelativePath);
}
