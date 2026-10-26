using System.Runtime.InteropServices;
using static NerdLaunch.Windows.Interop.Shell32;

namespace NerdLaunch.Windows;

/// <summary>
/// Opens things the same way Explorer does, through ShellExecuteEx. There is no
/// command-string parsing anywhere: the program and its arguments are always separate.
/// </summary>
public static unsafe class ShellLauncher
{
    /// <summary>
    /// Opens <paramref name="file"/>. Returns 0 on success, or the Win32 error code.
    /// </summary>
    public static int Open(string file) => Run(file, arguments: null, workingDirectory: null, runAsAdmin: false, hideWindow: false);

    /// <summary>
    /// Runs or opens <paramref name="file"/>. Windows shows no error dialogs of
    /// its own; the caller reports the returned error. With
    /// <paramref name="runAsAdmin"/>, Windows asks through the normal UAC prompt.
    /// Returns 0 on success, or the Win32 error code.
    /// </summary>
    public static int Run(string file, string? arguments, string? workingDirectory, bool runAsAdmin, bool hideWindow)
    {
        ArgumentNullException.ThrowIfNull(file);

        var verb = runAsAdmin ? "runas" : null;
        fixed (char* filePtr = file)
        fixed (char* argumentsPtr = NullIfEmpty(arguments))
        fixed (char* directoryPtr = NullIfEmpty(workingDirectory))
        fixed (char* verbPtr = verb)
        {
            var info = new SHELLEXECUTEINFOW
            {
                cbSize = (uint)sizeof(SHELLEXECUTEINFOW),
                fMask = SEE_MASK_NOASYNC | SEE_MASK_FLAG_NO_UI,
                lpVerb = verbPtr,
                lpFile = filePtr,
                lpParameters = argumentsPtr,
                lpDirectory = directoryPtr,
                nShow = hideWindow ? SW_HIDE : SW_SHOWNORMAL,
            };

            return ShellExecuteExW(&info) ? 0 : Marshal.GetLastPInvokeError();
        }
    }

    private static string? NullIfEmpty(string? text) => string.IsNullOrWhiteSpace(text) ? null : text;
}
