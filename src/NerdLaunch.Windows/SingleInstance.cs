namespace NerdLaunch.Windows;

/// <summary>
/// Holds a named mutex for the life of the process, so a second copy can tell
/// that one is already running.
/// </summary>
public sealed class SingleInstance : IDisposable
{
    private readonly Mutex _mutex;

    private SingleInstance(Mutex mutex)
    {
        _mutex = mutex;
    }

    /// <summary>
    /// Returns null if another process already holds <paramref name="name"/>.
    /// The name should start with "Local\" so it is per user session.
    /// </summary>
    public static SingleInstance? TryAcquire(string name)
    {
        var mutex = new Mutex(initiallyOwned: true, name, out var createdNew);
        if (!createdNew)
        {
            mutex.Dispose();
            return null;
        }

        return new SingleInstance(mutex);
    }

    public void Dispose()
    {
        _mutex.ReleaseMutex();
        _mutex.Dispose();
    }
}
