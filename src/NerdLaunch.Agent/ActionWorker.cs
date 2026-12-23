using NerdLaunch.Core.Config;
using NerdLaunch.Core.Logging;
using NerdLaunch.Core.Status;
using NerdLaunch.Windows;
using static NerdLaunch.Windows.Interop.Ole32;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Agent;

/// <summary>
/// One action to run, and once it has run, how it went.
/// </summary>
internal sealed class Launch(Guid bindingId, string name, LaunchAction action)
{
    public Guid BindingId { get; } = bindingId;

    public string Name { get; } = name;

    public LaunchAction Action { get; } = action;

    /// <summary>Null when it worked. Set by the worker thread.</summary>
    public ActionError? Error { get; set; }
}

/// <summary>
/// Runs actions on a thread of their own, one at a time, so a slow launch (a
/// UAC prompt, a network folder that doesn't answer) never holds up the
/// message loop: the tray and the other hotkeys keep working. When an action
/// has run, the worker posts <see cref="DoneMessage"/> to the agent's window,
/// and the agent collects it with <see cref="TakeFinished"/> on its own thread.
/// </summary>
internal sealed class ActionWorker : IDisposable
{
    public const uint DoneMessage = WM_APP + 2;

    private readonly nint _hwnd;
    private readonly TroubleshootingLog _log;
    private readonly object _lock = new();
    private readonly Queue<Launch> _waiting = new();
    private readonly Queue<Launch> _finished = new();
    private bool _stopping;

    public ActionWorker(nint hwnd, TroubleshootingLog log)
    {
        _hwnd = hwnd;
        _log = log;

        // A background thread, so quitting never waits for a launch that is stuck.
        var thread = new Thread(Work) { IsBackground = true, Name = "Actions" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public void Run(Launch launch)
    {
        lock (_lock)
        {
            _waiting.Enqueue(launch);
            Monitor.Pulse(_lock);
        }
    }

    /// <summary>
    /// The actions that have run since the last call. Called on the agent's thread.
    /// </summary>
    public List<Launch> TakeFinished()
    {
        lock (_lock)
        {
            var finished = _finished.ToList();
            _finished.Clear();
            return finished;
        }
    }

    /// <summary>
    /// Stops taking new actions. Doesn't wait for one that is running.
    /// </summary>
    public void Dispose()
    {
        lock (_lock)
        {
            _stopping = true;
            _waiting.Clear();
            Monitor.Pulse(_lock);
        }
    }

    private void Work()
    {
        // ShellExecuteEx and shell shortcuts need COM on this thread, as on the
        // main thread (see Program). "Already initialised" is fine.
        _ = CoInitializeEx(0, COINIT_APARTMENTTHREADED | COINIT_DISABLE_OLE1DDE);

        while (true)
        {
            Launch launch;
            lock (_lock)
            {
                while (_waiting.Count == 0 && !_stopping)
                {
                    Monitor.Wait(_lock);
                }

                if (_stopping)
                {
                    return;
                }

                launch = _waiting.Dequeue();
            }

            try
            {
                launch.Error = ActionRunner.Run(launch.Action);
            }
            catch (Exception ex)
            {
                // Uncaught, this would end the agent. Report it like any other failure.
                _log.UnexpectedError(ex);
                launch.Error = new ActionError { Kind = ActionErrorKind.Other, ErrorCode = ex.HResult, At = DateTimeOffset.UtcNow };
            }

            lock (_lock)
            {
                _finished.Enqueue(launch);
            }

            PostMessageW(_hwnd, DoneMessage, 0, 0);
        }
    }
}
