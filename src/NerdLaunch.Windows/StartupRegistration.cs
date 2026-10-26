using Microsoft.Win32;

namespace NerdLaunch.Windows;

/// <summary>
/// "Start with Windows": a value under the current user's Run key that starts
/// the agent (never the settings app) at sign-in. No admin rights needed.
/// </summary>
public static class StartupRegistration
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string ValueName = "NerdLaunch";

    public static bool IsEnabled()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue(ValueName) is string;
    }

    /// <summary>
    /// Starts <paramref name="agentExePath"/> at sign-in. Called again after the
    /// app moves, it updates the path.
    /// </summary>
    public static void Enable(string agentExePath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        key.SetValue(ValueName, $"\"{agentExePath}\"", RegistryValueKind.String);
    }

    public static void Disable()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
        key?.DeleteValue(ValueName, throwOnMissingValue: false);
    }
}
