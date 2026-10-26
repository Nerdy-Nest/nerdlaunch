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
