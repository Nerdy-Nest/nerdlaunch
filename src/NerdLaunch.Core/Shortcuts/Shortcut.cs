using System.Diagnostics.CodeAnalysis;
using System.Text.Json.Serialization;
using NerdLaunch.Core.Config;

namespace NerdLaunch.Core.Shortcuts;

/// <summary>
/// A key combination such as Ctrl+Alt+F13. Key names compare without regard to case.
/// </summary>
public sealed record Shortcut
{
    /// <summary>
    /// The order modifiers are always shown and saved in, as Windows does.
    /// </summary>
    public static IReadOnlyList<ModifierKeys> ModifierOrder { get; } =
        [ModifierKeys.Ctrl, ModifierKeys.Alt, ModifierKeys.Shift, ModifierKeys.Win];

    public Shortcut()
    {
    }

    public Shortcut(ModifierKeys modifiers, string key)
    {
        Modifiers = modifiers;
        Key = key;
    }

    [JsonConverter(typeof(ModifierListJsonConverter))]
    public ModifierKeys Modifiers { get; init; }

    /// <summary>
    /// A name from <see cref="KeyNames.All"/>, stored in its canonical spelling
    /// ("f13" becomes "F13"). Unknown names are kept as they are, for validation to report.
    /// </summary>
    [JsonRequired]
    public string Key
    {
        get;
        init => field = KeyNames.TryGetCanonical(value, out var canonical) ? canonical : value;
    } = "";

    /// <summary>
    /// The parts to draw as key caps, in order: "Ctrl", "Alt", "F13".
    /// </summary>
    [JsonIgnore]
    public IReadOnlyList<string> KeyCaps
    {
        get
        {
            var caps = ModifierOrder.Where(m => Modifiers.HasFlag(m)).Select(m => m.ToString()).ToList();
            caps.Add(Key);
            return caps;
        }
    }

    public bool Equals(Shortcut? other) =>
        other is not null
        && Modifiers == other.Modifiers
        && string.Equals(Key, other.Key, StringComparison.OrdinalIgnoreCase);

    public override int GetHashCode() =>
        HashCode.Combine(Modifiers, StringComparer.OrdinalIgnoreCase.GetHashCode(Key));

    /// <summary>
    /// "Ctrl+Alt+F13". <see cref="TryParse"/> reads this back.
    /// </summary>
    public override string ToString() => string.Join("+", KeyCaps);

    /// <summary>
    /// Reads text like "Ctrl+Alt+F13" or "ctrl + shift + a". The key comes
    /// last and must be one of <see cref="KeyNames.All"/>.
    /// </summary>
    public static bool TryParse(string? text, [NotNullWhen(true)] out Shortcut? shortcut)
    {
        shortcut = null;
        if (string.IsNullOrWhiteSpace(text))
        {
            return false;
        }

        var parts = text.Split('+', StringSplitOptions.TrimEntries);
        var modifiers = ModifierKeys.None;
        foreach (var part in parts[..^1])
        {
            var modifier = ParseModifier(part);
            if (modifier == ModifierKeys.None || modifiers.HasFlag(modifier))
            {
                return false;
            }

            modifiers |= modifier;
        }

        if (!KeyNames.TryGetCanonical(parts[^1], out var key))
        {
            return false;
        }

        shortcut = new Shortcut(modifiers, key);
        return true;
    }

    /// <summary>
    /// Reads one modifier name: the config names ("ctrl") and the usual
    /// spellings ("Control", "Windows"). Returns None if it isn't one.
    /// </summary>
    public static ModifierKeys ParseModifier(string name) => name.ToUpperInvariant() switch
    {
        "CTRL" or "CONTROL" => ModifierKeys.Ctrl,
        "ALT" => ModifierKeys.Alt,
        "SHIFT" => ModifierKeys.Shift,
        "WIN" or "WINDOWS" => ModifierKeys.Win,
        _ => ModifierKeys.None,
    };
}
