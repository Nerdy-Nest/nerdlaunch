using System.Globalization;
using System.Text;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Status;

namespace NerdLaunch.Core.Logging;

/// <summary>
/// The optional troubleshooting log in the settings folder ("Write a
/// troubleshooting log", off by default). It records only kinds of things and
/// error codes: every method takes enum values and numbers, never text, so no
/// path, argument, web address or name can reach the file. When the next line
/// would take it past <see cref="MaxSizeBytes"/>, it starts over.
/// Safe to use from any thread, and never throws: the log must not break the app.
/// </summary>
public sealed class TroubleshootingLog
{
    public const long MaxSizeBytes = 1024 * 1024;

    private readonly Lock _lock = new();
    private readonly TimeProvider _time;
    private bool _enabled;

    public TroubleshootingLog(string folder, TimeProvider? time = null)
    {
        Folder = folder;
        _time = time ?? TimeProvider.System;
    }

    public string Folder { get; }

    public string LogPath => Path.Combine(Folder, AppInfo.LogFileName);

    /// <summary>
    /// Off until turned on. Nothing is written while it is off.
    /// </summary>
    public bool Enabled
    {
        get
        {
            lock (_lock)
            {
                return _enabled;
            }
        }

        set
        {
            lock (_lock)
            {
                _enabled = value;
            }
        }
    }

    public void ActionFailed(ActionType type, ActionErrorKind kind, int? errorCode) =>
        Write(Line($"action-failed type={type} kind={kind}{Code(errorCode)}"));

    public void HotkeyFailed(HotkeyState state, int? errorCode) =>
        Write(Line($"hotkey-failed state={state}{Code(errorCode)}"));

    public void ConfigNotLoaded(ConfigLoadStatus status) =>
        Write(Line($"config-not-loaded status={status}"));

    /// <summary>A value in config.json that can't be used, such as a website that isn't http or https.</summary>
    public void ConfigProblemFound(ConfigProblemKind kind) =>
        Write(Line($"config-problem kind={kind}"));

    /// <summary>
    /// Records the exception's type and HResult only. Its message isn't
    /// recorded, because messages can contain paths.
    /// </summary>
    public void UnexpectedError(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);
        Write(Line($"unexpected-error type={exception.GetType().FullName} hresult=0x{exception.HResult:X8}"));
    }

    private static string Line(FormattableString text) => text.ToString(CultureInfo.InvariantCulture);

    private static string Code(int? errorCode) =>
        errorCode is { } code ? string.Create(CultureInfo.InvariantCulture, $" code={code}") : "";

    private void Write(string message)
    {
        lock (_lock)
        {
            if (!_enabled)
            {
                return;
            }

            var stamp = _time.GetLocalNow().ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture);
            var bytes = Encoding.UTF8.GetBytes($"{stamp} {message}{Environment.NewLine}");

            try
            {
                Directory.CreateDirectory(Folder);
                var file = new FileInfo(LogPath);
                var startOver = file.Exists && file.Length + bytes.Length > MaxSizeBytes;
                using var stream = new FileStream(LogPath, startOver ? FileMode.Create : FileMode.Append, FileAccess.Write, FileShare.Read);
                stream.Write(bytes);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                // Can't be written right now; the line is lost, and that's all.
            }
        }
    }
}
