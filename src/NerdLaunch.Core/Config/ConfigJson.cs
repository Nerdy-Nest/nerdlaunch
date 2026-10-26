using System.Text.Json;
using System.Text.Json.Serialization;

namespace NerdLaunch.Core.Config;

/// <summary>
/// Reads and writes config.json. Source-generated, so it works with Native AOT.
/// Reading is forgiving of hand edits: comments, trailing commas and any
/// property name casing are accepted.
/// </summary>
public static class ConfigJson
{
    public static string Serialize(AppConfig config) =>
        JsonSerializer.Serialize(config, ConfigJsonContext.Default.AppConfig);

    /// <summary>
    /// Throws <see cref="JsonException"/> if the text isn't a valid config.
    /// </summary>
    public static AppConfig Deserialize(string json) =>
        JsonSerializer.Deserialize(json, ConfigJsonContext.Default.AppConfig)
        ?? throw new JsonException("The file is empty (null).");
}

[JsonSourceGenerationOptions(
    WriteIndented = true,
    PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase,
    PropertyNameCaseInsensitive = true,
    ReadCommentHandling = JsonCommentHandling.Skip,
    AllowTrailingCommas = true)]
[JsonSerializable(typeof(AppConfig))]
internal sealed partial class ConfigJsonContext : JsonSerializerContext;
