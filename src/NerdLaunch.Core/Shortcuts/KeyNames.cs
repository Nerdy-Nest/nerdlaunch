using System.Diagnostics.CodeAnalysis;

namespace NerdLaunch.Core.Shortcuts;

/// <summary>
/// The keys a shortcut can use, by platform-neutral name ("F13", "A", "1",
/// "Numpad5", "MediaPlayPause"). These names are stored in config.json, so they
/// must never change. Each platform maps them to its own key codes.
/// </summary>
public static class KeyNames
{
    public static IReadOnlyList<string> All { get; } = BuildAll();

    private static readonly Dictionary<string, string> s_canonical =
        All.ToDictionary(name => name, name => name, StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Finds the canonical spelling of <paramref name="name"/>, ignoring case.
    /// </summary>
    public static bool TryGetCanonical(string? name, [NotNullWhen(true)] out string? canonical)
    {
        canonical = null;
        return name is not null && s_canonical.TryGetValue(name, out canonical);
    }

    public static bool IsSupported(string? name) => TryGetCanonical(name, out _);

    /// <summary>
    /// F13 to F24: keys no keyboard layout or app uses, which makes them the
    /// best choice for macropads.
    /// </summary>
    public static bool IsSpareFunctionKey(string name) =>
        TryGetCanonical(name, out var key) && key.Length >= 3 && key[0] == 'F'
        && int.TryParse(key.AsSpan(1), out var number) && number is >= 13 and <= 24;

    public static bool IsLetterOrDigit(string name) =>
        TryGetCanonical(name, out var key) && key.Length == 1;

    public static bool IsArrow(string name) =>
        TryGetCanonical(name, out var key) && key.StartsWith("Arrow", StringComparison.Ordinal);

    private static List<string> BuildAll()
    {
        var keys = new List<string>();

        for (var i = 1; i <= 24; i++)
        {
            keys.Add($"F{i}");
        }

        for (var c = 'A'; c <= 'Z'; c++)
        {
            keys.Add(c.ToString());
        }

        for (var c = '0'; c <= '9'; c++)
        {
            keys.Add(c.ToString());
        }

        for (var i = 0; i <= 9; i++)
        {
            keys.Add($"Numpad{i}");
        }

        keys.AddRange(
        [
            "NumpadAdd", "NumpadSubtract", "NumpadMultiply", "NumpadDivide", "NumpadDecimal",
            "Space", "Enter", "Tab", "Escape", "Backspace",
            "Insert", "Delete", "Home", "End", "PageUp", "PageDown",
            "ArrowUp", "ArrowDown", "ArrowLeft", "ArrowRight",
            "PrintScreen", "Pause",
            "MediaPlayPause", "MediaStop", "MediaNextTrack", "MediaPreviousTrack",
            "VolumeMute", "VolumeUp", "VolumeDown",
        ]);

        return keys;
    }
}
