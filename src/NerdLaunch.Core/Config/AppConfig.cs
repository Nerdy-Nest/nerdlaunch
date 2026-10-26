using System.Text.Json.Serialization;
using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Config;

/// <summary>
/// Everything in config.json. The macOS app will read the same file, so names
/// and values here must stay platform-neutral.
/// </summary>
public sealed class AppConfig
{
    /// <summary>
    /// The schema version this build reads and writes. A file with a higher
    /// version opens read-only.
    /// </summary>
    public const int CurrentSchemaVersion = 1;

    public int SchemaVersion { get; set; } = CurrentSchemaVersion;

    public AppSettings Settings { get; set; } = new();

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public List<KeyBinding> Bindings { get; } = [];
}

public sealed class AppSettings
{
    public bool StartWithWindows { get; set; }

    public bool NotifyOnError { get; set; } = true;

    public AppTheme Theme { get; set; } = AppTheme.System;

    public bool Paused { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<AppTheme>))]
public enum AppTheme
{
    [JsonStringEnumMemberName("system")]
    System,

    [JsonStringEnumMemberName("light")]
    Light,

    [JsonStringEnumMemberName("dark")]
    Dark,
}

/// <summary>
/// One key combination and the action it runs.
/// </summary>
public sealed class KeyBinding
{
    public Guid Id { get; set; } = Guid.NewGuid();

    /// <summary>
    /// Optional. The settings app shows the target's name when this is empty.
    /// </summary>
    public string Name { get; set; } = "";

    public bool Enabled { get; set; } = true;

    [JsonRequired]
    public Shortcut Shortcut { get; set; } = new();

    [JsonRequired]
    public LaunchAction Action { get; set; } = new();

    /// <summary>
    /// <see cref="Name"/>, or the target's own name when no name was given.
    /// </summary>
    [JsonIgnore]
    public string DisplayName => string.IsNullOrWhiteSpace(Name) ? Action.TargetName : Name.Trim();
}

/// <summary>
/// What a binding opens. Options that don't apply to the action type are
/// ignored, and left out of the file when they have their default value.
/// </summary>
public sealed class LaunchAction
{
    [JsonRequired]
    public ActionType Type { get; set; }

    /// <summary>
    /// A path (app, file, folder or program), an http/https URL, or for an
    /// installed Store app, "shell:AppsFolder\&lt;AppUserModelID&gt;".
    /// </summary>
    [JsonRequired]
    public string Target { get; set; } = "";

    /// <summary>App and Command only.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? Arguments { get; set; }

    /// <summary>App and Command only.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? WorkingDirectory { get; set; }

    /// <summary>App and Command only. Asks through the normal UAC prompt.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool RunAsAdmin { get; set; }

    /// <summary>App only.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public IfRunning IfRunning { get; set; }

    /// <summary>Command only.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
    public bool HideWindow { get; set; }

    /// <summary>
    /// A short name for the target: the file or folder name without its
    /// extension, a website's host, or a Store app's name. Works with both
    /// Windows and macOS paths.
    /// </summary>
    [JsonIgnore]
    public string TargetName
    {
        get
        {
            var target = Target.Trim();
            if (Type == ActionType.Url && Uri.TryCreate(target, UriKind.Absolute, out var uri) && uri.Host.Length > 0)
            {
                return uri.Host.StartsWith("www.", StringComparison.OrdinalIgnoreCase) ? uri.Host[4..] : uri.Host;
            }

            const string StoreAppPrefix = @"shell:AppsFolder\";
            if (target.StartsWith(StoreAppPrefix, StringComparison.OrdinalIgnoreCase))
            {
                // "Microsoft.WindowsCalculator_8wekyb3d8bbwe!App" -> "WindowsCalculator"
                var id = target[StoreAppPrefix.Length..];
                var family = id.Split('!')[0].Split('_')[0];
                return family[(family.LastIndexOf('.') + 1)..];
            }

            var trimmed = target.TrimEnd('\\', '/');
            var name = trimmed[(trimmed.LastIndexOfAny(['\\', '/']) + 1)..];
            var dot = name.LastIndexOf('.');
            return dot > 0 ? name[..dot] : name.Length > 0 ? name : target;
        }
    }
}

[JsonConverter(typeof(JsonStringEnumConverter<ActionType>))]
public enum ActionType
{
    [JsonStringEnumMemberName("app")]
    App,

    /// <summary>A file or a folder.</summary>
    [JsonStringEnumMemberName("file")]
    File,

    [JsonStringEnumMemberName("url")]
    Url,

    [JsonStringEnumMemberName("command")]
    Command,
}

/// <summary>
/// What an App action does when the app is already open.
/// </summary>
[JsonConverter(typeof(JsonStringEnumConverter<IfRunning>))]
public enum IfRunning
{
    /// <summary>Start another copy.</summary>
    [JsonStringEnumMemberName("new")]
    New,

    /// <summary>Bring the open window to the front, or start one if none is found.</summary>
    [JsonStringEnumMemberName("switch")]
    Switch,
}
