namespace NerdLaunch.Agent;

/// <summary>
/// Every user-facing string in the agent. The agent has no UI framework, so it
/// can't use .resw like the settings app; this is the one place to translate it.
/// </summary>
internal static class AgentStrings
{
    public const string AppName = "NerdLaunch";

    public const string OpenSettings = "Open settings";

    public const string Quit = "Quit";

    public const string RunningElevated =
        "NerdLaunch doesn't run as administrator, so the apps it opens never get administrator rights by accident.\n\n" +
        "Start it again without \"Run as administrator\".";

    public const string SettingsAppMissing =
        "The NerdLaunch settings app couldn't be found. Reinstalling NerdLaunch will fix this.";
}
