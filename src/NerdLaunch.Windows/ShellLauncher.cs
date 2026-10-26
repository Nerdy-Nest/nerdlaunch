using System.Runtime.InteropServices;
using static NerdLaunch.Windows.Interop.Shell32;

namespace NerdLaunch.Windows;

/// <summary>
/// Opens things the same way Explorer does, through ShellExecuteEx.
/// </summary>
public static unsafe class ShellLauncher
{
    /// <summary>
    /// Opens <paramref name="file"/>. Returns 0 on success, or the Win32 error code.
    /// </summary>
    public static int Open(string file)
    {
        fixed (char* filePtr = file)
        {
            var info = new SHELLEXECUTEINFOW
            {
                cbSize = (uint)sizeof(SHELLEXECUTEINFOW),
                fMask = SEE_MASK_NOASYNC,
                lpFile = filePtr,
                nShow = SW_SHOWNORMAL,
            };

            return ShellExecuteExW(&info) ? 0 : Marshal.GetLastPInvokeError();
        }
    }
}
