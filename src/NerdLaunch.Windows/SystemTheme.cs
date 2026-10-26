using Microsoft.Win32;

namespace NerdLaunch.Windows;

public static class SystemTheme
{
    private const string PersonalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";

    /// <summary>
    /// The lParam text of the WM_SETTINGCHANGE that Windows sends when the theme changes.
    /// </summary>
    public const string ChangedMessage = "ImmersiveColorSet";

    /// <summary>
    /// True when the taskbar (the "Windows mode", not the app mode) is light.
    /// Defaults to dark, which is also the Windows default for the taskbar.
    /// </summary>
    public static bool TaskbarUsesLightTheme()
    {
        using var key = Registry.CurrentUser.OpenSubKey(PersonalizeKey);
        return key?.GetValue("SystemUsesLightTheme") is int value && value != 0;
    }
}
