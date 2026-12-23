using Microsoft.Win32;

namespace NerdLaunch.Windows;

/// <summary>
/// "Start with Windows": a value under the current user's Run key that starts
/// the agent (never the settings app) at sign-in. No admin rights needed.
/// There is one value, so only one copy of NerdLaunch starts with Windows.
/// </summary>
public static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "NerdLaunch";

    /// <summary>
    /// True only if it starts <paramref name="agentExePath"/>, not another copy or
    /// the folder this copy was in before it moved.
    /// </summary>
    public static bool IsEnabled(string agentExePath)
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) is string command
            && command.Equals(Command(agentExePath), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Starts <paramref name="agentExePath"/> at sign-in, instead of any
    /// other copy that did.
    /// </summary>
    public static void Enable(string agentExePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.SetValue(ValueName, Command(agentExePath), RegistryValueKind.String);
    }

    /// <summary>
    /// Stops starting <paramref name="agentExePath"/> at sign-in. Leaves the value
    /// alone if it now starts another copy.
    /// </summary>
    public static void Disable(string agentExePath)
    {
        if (IsEnabled(agentExePath))
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            key?.DeleteValue(ValueName, throwOnMissingValue: false);
        }
    }

    private static string Command(string agentExePath) => $"\"{agentExePath}\"";
}
