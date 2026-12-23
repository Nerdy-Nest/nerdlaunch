using System.ComponentModel;
using System.Diagnostics;
using Microsoft.UI.Dispatching;
using NerdLaunch.Core;
using NerdLaunch.Windows;

namespace NerdLaunch.Settings.Services;

/// <summary>
/// Says when the agent's state may have changed, without asking over and over:
/// Windows reports each write of status.json (the agent writes it when it
/// starts and whenever its keys change), and the end of the agent's process,
/// whether it quit or crashed. Nothing runs in between.
/// Create and use it on the UI thread.
/// </summary>
internal sealed partial class AgentWatcher : IDisposable
{
    // One write can bring several events, and starting to record a shortcut can
    // bring several writes. Wait for them to settle.
    private static readonly TimeSpan s_settleTime = TimeSpan.FromMilliseconds(50);

    private readonly DispatcherQueue _dispatcher;
    private readonly DispatcherQueueTimer _settle;
    private readonly FileSystemWatcher? _files;
    private Process? _agent;

    public AgentWatcher(DispatcherQueue dispatcher)
    {
        _dispatcher = dispatcher;
        _settle = dispatcher.CreateTimer();
        _settle.Interval = s_settleTime;
        _settle.IsRepeating = false;
        _settle.Tick += (_, _) => Check();

        try
        {
            // On a first run the folder may not be there yet.
            Directory.CreateDirectory(AppInfo.SettingsFolder);

            _files = new FileSystemWatcher(AppInfo.SettingsFolder, AppInfo.StatusFileName)
            {
                NotifyFilter = NotifyFilters.FileName | NotifyFilters.LastWrite,
            };

            // The agent writes a .tmp file and renames it over status.json.
            _files.Renamed += OnFileEvent;
            _files.Created += OnFileEvent;
            _files.Changed += OnFileEvent;
            _files.Error += (_, _) => CheckSoon();
            _files.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Can't watch this folder. Check still runs when the window is activated.
        }
    }

    /// <summary>Raised on the UI thread by <see cref="Check"/>.</summary>
    public event EventHandler? Changed;

    /// <summary>
    /// Finds the agent if it has started, so its end is noticed, and raises <see cref="Changed"/>.
    /// </summary>
    public void Check()
    {
        WatchAgentProcess();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Dispose()
    {
        _settle.Stop();
        _files?.Dispose();
        _agent?.Dispose();
    }

    private void OnFileEvent(object sender, FileSystemEventArgs e) => CheckSoon();

    // The events arrive on other threads. Once the window has closed this does nothing.
    // A lambda, not _settle.Start itself: WinRT can't pass on a delegate to its own object's method.
    private void CheckSoon() => _dispatcher.TryEnqueue(() => _settle.Start());

    private void WatchAgentProcess()
    {
        var id = AgentMessages.GetAgentProcessId();
        if (id == 0 || (_agent is { HasExited: false } && _agent.Id == id))
        {
            return;
        }

        _agent?.Dispose();
        _agent = null;
        try
        {
            _agent = Process.GetProcessById(id);
            _agent.Exited += (_, _) => CheckSoon();
            _agent.EnableRaisingEvents = true;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            // It ended just now; the check that follows finds it isn't running.
        }
    }
}
