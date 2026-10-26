using System.Text;
using System.Text.Json;
using NerdLaunch.Core.Config;

namespace NerdLaunch.Core.Status;

/// <summary>
/// Reads and writes status.json. The agent writes it; the settings app reads it.
/// </summary>
public sealed class StatusStore
{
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
        File.Move(tempPath, StatusPath, overwrite: true);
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
}
