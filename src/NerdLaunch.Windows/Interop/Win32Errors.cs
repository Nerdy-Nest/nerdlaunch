namespace NerdLaunch.Windows.Interop;

/// <summary>
/// The Win32 error codes NerdLaunch reacts to.
/// </summary>
public static class Win32Errors
{
    public const int ERROR_FILE_NOT_FOUND = 2;
    public const int ERROR_PATH_NOT_FOUND = 3;
    public const int ERROR_ACCESS_DENIED = 5;
    public const int ERROR_INVALID_PARAMETER = 87;
    public const int ERROR_NO_ASSOCIATION = 1155;
    public const int ERROR_CANCELLED = 1223;

    /// <summary>Another app (or Windows itself) already owns the hotkey.</summary>
    public const int ERROR_HOTKEY_ALREADY_REGISTERED = 1409;
}
