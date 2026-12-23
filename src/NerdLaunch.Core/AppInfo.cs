using System.Security.Cryptography;
using System.Text;

namespace NerdLaunch.Core;

/// <summary>
/// Names and locations shared by the agent and the settings app.
/// </summary>
public static class AppInfo
{
    public const string Name = "NerdLaunch";

    /// <summary>The tray agent. It sits in the install folder itself.</summary>
    public const string AgentExeName = "NerdLaunch.exe";

    /// <summary>The settings window. It sits in <see cref="AppFolderName"/>.</summary>
    public const string SettingsExeName = "NerdLaunch.Settings.exe";

    /// <summary>
    /// The folder inside the install folder that holds the settings app, the
    /// files it needs and the tray icons, so that people see only NerdLaunch.exe.
    /// </summary>
    public const string AppFolderName = "App";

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
    /// The file that makes a copy portable, next to NerdLaunch.exe. Only the
    /// portable zip has it. What it says doesn't matter, only that it's there.
    /// </summary>
    public const string PortableMarkerFileName = "portable.txt";

    /// <summary>The settings folder of a portable copy, next to NerdLaunch.exe.</summary>
    public const string PortableFolderName = "Data";

    /// <summary>
    /// The folder NerdLaunch.exe is in. The same for both programs, although the
    /// settings app runs from the App folder inside it. (Must stay above the
    /// properties below, which are worked out from it.)
    /// </summary>
    public static string InstallFolder { get; } = InstallFolderFor(AppContext.BaseDirectory);

    public static string AgentExePath { get; } = AgentExePathIn(InstallFolder);

    public static string SettingsExePath { get; } = SettingsExePathIn(InstallFolder);

    /// <summary>
    /// True when this copy keeps its settings next to NerdLaunch.exe. Decided once,
    /// when the program starts, so it can't change while running.
    /// </summary>
    public static bool IsPortable { get; } = IsPortableIn(InstallFolder);

    /// <summary>
    /// The full path of the folder everything NerdLaunch writes goes in.
    /// </summary>
    public static string SettingsFolder { get; } = SettingsFolderFor(InstallFolder, IsPortable);

    /// <summary>
    /// Added to the names the agent and the settings app find each other by.
    /// Empty for an installed copy. A portable copy has its own, so it never
    /// talks to an installed copy or a portable one in another folder, whose
    /// settings are different.
    /// </summary>
    public static string InstanceSuffix { get; } = InstanceSuffixFor(InstallFolder, IsPortable);

    /// <summary>
    /// The install folder of a program that runs from <paramref name="programFolder"/>.
    /// The folder with NerdLaunch.exe in it is always the install folder, even if
    /// someone named it App. In a developer's build output the two programs aren't
    /// together, and each folder counts as its own.
    /// </summary>
    public static string InstallFolderFor(string programFolder)
    {
        var folder = Path.TrimEndingDirectorySeparator(programFolder);
        var isAppFolder = Path.GetFileName(folder).Equals(AppFolderName, StringComparison.OrdinalIgnoreCase)
            && !File.Exists(AgentExePathIn(folder));

        return isAppFolder ? Path.GetDirectoryName(folder) ?? folder : folder;
    }

    public static string AgentExePathIn(string installFolder) => Path.Combine(installFolder, AgentExeName);

    public static string SettingsExePathIn(string installFolder) =>
        Path.Combine(installFolder, AppFolderName, SettingsExeName);

    public static bool IsPortableIn(string installFolder) =>
        File.Exists(Path.Combine(installFolder, PortableMarkerFileName));

    public static string SettingsFolderFor(string installFolder, bool portable) => portable
        ? Path.Combine(installFolder, PortableFolderName)
        : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), SettingsFolderRelativePath);

    public static string InstanceSuffixFor(string installFolder, bool portable)
    {
        if (!portable)
        {
            return "";
        }

        // A hash, because window class and mutex names can't be as long as a path.
        var folder = Path.TrimEndingDirectorySeparator(installFolder).ToUpperInvariant();
        return "." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(folder)))[..16];
    }
}
