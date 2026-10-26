using NerdLaunch.Core.Config;

namespace NerdLaunch.Core.Shortcuts;

public enum ShortcutWarningKind
{
    /// <summary>Another binding already uses this combination.</summary>
    UsedByOtherBinding,

    /// <summary>
    /// A key used for normal typing or by other apps (a letter, Enter, F5,
    /// a media key...), with no modifier other than Shift. NerdLaunch would take it over everywhere.
    /// </summary>
    TakesOverCommonKey,

    /// <summary>A shortcut Windows itself uses, such as Ctrl+C, Alt+Tab or Win+L.</summary>
    WindowsShortcut,
}

/// <summary>
/// <see cref="OtherBinding"/> is set for <see cref="ShortcutWarningKind.UsedByOtherBinding"/>.
/// </summary>
public sealed record ShortcutWarning(ShortcutWarningKind Kind, KeyBinding? OtherBinding = null);

/// <summary>
/// Checks a shortcut before it is saved. These are warnings only: the user may
/// still save, as the brief asks.
/// </summary>
public static class ShortcutChecks
{
    private static readonly HashSet<Shortcut> s_windowsShortcuts = new[]
    {
        "Ctrl+A", "Ctrl+C", "Ctrl+V", "Ctrl+X", "Ctrl+Z", "Ctrl+Y", "Ctrl+S", "Ctrl+P",
        "Ctrl+F", "Ctrl+N", "Ctrl+O", "Ctrl+W", "Ctrl+T", "Ctrl+Tab", "Ctrl+Shift+Tab",
        "Ctrl+Escape", "Ctrl+Shift+Escape", "Ctrl+Alt+Delete", "Ctrl+Shift+Z",
        "Alt+Tab", "Alt+Shift+Tab", "Alt+Escape", "Alt+F4", "Alt+Space", "Alt+Enter",
        "Alt+ArrowLeft", "Alt+ArrowRight", "Alt+PrintScreen", "Shift+Delete", "Shift+F10",
    }.Select(Parse).ToHashSet();

    public static IReadOnlyList<ShortcutWarning> Check(Shortcut shortcut, IEnumerable<KeyBinding> bindings, Guid? editingBindingId = null)
    {
        ArgumentNullException.ThrowIfNull(shortcut);
        ArgumentNullException.ThrowIfNull(bindings);

        var warnings = bindings
            .Where(b => b.Id != editingBindingId && b.Shortcut.Equals(shortcut))
            .Select(b => new ShortcutWarning(ShortcutWarningKind.UsedByOtherBinding, b))
            .ToList();

        if (IsWindowsShortcut(shortcut))
        {
            warnings.Add(new(ShortcutWarningKind.WindowsShortcut));
        }
        else if (TakesOverCommonKey(shortcut))
        {
            warnings.Add(new(ShortcutWarningKind.TakesOverCommonKey));
        }

        return warnings;
    }

    public static bool IsWindowsShortcut(Shortcut shortcut)
    {
        ArgumentNullException.ThrowIfNull(shortcut);

        if (s_windowsShortcuts.Contains(shortcut))
        {
            return true;
        }

        // Windows reserves most Win and Win+Shift shortcuts (Win+L, Win+D, Win+1, Win+Shift+S...).
        if (shortcut.Modifiers is ModifierKeys.Win or (ModifierKeys.Win | ModifierKeys.Shift))
        {
            return KeyNames.IsLetterOrDigit(shortcut.Key) || KeyNames.IsArrow(shortcut.Key)
                || shortcut.Key is "Tab" or "Space" or "Enter" or "PrintScreen" or "Home";
        }

        return shortcut.Modifiers == ModifierKeys.None && shortcut.Key == "PrintScreen";
    }

    public static bool TakesOverCommonKey(Shortcut shortcut)
    {
        ArgumentNullException.ThrowIfNull(shortcut);

        return (shortcut.Modifiers & ~ModifierKeys.Shift) == ModifierKeys.None
            && !KeyNames.IsSpareFunctionKey(shortcut.Key);
    }

    /// <summary>
    /// The combinations offered for a new macropad key, best first: F13 to F24,
    /// then Ctrl+Alt+F13 to Ctrl+Alt+F24.
    /// </summary>
    public static IEnumerable<Shortcut> Suggestions()
    {
        foreach (var modifiers in new[] { ModifierKeys.None, ModifierKeys.Ctrl | ModifierKeys.Alt })
        {
            for (var i = 13; i <= 24; i++)
            {
                yield return new Shortcut(modifiers, $"F{i}");
            }
        }
    }

    /// <summary>
    /// The first suggestion no binding uses yet, or null if all 24 are taken.
    /// </summary>
    public static Shortcut? NextSuggestion(IEnumerable<KeyBinding> bindings)
    {
        ArgumentNullException.ThrowIfNull(bindings);

        var used = bindings.Select(b => b.Shortcut).ToHashSet();
        return Suggestions().FirstOrDefault(s => !used.Contains(s));
    }

    private static Shortcut Parse(string text) =>
        Shortcut.TryParse(text, out var shortcut) ? shortcut : throw new ArgumentException($"Bad built-in shortcut {text}", nameof(text));
}
