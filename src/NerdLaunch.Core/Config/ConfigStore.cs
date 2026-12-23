using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NerdLaunch.Core.Config;

[JsonConverter(typeof(JsonStringEnumConverter<ConfigLoadStatus>))]
public enum ConfigLoadStatus
{
    /// <summary>The file was read. It may still have <see cref="ConfigLoadResult.Problems"/>.</summary>
    [JsonStringEnumMemberName("loaded")]
    Loaded,

    /// <summary>There is no file yet, so the defaults are used.</summary>
    [JsonStringEnumMemberName("notFound")]
    NotFound,

    /// <summary>
    /// The file wasn't valid JSON for this schema. It was renamed to
    /// <see cref="ConfigLoadResult.InvalidFileMovedTo"/> and the defaults are used.
    /// </summary>
    [JsonStringEnumMemberName("invalid")]
    Invalid,

    /// <summary>The file was written by a newer version of the app. Read-only.</summary>
    [JsonStringEnumMemberName("newerVersion")]
    NewerVersion,

    /// <summary>
    /// The file exists but couldn't be opened, for example because it is locked,
    /// or it is broken and couldn't be moved aside. Read-only.
    /// </summary>
    [JsonStringEnumMemberName("unreadable")]
    Unreadable,
}

public sealed record ConfigLoadResult(
    ConfigLoadStatus Status,
    AppConfig Config,
    IReadOnlyList<ConfigProblem> Problems,
    string? InvalidFileMovedTo = null,
    string? ErrorMessage = null)
{
    /// <summary>
    /// True when saving would overwrite something this version doesn't understand.
    /// </summary>
    public bool IsReadOnly => Status is ConfigLoadStatus.NewerVersion or ConfigLoadStatus.Unreadable;
}

/// <summary>
/// Loads and saves config.json in one folder.
/// Saving writes config.json.tmp, then swaps it in and keeps the previous file as config.json.bak.
/// A file that can't be parsed is kept as config.json.invalid-&lt;date&gt;, never overwritten.
/// </summary>
public sealed class ConfigStore
{
    private readonly TimeProvider _time;

    public ConfigStore(string folder, TimeProvider? time = null)
    {
        Folder = folder;
        _time = time ?? TimeProvider.System;
    }

    public string Folder { get; }

    public string ConfigPath => Path.Combine(Folder, AppInfo.ConfigFileName);

    public string BackupPath => ConfigPath + ".bak";

    public string TempPath => ConfigPath + ".tmp";

    public ConfigLoadResult Load()
    {
        string json;
        try
        {
            json = File.ReadAllText(ConfigPath);
        }
        catch (Exception ex) when (ex is FileNotFoundException or DirectoryNotFoundException)
        {
            return new(ConfigLoadStatus.NotFound, new AppConfig(), []);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new(ConfigLoadStatus.Unreadable, new AppConfig(), [], ErrorMessage: ex.Message);
        }

        // Check the version first: a newer file may use values this version
        // can't parse, and must not be treated as broken and moved aside.
        if (ReadSchemaVersion(json) > AppConfig.CurrentSchemaVersion)
        {
            AppConfig newer;
            try
            {
                newer = ConfigJson.Deserialize(json);
            }
            catch (JsonException)
            {
                newer = new AppConfig();
            }

            return new(ConfigLoadStatus.NewerVersion, newer, []);
        }

        try
        {
            var config = ConfigJson.Deserialize(json);
            return new(ConfigLoadStatus.Loaded, config, ConfigValidator.Validate(config));
        }
        catch (JsonException ex)
        {
            try
            {
                var movedTo = MoveInvalidFileAside();
                return new(ConfigLoadStatus.Invalid, new AppConfig(), [], movedTo, ex.Message);
            }
            catch (Exception moveError) when (moveError is IOException or UnauthorizedAccessException)
            {
                // Gone already: the other NerdLaunch program moved it aside first.
                if (!File.Exists(ConfigPath))
                {
                    return new(ConfigLoadStatus.NotFound, new AppConfig(), []);
                }

                // Still there but can't be moved (locked, say). Read-only, so
                // nothing saves over it; the next load tries again.
                return new(ConfigLoadStatus.Unreadable, new AppConfig(), [], ErrorMessage: moveError.Message);
            }
        }
    }

    /// <summary>
    /// Saves safely: a crash part-way leaves either the old file or the new one, never half of one.
    /// </summary>
    public void Save(AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);
        if (config.SchemaVersion > AppConfig.CurrentSchemaVersion)
        {
            throw new InvalidOperationException("A config from a newer version of NerdLaunch is read-only.");
        }

        Directory.CreateDirectory(Folder);

        var bytes = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false).GetBytes(ConfigJson.Serialize(config) + Environment.NewLine);
        using (var stream = new FileStream(TempPath, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            stream.Write(bytes);
            stream.Flush(flushToDisk: true);
        }

        if (File.Exists(ConfigPath))
        {
            File.Replace(TempPath, ConfigPath, BackupPath, ignoreMetadataErrors: true);
        }
        else
        {
            File.Move(TempPath, ConfigPath);
        }
    }

    /// <summary>
    /// Whether files can be written in the settings folder. Makes the folder if
    /// it isn't there, and leaves no file behind.
    /// </summary>
    public bool CanWrite()
    {
        try
        {
            Directory.CreateDirectory(Folder);
            var path = Path.Combine(Folder, Path.GetRandomFileName());
            using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None, bufferSize: 1, FileOptions.DeleteOnClose);
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    /// <summary>
    /// The schemaVersion in the text, or 0 if it can't be found.
    /// </summary>
    private static int ReadSchemaVersion(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json, new JsonDocumentOptions
            {
                CommentHandling = JsonCommentHandling.Skip,
                AllowTrailingCommas = true,
            });

            if (document.RootElement.ValueKind == JsonValueKind.Object)
            {
                foreach (var property in document.RootElement.EnumerateObject())
                {
                    if (property.NameEquals("schemaVersion") && property.Value.TryGetInt32(out var version))
                    {
                        return version;
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Not JSON at all; the full parse reports it.
        }

        return 0;
    }

    private string MoveInvalidFileAside()
    {
        var stamp = _time.GetLocalNow().ToString("yyyy-MM-dd-HHmmss", CultureInfo.InvariantCulture);
        var path = $"{ConfigPath}.invalid-{stamp}";
        for (var i = 2; File.Exists(path); i++)
        {
            path = $"{ConfigPath}.invalid-{stamp}-{i}";
        }

        File.Move(ConfigPath, path);
        return path;
    }
}
