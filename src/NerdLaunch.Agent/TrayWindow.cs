using System.ComponentModel;
using System.Runtime.InteropServices;
using NerdLaunch.Windows;
using static NerdLaunch.Windows.Interop.Kernel32;
using static NerdLaunch.Windows.Interop.Shell32;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Agent;

/// <summary>
/// The agent's hidden window: receives hotkeys, tray clicks, the settings app's
/// messages and system notifications, and runs the message loop.
/// </summary>
internal sealed unsafe class TrayWindow : IDisposable
{
    private const uint TrayCallbackMessage = WM_APP + 1;

    private const int OpenSettingsCommand = 1;
    private const int PauseCommand = 2;
    private const int QuitCommand = 3;

    // The window procedure must be a static method for Native AOT, so it reaches
    // the agent's one window through this field.
    private static TrayWindow? s_current;

    private readonly nint _hwnd;
    private readonly uint _taskbarCreatedMessage;
    private readonly TrayIcon _icon;
    private readonly Agent _agent;

    public TrayWindow()
    {
        s_current = this;
        _taskbarCreatedMessage = RegisterWindowMessageW("TaskbarCreated");

        var instance = GetModuleHandleW(null);
        fixed (char* className = AgentMessages.WindowClassName)
        {
            var windowClass = new WNDCLASSEXW
            {
                cbSize = (uint)sizeof(WNDCLASSEXW),
                lpfnWndProc = &WndProc,
                hInstance = instance,
                lpszClassName = className,
            };

            if (RegisterClassExW(&windowClass) == 0)
            {
                throw new Win32Exception(Marshal.GetLastPInvokeError());
            }
        }

        // A hidden top-level window rather than a message-only one: only top-level
        // windows receive the TaskbarCreated broadcast sent when Explorer restarts,
        // and the settings app finds it with FindWindow.
        _hwnd = CreateWindowExW(WS_EX_TOOLWINDOW, AgentMessages.WindowClassName, AgentStrings.AppName, 0, 0, 0, 0, 0, 0, 0, instance, 0);
        if (_hwnd == 0)
        {
            throw new Win32Exception(Marshal.GetLastPInvokeError());
        }

        _icon = new TrayIcon(_hwnd, TrayCallbackMessage);
        _icon.Add();

        _agent = new Agent(_hwnd, _icon);
        _agent.Start();
    }

    /// <summary>
    /// Runs the message loop until Quit is chosen. Returns the exit code.
    /// </summary>
    public static int RunMessageLoop()
    {
        MSG message;
        while (GetMessageW(&message, 0, 0, 0) > 0)
        {
            TranslateMessage(&message);
            DispatchMessageW(&message);
        }

        return (int)message.wParam;
    }

    public void Dispose()
    {
        _agent.Dispose();
        _icon.Dispose();
        DestroyWindow(_hwnd);
        s_current = null;
    }

    [UnmanagedCallersOnly]
    private static nint WndProc(nint hwnd, uint message, nint wParam, nint lParam)
    {
        if (s_current is not { } window)
        {
            return DefWindowProcW(hwnd, message, wParam, lParam);
        }

        // An exception can't pass back into Windows: under Native AOT it ends the
        // agent, and every hotkey with it. Skip the one message instead.
        try
        {
            if (window.HandleMessage(message, wParam, lParam))
            {
                return 0;
            }
        }
        catch (Exception ex)
        {
            // The agent is null while the window is still being created.
            window._agent?.OnUnexpectedError(ex);
            return 0;
        }

        return DefWindowProcW(hwnd, message, wParam, lParam);
    }

    private bool HandleMessage(uint message, nint wParam, nint lParam)
    {
        // The settings app's messages can only reload, suspend or resume; never run an action.
        if (message == AgentMessages.ReloadMessage)
        {
            _agent.Reload();
            return true;
        }

        if (message == AgentMessages.SuspendMessage)
        {
            _agent.Suspend();
            return true;
        }

        if (message == AgentMessages.ResumeMessage)
        {
            _agent.Resume();
            return true;
        }

        if (message == TrayCallbackMessage)
        {
            HandleTrayEvent(trayEvent: (uint)(lParam & 0xFFFF), x: (short)(wParam & 0xFFFF), y: (short)((wParam >> 16) & 0xFFFF));
            return true;
        }

        if (message == _taskbarCreatedMessage)
        {
            _icon.Add();
            return true;
        }

        switch (message)
        {
            case WM_HOTKEY:
                _agent.OnHotkey((int)wParam);
                return true;
            case ActionWorker.DoneMessage:
                _agent.OnActionsDone();
                return true;
            case WM_TIMER:
                _agent.OnTimer((nuint)wParam);
                return true;

            // Asked to close (the installer, the uninstaller): quit like Quit in the menu.
            case WM_CLOSE:
                PostQuitMessage(0);
                return true;

            // Signing out, shutting down, or the installer closing apps through
            // Restart Manager: remove the tray icon now, then quit.
            case WM_ENDSESSION when wParam != 0:
                _agent.Dispose();
                _icon.Dispose();
                PostQuitMessage(0);
                return true;
            case WM_SETTINGCHANGE when lParam != 0 && Marshal.PtrToStringUni(lParam) == SystemTheme.ChangedMessage:
            case WM_DPICHANGED:
            case WM_DISPLAYCHANGE:
                _icon.Refresh();
                return true;
            default:
                return false;
        }
    }

    private void HandleTrayEvent(uint trayEvent, int x, int y)
    {
        switch (trayEvent)
        {
            case NIN_SELECT:
            case NIN_KEYSELECT:
            case NIN_BALLOONUSERCLICK:
                SettingsApp.Open();
                break;
            case WM_CONTEXTMENU:
                ShowMenu(x, y);
                break;
        }
    }

    private void ShowMenu(int x, int y)
    {
        var menu = CreatePopupMenu();
        AppendMenuW(menu, MF_STRING, OpenSettingsCommand, AgentStrings.OpenSettings);
        AppendMenuW(menu, MF_STRING, PauseCommand, _agent.IsPaused ? AgentStrings.ResumeAll : AgentStrings.PauseAll);
        AppendMenuW(menu, MF_SEPARATOR, 0, null);
        AppendMenuW(menu, MF_STRING, QuitCommand, AgentStrings.Quit);
        SetMenuDefaultItem(menu, OpenSettingsCommand, 0);

        // Without the foreground call and the WM_NULL after it, the menu doesn't
        // close when the user clicks elsewhere (a documented TrackPopupMenu quirk).
        SetForegroundWindow(_hwnd);
        var command = TrackPopupMenuEx(menu, TPM_RIGHTBUTTON | TPM_RETURNCMD | TPM_NONOTIFY, x, y, _hwnd, 0);
        PostMessageW(_hwnd, WM_NULL, 0, 0);
        DestroyMenu(menu);

        switch (command)
        {
            case OpenSettingsCommand:
                SettingsApp.Open();
                break;
            case PauseCommand:
                _agent.TogglePause();
                break;
            case QuitCommand:
                PostQuitMessage(0);
                break;
        }
    }
}
