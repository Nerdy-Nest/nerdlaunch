using System.Runtime.InteropServices;
using static NerdLaunch.Windows.Interop.Kernel32;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Windows;

/// <summary>
/// "If already open: switch to it". Finds a top-level window of a running
/// process with the same executable and brings it to the front.
/// </summary>
public static unsafe class WindowSwitcher
{
    private const long WS_EX_TOOLWINDOW = 0x80;

    /// <summary>
    /// Brings forward the frontmost main window of a process started from
    /// <paramref name="exePath"/>. A path with no folder ("notepad.exe")
    /// matches by file name. Returns false if no such window was found.
    /// </summary>
    public static bool TryActivate(string exePath)
    {
        ArgumentNullException.ThrowIfNull(exePath);

        var search = new Search(exePath);
        var handle = GCHandle.Alloc(search);
        try
        {
            EnumWindows(&OnWindow, GCHandle.ToIntPtr(handle));
        }
        finally
        {
            handle.Free();
        }

        if (search.Found == 0)
        {
            return false;
        }

        if (IsIconic(search.Found))
        {
            ShowWindow(search.Found, SW_RESTORE);
        }

        // Allowed because this process just received the hotkey the user pressed.
        // Windows grants that to the process, so it works from any of its threads.
        return SetForegroundWindow(search.Found);
    }

    // EnumWindows lists windows front to back, so the first match is the one the user saw last.
    [UnmanagedCallersOnly]
    private static int OnWindow(nint hwnd, nint state)
    {
        var search = (Search)GCHandle.FromIntPtr(state).Target!;
        if (!IsMainWindow(hwnd))
        {
            return 1;
        }

        uint processId;
        if (GetWindowThreadProcessId(hwnd, &processId) == 0 || !search.Matches(processId))
        {
            return 1;
        }

        search.Found = hwnd;
        return 0;
    }

    private static bool IsMainWindow(nint hwnd) =>
        IsWindowVisible(hwnd)
        && GetWindow(hwnd, GW_OWNER) == 0
        && (GetWindowLongPtrW(hwnd, GWL_EXSTYLE) & WS_EX_TOOLWINDOW) == 0
        && GetWindowTextLengthW(hwnd) > 0;

    private static string? GetProcessPath(uint processId)
    {
        var process = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, processId);
        if (process == 0)
        {
            return null;
        }

        try
        {
            var buffer = stackalloc char[1024];
            uint size = 1024;
            return QueryFullProcessImageNameW(process, 0, buffer, &size) ? new string(buffer, 0, (int)size) : null;
        }
        finally
        {
            CloseHandle(process);
        }
    }

    private sealed class Search(string exePath)
    {
        private readonly bool _matchFileNameOnly = Path.GetFileName(exePath) == exePath;
        private readonly string _target = Path.GetFileName(exePath) == exePath ? exePath : Path.GetFullPath(exePath);
        private readonly Dictionary<uint, bool> _checked = [];

        public nint Found { get; set; }

        public bool Matches(uint processId)
        {
            if (!_checked.TryGetValue(processId, out var matches))
            {
                var path = GetProcessPath(processId);
                var compared = _matchFileNameOnly ? Path.GetFileName(path) : path;
                matches = string.Equals(compared, _target, StringComparison.OrdinalIgnoreCase);
                _checked[processId] = matches;
            }

            return matches;
        }
    }
}
