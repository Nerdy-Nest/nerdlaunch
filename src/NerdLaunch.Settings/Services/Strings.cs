using System.Globalization;
using Microsoft.Windows.ApplicationModel.Resources;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Shortcuts;
using NerdLaunch.Core.Status;

namespace NerdLaunch.Settings.Services;

/// <summary>
/// Text from Strings/en-US/Resources.resw for use in code. XAML uses x:Uid instead.
/// </summary>
internal static class Strings
{
    private static readonly ResourceLoader s_loader = new();

    public static string Get(string key) => s_loader.GetString(key);

    public static string Format(string key, params object?[] args) =>
        string.Format(CultureInfo.CurrentCulture, Get(key), args);

    /// <summary>
    /// "Control plus Alt plus F13", for screen readers.
    /// </summary>
    public static string Speak(Shortcut shortcut)
    {
        var parts = Shortcut.ModifierOrder
            .Where(m => shortcut.Modifiers.HasFlag(m))
            .Select(m => Get($"Speech_{m}"))
            .Append(shortcut.Key);
        return string.Join(Get("Speech_Joiner"), parts);
    }

    public static string Describe(ConfigProblemKind kind) => kind switch
    {
        ConfigProblemKind.UnsupportedKey => Get("Problem_UnsupportedKey"),
        ConfigProblemKind.MissingTarget => Get("Problem_MissingTarget"),
        ConfigProblemKind.NotWebAddress => Get("Problem_NotWebAddress"),
        ConfigProblemKind.TooLong => Get("Problem_TooLong"),
        ConfigProblemKind.UnknownActionType => Get("Problem_UnknownActionType"),
        _ => Get("Problem_Other"),
    };

    public static string Describe(ActionError error) => error.Kind switch
    {
        ActionErrorKind.NotFound => Get("Error_NotFound"),
        ActionErrorKind.Cancelled => Get("Error_Cancelled"),
        ActionErrorKind.NoAssociation => Get("Error_NoAssociation"),
        ActionErrorKind.AccessDenied => Get("Error_AccessDenied"),
        ActionErrorKind.InvalidBinding => Get("Error_InvalidBinding"),
        _ => Format("Error_Other", error.ErrorCode ?? 0),
    };

    public static string TypeName(ActionType type) => Get($"Type_{type}");
}
