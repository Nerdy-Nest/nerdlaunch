namespace NerdLaunch.Core.Shortcuts;

/// <summary>
/// The modifier keys of a shortcut. Stored in config.json as an array of
/// "ctrl", "alt", "shift" and "win".
/// </summary>
[Flags]
public enum ModifierKeys
{
    None = 0,
    Ctrl = 1,
    Alt = 2,
    Shift = 4,
    Win = 8,
}
