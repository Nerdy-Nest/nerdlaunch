using NerdLaunch.Core.Shortcuts;
using static NerdLaunch.Windows.Interop.User32;

namespace NerdLaunch.Windows;

/// <summary>
/// Maps Core's platform-neutral key names to Windows virtual-key codes, and back.
/// </summary>
public static class VirtualKeys
{
    private static readonly Dictionary<string, uint> s_codes = BuildCodes();

    private static readonly Dictionary<uint, string> s_names = s_codes.ToDictionary(pair => pair.Value, pair => pair.Key);

    public static bool TryGetCode(string keyName, out uint code)
    {
        code = 0;
        return KeyNames.TryGetCanonical(keyName, out var canonical) && s_codes.TryGetValue(canonical, out code);
    }

    /// <summary>
    /// The key name for a virtual-key code, or null if NerdLaunch doesn't support that key.
    /// </summary>
    public static string? GetName(uint code) => s_names.GetValueOrDefault(code);

    /// <summary>
    /// The RegisterHotKey modifier flags for <paramref name="modifiers"/>.
    /// </summary>
    public static uint ToHotkeyModifiers(ModifierKeys modifiers)
    {
        uint flags = 0;
        if (modifiers.HasFlag(ModifierKeys.Ctrl))
        {
            flags |= MOD_CONTROL;
        }

        if (modifiers.HasFlag(ModifierKeys.Alt))
        {
            flags |= MOD_ALT;
        }

        if (modifiers.HasFlag(ModifierKeys.Shift))
        {
            flags |= MOD_SHIFT;
        }

        if (modifiers.HasFlag(ModifierKeys.Win))
        {
            flags |= MOD_WIN;
        }

        return flags;
    }

    private static Dictionary<string, uint> BuildCodes()
    {
        var codes = new Dictionary<string, uint>(StringComparer.Ordinal);

        for (uint i = 0; i < 24; i++)
        {
            codes[$"F{i + 1}"] = 0x70 + i; // VK_F1..VK_F24
        }

        for (var c = 'A'; c <= 'Z'; c++)
        {
            codes[c.ToString()] = c;
        }

        for (var c = '0'; c <= '9'; c++)
        {
            codes[c.ToString()] = c;
        }

        for (uint i = 0; i <= 9; i++)
        {
            codes[$"Numpad{i}"] = 0x60 + i; // VK_NUMPAD0..VK_NUMPAD9
        }

        codes["NumpadMultiply"] = 0x6A;
        codes["NumpadAdd"] = 0x6B;
        codes["NumpadSubtract"] = 0x6D;
        codes["NumpadDecimal"] = 0x6E;
        codes["NumpadDivide"] = 0x6F;

        codes["Backspace"] = 0x08;
        codes["Tab"] = 0x09;
        codes["Enter"] = 0x0D;
        codes["Pause"] = 0x13;
        codes["Escape"] = 0x1B;
        codes["Space"] = 0x20;
        codes["PageUp"] = 0x21;
        codes["PageDown"] = 0x22;
        codes["End"] = 0x23;
        codes["Home"] = 0x24;
        codes["ArrowLeft"] = 0x25;
        codes["ArrowUp"] = 0x26;
        codes["ArrowRight"] = 0x27;
        codes["ArrowDown"] = 0x28;
        codes["PrintScreen"] = 0x2C;
        codes["Insert"] = 0x2D;
        codes["Delete"] = 0x2E;

        codes["VolumeMute"] = 0xAD;
        codes["VolumeDown"] = 0xAE;
        codes["VolumeUp"] = 0xAF;
        codes["MediaNextTrack"] = 0xB0;
        codes["MediaPreviousTrack"] = 0xB1;
        codes["MediaStop"] = 0xB2;
        codes["MediaPlayPause"] = 0xB3;

        // Every name Core accepts must have a code here.
        var missing = KeyNames.All.Where(name => !codes.ContainsKey(name)).ToList();
        if (missing.Count > 0)
        {
            throw new InvalidOperationException("No virtual-key code for: " + string.Join(", ", missing));
        }

        return codes;
    }
}
