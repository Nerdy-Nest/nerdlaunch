using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Config;

public enum ConfigProblemKind
{
    /// <summary>schemaVersion is missing or below 1.</summary>
    InvalidSchemaVersion,

    /// <summary>An enum value that isn't one of the known names, such as a theme or ifRunning value.</summary>
    UnknownValue,

    MissingId,

    DuplicateId,

    /// <summary>The shortcut's key isn't one of <see cref="KeyNames.All"/>.</summary>
    UnsupportedKey,

    UnknownActionType,

    MissingTarget,

    /// <summary>A Website action whose target isn't an absolute http or https URL.</summary>
    NotWebAddress,

    TooLong,
}

/// <summary>
/// One thing wrong with a config. <see cref="Path"/> points at the value, such
/// as "bindings[2].action.target"; the settings app turns <see cref="Kind"/>
/// into a message.
/// </summary>
public sealed record ConfigProblem(string Path, ConfigProblemKind Kind, Guid? BindingId = null);

/// <summary>
/// Checks a config that parsed as JSON but may still hold values the app can't use.
/// </summary>
public static class ConfigValidator
{
    /// <summary>
    /// Longest name the app accepts for a binding.
    /// </summary>
    public const int MaxNameLength = 200;

    /// <summary>
    /// Longest path, URL or arguments string the app accepts (the Windows command-line limit).
    /// </summary>
    public const int MaxTextLength = 32767;

    public static IReadOnlyList<ConfigProblem> Validate(AppConfig config)
    {
        ArgumentNullException.ThrowIfNull(config);

        var problems = new List<ConfigProblem>();

        if (config.SchemaVersion < 1)
        {
            problems.Add(new("schemaVersion", ConfigProblemKind.InvalidSchemaVersion));
        }

        if (!Enum.IsDefined(config.Settings.Theme))
        {
            problems.Add(new("settings.theme", ConfigProblemKind.UnknownValue));
        }

        var seenIds = new HashSet<Guid>();
        for (var i = 0; i < config.Bindings.Count; i++)
        {
            var binding = config.Bindings[i];
            var path = $"bindings[{i}]";

            if (binding.Id == Guid.Empty)
            {
                problems.Add(new($"{path}.id", ConfigProblemKind.MissingId));
            }
            else if (!seenIds.Add(binding.Id))
            {
                problems.Add(new($"{path}.id", ConfigProblemKind.DuplicateId, binding.Id));
            }

            problems.AddRange(ValidateBinding(binding, path));
        }

        return problems;
    }

    /// <summary>
    /// Checks one binding on its own, for example before saving it from the editor.
    /// </summary>
    public static IReadOnlyList<ConfigProblem> ValidateBinding(KeyBinding binding, string path = "binding")
    {
        ArgumentNullException.ThrowIfNull(binding);

        var problems = new List<ConfigProblem>();
        void Add(string property, ConfigProblemKind kind) => problems.Add(new($"{path}.{property}", kind, binding.Id));

        if (binding.Name.Length > MaxNameLength)
        {
            Add("name", ConfigProblemKind.TooLong);
        }

        if (!KeyNames.IsSupported(binding.Shortcut.Key))
        {
            Add("shortcut.key", ConfigProblemKind.UnsupportedKey);
        }

        var action = binding.Action;
        if (!Enum.IsDefined(action.Type))
        {
            Add("action.type", ConfigProblemKind.UnknownActionType);
        }

        if (string.IsNullOrWhiteSpace(action.Target))
        {
            Add("action.target", ConfigProblemKind.MissingTarget);
        }
        else if (action.Target.Length > MaxTextLength)
        {
            Add("action.target", ConfigProblemKind.TooLong);
        }
        else if (action.Type == ActionType.Url && !IsWebAddress(action.Target))
        {
            Add("action.target", ConfigProblemKind.NotWebAddress);
        }

        if (action.Arguments?.Length > MaxTextLength)
        {
            Add("action.arguments", ConfigProblemKind.TooLong);
        }

        if (action.WorkingDirectory?.Length > MaxTextLength)
        {
            Add("action.workingDirectory", ConfigProblemKind.TooLong);
        }

        if (!Enum.IsDefined(action.IfRunning))
        {
            Add("action.ifRunning", ConfigProblemKind.UnknownValue);
        }

        return problems;
    }

    /// <summary>
    /// Only absolute http and https URLs may be opened.
    /// </summary>
    public static bool IsWebAddress(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var uri)
        && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
        && !string.IsNullOrEmpty(uri.Host);
}
