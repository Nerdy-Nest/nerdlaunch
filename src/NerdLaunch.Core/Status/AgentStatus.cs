using System.Text.Json.Serialization;
using NerdLaunch.Core.Config;

namespace NerdLaunch.Core.Status;

/// <summary>
/// status.json: what the agent is doing right now, written by the agent for
/// the settings app to show. It only ever describes; nothing reads it to decide
/// what to run.
/// </summary>
public sealed class AgentStatus
{
    public int SchemaVersion { get; set; } = 1;

    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Paused from the tray or the settings app (saved in config.json).</summary>
    public bool Paused { get; set; }

    /// <summary>Briefly off while the settings app records a shortcut.</summary>
    public bool Suspended { get; set; }

    /// <summary>How config.json last loaded.</summary>
    public ConfigLoadStatus ConfigStatus { get; set; }

    /// <summary>Where a broken config.json was moved, if it was.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public string? InvalidConfigMovedTo { get; set; }

    [JsonObjectCreationHandling(JsonObjectCreationHandling.Populate)]
    public List<BindingStatus> Bindings { get; } = [];

    /// <summary>
    /// How many hotkeys are registered and working.
    /// </summary>
    [JsonIgnore]
    public int ActiveCount => Bindings.Count(b => b.Hotkey == HotkeyState.Registered);
}

public sealed class BindingStatus
{
    public Guid Id { get; set; }

    public HotkeyState Hotkey { get; set; }

    /// <summary>The system error code when <see cref="Hotkey"/> is <see cref="HotkeyState.Failed"/>.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ErrorCode { get; set; }

    /// <summary>Set when the last attempt to run the action failed; cleared when it next works.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public ActionError? LastActionError { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<HotkeyState>))]
public enum HotkeyState
{
    [JsonStringEnumMemberName("registered")]
    Registered,

    [JsonStringEnumMemberName("disabled")]
    Disabled,

    /// <summary>All hotkeys are paused or suspended.</summary>
    [JsonStringEnumMemberName("paused")]
    Paused,

    /// <summary>The binding has validation problems, so it wasn't registered.</summary>
    [JsonStringEnumMemberName("invalidBinding")]
    InvalidBinding,

    /// <summary>An earlier enabled binding already uses the same combination.</summary>
    [JsonStringEnumMemberName("usedByOtherBinding")]
    UsedByOtherBinding,

    /// <summary>Another app (or Windows) already owns the combination.</summary>
    [JsonStringEnumMemberName("inUseByOtherApp")]
    InUseByOtherApp,

    /// <summary>Registration failed for another reason; see <see cref="BindingStatus.ErrorCode"/>.</summary>
    [JsonStringEnumMemberName("failed")]
    Failed,
}

public sealed class ActionError
{
    public ActionErrorKind Kind { get; set; }

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public int? ErrorCode { get; set; }

    public DateTimeOffset At { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<ActionErrorKind>))]
public enum ActionErrorKind
{
    /// <summary>The file, folder or app doesn't exist.</summary>
    [JsonStringEnumMemberName("notFound")]
    NotFound,

    /// <summary>The user said no to the administrator (UAC) prompt.</summary>
    [JsonStringEnumMemberName("cancelled")]
    Cancelled,

    /// <summary>No app is set to open this kind of file.</summary>
    [JsonStringEnumMemberName("noAssociation")]
    NoAssociation,

    [JsonStringEnumMemberName("accessDenied")]
    AccessDenied,

    /// <summary>The binding isn't valid (for example, a website that isn't http or https).</summary>
    [JsonStringEnumMemberName("invalidBinding")]
    InvalidBinding,

    [JsonStringEnumMemberName("other")]
    Other,
}
