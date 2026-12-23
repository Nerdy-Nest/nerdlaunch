using NerdLaunch.Core;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Windows;

/// <summary>
/// The only things the settings app can ask the agent to do. None of them can
/// run an action.
/// </summary>
public enum AgentCommand
{
    /// <summary>Read config.json again (after the settings app saved it).</summary>
    Reload,

    /// <summary>Unregister every hotkey for a moment, so the settings app can record one.</summary>
    Suspend,

    /// <summary>Register them again after <see cref="Suspend"/>.</summary>
    Resume,
}

/// <summary>
/// How the settings app talks to the agent: registered window messages posted
/// to the agent's hidden window.
/// </summary>
public static class AgentMessages
{
    /// <summary>
    /// The window class of the agent's hidden window. The installer looks for an
    /// installed copy's by name.
    /// </summary>
    public static string WindowClassName { get; } = "NerdLaunch.Agent" + AppInfo.InstanceSuffix;

    public static uint ReloadMessage { get; } = RegisterWindowMessageW("NerdyNest.NerdLaunch.Reload");

    public static uint SuspendMessage { get; } = RegisterWindowMessageW("NerdyNest.NerdLaunch.Suspend");

    public static uint ResumeMessage { get; } = RegisterWindowMessageW("NerdyNest.NerdLaunch.Resume");

    public static bool IsAgentRunning() => FindAgentWindow() != 0;

    /// <summary>
    /// The agent's process id, or 0 if it isn't running.
    /// </summary>
    public static unsafe int GetAgentProcessId()
    {
        uint processId = 0;
        var window = FindAgentWindow();
        if (window != 0)
        {
            _ = GetWindowThreadProcessId(window, &processId);
        }

        return (int)processId;
    }

    /// <summary>
    /// Posts <paramref name="command"/> to the agent. Returns false if the agent isn't running.
    /// </summary>
    public static bool Send(AgentCommand command)
    {
        var window = FindAgentWindow();
        var message = command switch
        {
            AgentCommand.Reload => ReloadMessage,
            AgentCommand.Suspend => SuspendMessage,
            AgentCommand.Resume => ResumeMessage,
            _ => throw new ArgumentOutOfRangeException(nameof(command)),
        };

        return window != 0 && PostMessageW(window, message, 0, 0);
    }

    private static nint FindAgentWindow() => FindWindowW(WindowClassName, null);
}
