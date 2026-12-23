using NerdLaunch.Core;
using NerdLaunch.Windows;
using static NerdLaunch.Windows.Interop.Shell32;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Agent;

/// <summary>
/// The notification area icon. Picks the light or dark icon to match the taskbar,
/// at the size for the current DPI, with a paused variant.
/// </summary>
internal sealed unsafe class TrayIcon : IDisposable
{
    private const uint Id = 1;

    private readonly nint _hwnd;
    private readonly uint _callbackMessage;
    private nint _icon;
    private bool _paused;
    private string _tooltip = AgentStrings.AppName;

    public TrayIcon(nint hwnd, uint callbackMessage)
    {
        _hwnd = hwnd;
        _callbackMessage = callbackMessage;
    }

    /// <summary>
    /// Adds the icon. Also called after Explorer restarts, which removes every tray icon.
    /// </summary>
    public void Add()
    {
        var oldIcon = _icon;
        _icon = LoadIcon();

        var data = CreateData(NIF_MESSAGE | NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        Shell_NotifyIconW(NIM_ADD, &data);

        // Version 4 reports clicks as NIN_SELECT / WM_CONTEXTMENU with the position in wParam.
        data.uVersion = NOTIFYICON_VERSION_4;
        Shell_NotifyIconW(NIM_SETVERSION, &data);

        DestroyIconIfSet(oldIcon);
    }

    /// <summary>
    /// Reloads the icon after a theme or DPI change.
    /// </summary>
    public void Refresh()
    {
        var oldIcon = _icon;
        _icon = LoadIcon();

        var data = CreateData(NIF_ICON);
        Shell_NotifyIconW(NIM_MODIFY, &data);

        DestroyIconIfSet(oldIcon);
    }

    /// <summary>
    /// Shows whether hotkeys are paused, in the icon and the tooltip.
    /// </summary>
    public void SetState(bool paused, string tooltip)
    {
        var iconChanged = paused != _paused;
        _paused = paused;
        _tooltip = tooltip;

        var oldIcon = _icon;
        if (iconChanged)
        {
            _icon = LoadIcon();
        }

        var data = CreateData(NIF_ICON | NIF_TIP | NIF_SHOWTIP);
        Shell_NotifyIconW(NIM_MODIFY, &data);

        if (iconChanged)
        {
            DestroyIconIfSet(oldIcon);
        }
    }

    /// <summary>
    /// Shows a quiet Windows notification (no sound, and held back during Focus or quiet hours).
    /// </summary>
    public void Notify(string title, string text)
    {
        var data = CreateData(NIF_INFO);
        data.dwInfoFlags = NIIF_WARNING | NIIF_NOSOUND | NIIF_RESPECT_QUIET_TIME;
        Copy(title, data.szInfoTitle, 64);
        Copy(text, data.szInfo, 256);
        Shell_NotifyIconW(NIM_MODIFY, &data);
    }

    public void Dispose()
    {
        var data = CreateData(0);
        Shell_NotifyIconW(NIM_DELETE, &data);

        DestroyIconIfSet(_icon);
        _icon = 0;
    }

    private nint LoadIcon()
    {
        // "light" icons have dark strokes, for a light taskbar.
        var theme = SystemTheme.TaskbarUsesLightTheme() ? "light" : "dark";
        var fileName = _paused ? $"nerdlaunch-tray-{theme}-paused.ico" : $"nerdlaunch-tray-{theme}.ico";
        var path = Path.Combine(AppInfo.InstallFolder, AppInfo.AppFolderName, "Assets", fileName);
        var size = GetSystemMetricsForDpi(SM_CXSMICON, GetDpiForWindow(_hwnd));

        return LoadImageW(0, path, IMAGE_ICON, size, size, LR_LOADFROMFILE);
    }

    private NOTIFYICONDATAW CreateData(uint flags)
    {
        var data = new NOTIFYICONDATAW
        {
            cbSize = (uint)sizeof(NOTIFYICONDATAW),
            hWnd = _hwnd,
            uID = Id,
            uFlags = flags,
            uCallbackMessage = _callbackMessage,
            hIcon = _icon,
        };
        Copy(_tooltip, data.szTip, 128);
        return data;
    }

    /// <summary>
    /// Copies <paramref name="text"/> into a fixed-size, null-terminated buffer, cutting it short if needed.
    /// </summary>
    private static void Copy(string text, char* buffer, int capacity)
    {
        var length = Math.Min(text.Length, capacity - 1);
        text.AsSpan(0, length).CopyTo(new Span<char>(buffer, capacity));
        buffer[length] = '\0';
    }

    // The shell keeps its own copy of the icon, so ours can go once the call returns.
    private static void DestroyIconIfSet(nint icon)
    {
        if (icon != 0)
        {
            DestroyIcon(icon);
        }
    }
}
