using System.Security.Cryptography;
using System.Text;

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
    /// The file that makes a copy portable, next to the programs. Only the
    /// portable zip has it. What it says doesn't matter, only that it's there.
    /// </summary>
    public const string PortableMarkerFileName = "portable.txt";

    /// <summary>The settings folder of a portable copy, next to the programs.</summary>
    public const string PortableFolderName = "Data";

    /// <summary>
    /// True when this copy keeps its settings next to the programs. Decided once,
    /// when the program starts, so it can't change while running.
    /// </summary>
    public static bool IsPortable { get; } = IsPortableIn(AppContext.BaseDirectory);

    /// <summary>
    /// The full path of the folder everything NerdLaunch writes goes in.
    /// </summary>
    public static string SettingsFolder { get; } = SettingsFolderFor(AppContext.BaseDirectory, IsPortable);

    /// <summary>
    /// Added to the names the agent and the settings app find each other by.
    /// Empty for an installed copy. A portable copy has its own, so it never
    /// talks to an installed copy or a portable one in another folder, whose
    /// settings are different.
    /// </summary>
    public static string InstanceSuffix { get; } = InstanceSuffixFor(AppContext.BaseDirectory, IsPortable);

    public static bool IsPortableIn(string programFolder) =>
        File.Exists(Path.Combine(programFolder, PortableMarkerFileName));

    public static string SettingsFolderFor(string programFolder, bool portable) => portable
        ? Path.Combine(programFolder, PortableFolderName)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFolderRelativePath);

    public static string InstanceSuffixFor(string programFolder, bool portable)
    {
        if (!portable)
        {
            return "";
        }

        // A hash, because window class and mutex names can't be as long as a path.
        var folder = Path.TrimEndingDirectorySeparator(programFolder).ToUpperInvariant();
        return "." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(folder)))[..16];
    }
}
