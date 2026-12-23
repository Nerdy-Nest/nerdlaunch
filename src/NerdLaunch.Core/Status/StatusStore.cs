using System.Text;
using System.Text.Json;
using NerdLaunch.Core.Config;

namespace NerdLaunch.Core.Status;

/// <summary>
/// Reads and writes status.json. The agent writes it; the settings app reads it.
/// </summary>
public sealed class StatusStore
{
    // How long Save waits for a reader to finish: 10 tries, 20 ms apart.
    private const int MoveTries = 10;
    private static readonly TimeSpan s_moveRetryDelay = TimeSpan.FromMilliseconds(20);

    public StatusStore(string folder)
    {
        Folder = folder;
    }

    public string Folder { get; }

    public string StatusPath => Path.Combine(Folder, AppInfo.StatusFileName);

    /// <summary>
    /// Replaces status.json in one step, so a reader never sees half a file.
    /// </summary>
    public void Save(AgentStatus status)
    {
        ArgumentNullException.ThrowIfNull(status);

        Directory.CreateDirectory(Folder);
        var tempPath = StatusPath + ".tmp";
        var json = JsonSerializer.Serialize(status, NerdLaunchJsonContext.Default.AgentStatus);
        File.WriteAllText(tempPath, json + Environment.NewLine, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        MoveIntoPlace(tempPath);
    }

    /// <summary>
    /// Returns null if there is no status yet (the agent hasn't run) or it can't be read right now.
    /// </summary>
    public AgentStatus? Load()
    {
        try
        {
            return JsonSerializer.Deserialize(File.ReadAllText(StatusPath), NerdLaunchJsonContext.Default.AgentStatus);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or JsonException)
        {
            return null;
        }
    }

    /// <summary>
    /// Windows won't replace a file while another program has it open. The
    /// settings app reads status.json as soon as it changes, so a second write
    /// soon after can meet that read; it is over in a moment, so try again.
    /// </summary>
    private void MoveIntoPlace(string tempPath)
    {
        for (var attempt = 1; ; attempt++)
        {
            try
            {
                File.Move(tempPath, StatusPath, overwrite: true);
                return;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException && attempt < MoveTries)
            {
                Thread.Sleep(s_moveRetryDelay);
            }
        }
    }
}
