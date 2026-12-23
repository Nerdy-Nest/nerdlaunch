using NerdLaunch.Core.Config;
using NerdLaunch.Core.Logging;
using NerdLaunch.Core.Status;
using NerdLaunch.Windows;
using static NerdLaunch.Windows.Interop.Kernel32;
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
/// <remarks>
/// The thread is a COM single-threaded apartment, which must pump messages
/// for the shell to finish what ShellExecuteEx starts (Store apps don't open
/// otherwise), so it waits for work in a message loop of its own.
/// </remarks>
internal sealed unsafe class ActionWorker : IDisposable
{
    public const uint DoneMessage = WM_APP + 2;

    // Posted to the worker thread itself: "there is work waiting" (or "stop").
    private const uint WakeMessage = WM_APP + 1;

    private readonly nint _hwnd;
    private readonly TroubleshootingLog _log;
    private readonly object _lock = new();
    private readonly Queue<Launch> _waiting = new();
    private readonly Queue<Launch> _finished = new();
    private uint _threadId;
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
        uint threadId;
        lock (_lock)
        {
            _waiting.Enqueue(launch);
            threadId = _threadId;
        }

        // Before the thread is ready (0), it takes whatever is waiting once it is.
        if (threadId != 0)
        {
            PostThreadMessageW(threadId, WakeMessage, 0, 0);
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
        uint threadId;
        lock (_lock)
        {
            _stopping = true;
            _waiting.Clear();
            threadId = _threadId;
        }

        if (threadId != 0)
        {
            PostThreadMessageW(threadId, WakeMessage, 0, 0);
        }
    }

    private void Work()
    {
        // ShellExecuteEx and shell shortcuts need COM on this thread, as on the
        // main thread (see Program). "Already initialised" is fine.
        _ = CoInitializeEx(0, COINIT_APARTMENTTHREADED | COINIT_DISABLE_OLE1DDE);

        // Gives the thread its message queue, so messages can be posted to it.
        MSG message;
        PeekMessageW(&message, 0, 0, 0, PM_NOREMOVE);
        lock (_lock)
        {
            _threadId = GetCurrentThreadId();
        }

        // Wake messages can be lost to a modal loop inside ShellExecuteEx, so
        // after each wake-up the worker runs everything that is waiting.
        RunWaiting();
        while (!IsStopping() && GetMessageW(&message, 0, 0, 0) > 0)
        {
            if (message.message == WakeMessage)
            {
                RunWaiting();
            }
            else
            {
                TranslateMessage(&message);
                DispatchMessageW(&message);
            }
        }
    }

    private void RunWaiting()
    {
        while (TakeWaiting() is { } launch)
        {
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

    private Launch? TakeWaiting()
    {
        lock (_lock)
        {
            return !_stopping && _waiting.Count > 0 ? _waiting.Dequeue() : null;
        }
    }

    private bool IsStopping()
    {
        lock (_lock)
        {
            return _stopping;
        }
    }
}
