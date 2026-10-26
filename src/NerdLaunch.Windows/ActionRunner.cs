using NerdLaunch.Core.Config;
using NerdLaunch.Core.Status;
using static NerdLaunch.Windows.Interop.Win32Errors;

namespace NerdLaunch.Windows;

/// <summary>
/// Runs a binding's action. Every action goes through ShellExecuteEx, the way
/// Explorer opens things; nothing is passed through a command shell.
/// </summary>
public static class ActionRunner
{
    /// <summary>
    /// Returns null on success, or what went wrong.
    /// </summary>
    public static ActionError? Run(LaunchAction action)
    {
        ArgumentNullException.ThrowIfNull(action);

        if (string.IsNullOrWhiteSpace(action.Target)
            || (action.Type == ActionType.Url && !ConfigValidator.IsWebAddress(action.Target)))
        {
            return Error(ActionErrorKind.InvalidBinding);
        }

        var result = action.Type switch
        {
            ActionType.App => RunApp(action),
            ActionType.File or ActionType.Url => ShellLauncher.Open(action.Target),
            ActionType.Command => ShellLauncher.Run(action.Target, action.Arguments, action.WorkingDirectory, action.RunAsAdmin, action.HideWindow),
            _ => ERROR_INVALID_PARAMETER,
        };

        return result == 0 ? null : Error(ToKind(result), result);
    }

    private static int RunApp(LaunchAction action)
    {
        if (action.IfRunning == IfRunning.Switch
            && AppTargets.ResolveExecutable(action.Target) is { } exePath
            && WindowSwitcher.TryActivate(exePath))
        {
            return 0;
        }

        return ShellLauncher.Run(action.Target, action.Arguments, action.WorkingDirectory, action.RunAsAdmin, hideWindow: false);
    }

    private static ActionErrorKind ToKind(int win32Error) => win32Error switch
    {
        ERROR_FILE_NOT_FOUND or ERROR_PATH_NOT_FOUND => ActionErrorKind.NotFound,
        ERROR_CANCELLED => ActionErrorKind.Cancelled,
        ERROR_NO_ASSOCIATION => ActionErrorKind.NoAssociation,
        ERROR_ACCESS_DENIED => ActionErrorKind.AccessDenied,
        ERROR_INVALID_PARAMETER => ActionErrorKind.InvalidBinding,
        _ => ActionErrorKind.Other,
    };

    private static ActionError Error(ActionErrorKind kind, int? code = null) =>
        new() { Kind = kind, ErrorCode = code, At = DateTimeOffset.UtcNow };
}
