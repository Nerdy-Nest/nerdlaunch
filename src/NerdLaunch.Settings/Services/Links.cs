namespace NerdLaunch.Settings.Services;

/// <summary>
/// Web pages the app links to. They open in the default browser; the app
/// itself never connects to them.
/// </summary>
internal static class Links
{
    public static readonly Uri CustomDrive = new("https://custom-drive.nerdy-nest.com");

    public static readonly Uri Repository = new("https://github.com/Nerdy-Nest/nerdlaunch");

    public static readonly Uri Licence = new("https://github.com/Nerdy-Nest/nerdlaunch/blob/main/LICENSE");
}
