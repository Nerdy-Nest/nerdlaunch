using System.Runtime.InteropServices;
using NerdLaunch.Core.Shortcuts;
using NerdLaunch.Windows.Interop;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Windows;

/// <summary>
/// Global hotkeys through RegisterHotKey: Windows tells the window only about
/// the combinations registered here, never about other typing.
/// </summary>
public static class Hotkeys
{
    /// <summary>
    /// Registers <paramref name="shortcut"/> so <paramref name="hwnd"/> receives
    /// WM_HOTKEY with <paramref name="id"/>. Holding the key down doesn't repeat it.
    /// Returns 0 on success, or the Win32 error code.
    /// </summary>
    public static int Register(nint hwnd, int id, Shortcut shortcut)
    {
        ArgumentNullException.ThrowIfNull(shortcut);

        if (!VirtualKeys.TryGetCode(shortcut.Key, out var code))
        {
            return Win32Errors.ERROR_INVALID_PARAMETER;
        }

        var modifiers = VirtualKeys.ToHotkeyModifiers(shortcut.Modifiers) | MOD_NOREPEAT;
        return RegisterHotKey(hwnd, id, modifiers, code) ? 0 : Marshal.GetLastPInvokeError();
    }

    public static void Unregister(nint hwnd, int id) => UnregisterHotKey(hwnd, id);
}
