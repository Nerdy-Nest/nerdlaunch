using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace NerdLaunch.Core.Config;

/// <summary>
/// The file written by Export keys and read by Import keys: just the bindings.
/// A whole config.json can be imported too; its settings are ignored.
/// </summary>
public sealed class BindingsFile
{
    public int SchemaVersion { get; set; } = AppConfig.CurrentSchemaVersion;

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public List<KeyBinding> Bindings { get; } = [];
}

public enum ImportError
{
    /// <summary>Over <see cref="BindingsExchange.MaxImportBytes"/>.</summary>
    TooLarge,

    /// <summary>Not JSON, or not in this schema (including unknown action types).</summary>
    NotABindingsFile,

    /// <summary>Written by a newer version of NerdLaunch.</summary>
    NewerVersion,

    /// <summary>Parsed, but some bindings fail validation. See <see cref="ImportResult.Problems"/>.</summary>
    InvalidBindings,

    NoBindings,
}

/// <summary>
/// Either the bindings to review (<see cref="Error"/> is null) or why the file was rejected.
/// </summary>
public sealed record ImportResult(
    IReadOnlyList<KeyBinding> Bindings,
    ImportError? Error = null,
    IReadOnlyList<ConfigProblem>? Problems = null,
    string? Detail = null);

/// <summary>
/// Export and import of bindings. Imported files may come from other people,
/// so nothing in one is trusted: it is size-limited, fully validated, and every
/// binding arrives turned off for the user to review.
/// </summary>
public static class BindingsExchange
{
    public const int MaxImportBytes = 1024 * 1024;

    public static string Export(IEnumerable<KeyBinding> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        var file = new BindingsFile();
        file.Bindings.AddRange(bindings);
        return JsonSerializer.Serialize(file, NerdLaunchJsonContext.Default.BindingsFile);
    }

    /// <summary>
    /// Reads an exported file. Ids that clash with <paramref name="existingIds"/>
    /// are replaced, and every binding is disabled.
    /// </summary>
    public static ImportResult Import(Stream stream, IEnumerable<Guid> existingIds)
    {
        ArgumentNullException.ThrowIfNull(stream);
        ArgumentNullException.ThrowIfNull(existingIds);

        // Read one byte past the limit to tell "exactly 1 MB" from "more".
        var buffer = new byte[MaxImportBytes + 1];
        var length = 0;
        int read;
        while (length < buffer.Length && (read = stream.Read(buffer, length, buffer.Length - length)) > 0)
        {
            length += read;
        }

        if (length > MaxImportBytes)
        {
            return new([], ImportError.TooLarge);
        }

        var json = Encoding.UTF8.GetString(buffer, 0, length).TrimStart('﻿');

        BindingsFile file;
        try
        {
            file = JsonSerializer.Deserialize(json, NerdLaunchJsonContext.Default.BindingsFile)
                ?? throw new JsonException("The file is empty (null).");
        }
        catch (JsonException ex)
        {
            return new([], ImportError.NotABindingsFile, Detail: ex.Message);
        }

        if (file.SchemaVersion > AppConfig.CurrentSchemaVersion)
        {
            return new([], ImportError.NewerVersion);
        }

        if (file.Bindings.Count == 0)
        {
            return new([], ImportError.NoBindings);
        }

        var asConfig = new AppConfig { SchemaVersion = file.SchemaVersion };
        asConfig.Bindings.AddRange(file.Bindings);
        var problems = ConfigValidator.Validate(asConfig);
        if (problems.Count > 0)
        {
            return new([], ImportError.InvalidBindings, problems);
        }

        var taken = existingIds.ToHashSet();
        foreach (var binding in file.Bindings)
        {
            binding.Enabled = false;
            if (!taken.Add(binding.Id))
            {
                binding.Id = Guid.NewGuid();
                taken.Add(binding.Id);
            }
        }

        return new(file.Bindings);
    }
}
