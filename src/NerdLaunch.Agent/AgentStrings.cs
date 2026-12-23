namespace NerdLaunch.Agent;

/// <summary>
/// Every user-facing string in the agent. The agent has no UI framework, so it
/// can't use .resw like the settings app; this is the one place to translate it.
/// Texts with {0} are format strings.
/// </summary>
internal static class AgentStrings
{
    public const string AppName = "NerdLaunch";

    // Tray menu

    public const string OpenSettings = "Open settings";

    public const string PauseAll = "Pause all hotkeys";

    public const string ResumeAll = "Resume hotkeys";

    public const string Quit = "Quit";

    // Tray tooltip

    public const string TooltipPaused = "NerdLaunch: paused";

    public const string TooltipNoKeys = "NerdLaunch: no keys set up";

    public const string TooltipOneKey = "NerdLaunch: 1 key active";

    public const string TooltipKeys = "NerdLaunch: {0} keys active";

    /// <summary>Added for a portable copy, to tell it from an installed one.</summary>
    public const string TooltipPortable = "{0} (portable)";

    // Notifications when an action fails

    public const string ActionFailedTitle = "{0} didn't open";

    public const string ActionNotFound = "The file, folder or app couldn't be found. It may have been moved or deleted.";

    public const string ActionCancelled = "Administrator permission wasn't given.";

    public const string ActionNoAssociation = "No app is set to open this kind of file.";

    public const string ActionAccessDenied = "Windows didn't allow it to open.";

    public const string ActionInvalidBinding = "This key's settings aren't valid. Open NerdLaunch to fix them.";

    public const string ActionOther = "Windows reported error {0}.";

    // Notifications about settings and keys

    public const string ConfigInvalidTitle = "Your NerdLaunch settings couldn't be read";

    public const string ConfigInvalid = "NerdLaunch started with no keys. The unreadable file was kept as {0}.";

    public const string ConfigNewerTitle = "Settings from a newer NerdLaunch";

    public const string ConfigNewer = "Your keys work, but changes can't be saved until NerdLaunch is updated.";

    public const string ConfigUnreadableTitle = "NerdLaunch couldn't open its settings";

    public const string ConfigUnreadable = "No keys are set up for now. Quit NerdLaunch and start it again to retry.";

    public const string ConfigUnreadableKeptKeys = "Your keys keep working as they were. NerdLaunch reads its settings again after your next change, or when it starts.";

    public const string KeysInUseTitle = "Some keys aren't available";

    public const string OneKeyInUse = "1 key is already used by another app. Open NerdLaunch to see which.";

    public const string KeysInUse = "{0} keys are already used by other apps. Open NerdLaunch to see which.";

    public const string CantWriteTitle = "NerdLaunch can't save anything here";

    public const string CantWrite = "Its folder can't be written to. Move the NerdLaunch folder somewhere you can change files, such as Documents.";

    // Message boxes

    public const string RunningElevated =
        "NerdLaunch doesn't run as administrator, so the apps it opens never get administrator rights by accident.\n\n" +
        "Start it again without \"Run as administrator\".";

    public const string SettingsAppMissing =
        "The NerdLaunch settings app couldn't be found.\n\n" +
        "If you started NerdLaunch from inside a zip file, extract the whole zip first. Otherwise, installing NerdLaunch again will fix this.";
}
