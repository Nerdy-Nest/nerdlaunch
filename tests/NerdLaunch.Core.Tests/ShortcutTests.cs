using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Tests;

public class ShortcutTests
{
    [Theory]
    [InlineData("F13", ModifierKeys.None, "F13")]
    [InlineData("Ctrl+Alt+F13", ModifierKeys.Ctrl | ModifierKeys.Alt, "F13")]
    [InlineData("ctrl + shift + a", ModifierKeys.Ctrl | ModifierKeys.Shift, "A")]
    [InlineData("Control+Windows+numpad5", ModifierKeys.Ctrl | ModifierKeys.Win, "Numpad5")]
    [InlineData("Alt+1", ModifierKeys.Alt, "1")]
    [InlineData("MediaPlayPause", ModifierKeys.None, "MediaPlayPause")]
    public void TryParse_ReadsModifiersAndCanonicalKey(string text, ModifierKeys modifiers, string key)
    {
        Assert.True(Shortcut.TryParse(text, out var shortcut));
        Assert.Equal(modifiers, shortcut.Modifiers);
        Assert.Equal(key, shortcut.Key);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("Ctrl")]
    [InlineData("Ctrl+")]
    [InlineData("Ctrl+Ctrl+A")]
    [InlineData("Hyper+A")]
    [InlineData("F25")]
    [InlineData("A+Ctrl")]
    [InlineData("Ctrl+Semicolon")]
    public void TryParse_RejectsInvalidText(string? text)
    {
        Assert.False(Shortcut.TryParse(text, out var shortcut));
        Assert.Null(shortcut);
    }

    [Fact]
    public void ToString_UsesWindowsModifierOrder()
    {
        var shortcut = new Shortcut(ModifierKeys.Win | ModifierKeys.Shift | ModifierKeys.Alt | ModifierKeys.Ctrl, "F13");

        Assert.Equal("Ctrl+Alt+Shift+Win+F13", shortcut.ToString());
        Assert.Equal(["Ctrl", "Alt", "Shift", "Win", "F13"], shortcut.KeyCaps);
    }

    [Theory]
    [InlineData("F13")]
    [InlineData("Ctrl+Alt+F24")]
    [InlineData("Shift+Win+ArrowUp")]
    public void ToString_RoundTripsThroughTryParse(string text)
    {
        Assert.True(Shortcut.TryParse(text, out var shortcut));
        Assert.True(Shortcut.TryParse(shortcut.ToString(), out var again));

        Assert.Equal(text, shortcut.ToString());
        Assert.Equal(shortcut, again);
    }

    [Fact]
    public void Key_IsStoredInCanonicalSpelling()
    {
        var shortcut = new Shortcut(ModifierKeys.None, "f13");

        Assert.Equal("F13", shortcut.Key);
    }

    [Fact]
    public void Key_KeepsUnknownNamesForValidationToReport()
    {
        var shortcut = new Shortcut(ModifierKeys.None, "Hyper");

        Assert.Equal("Hyper", shortcut.Key);
    }

    [Fact]
    public void Equals_ComparesModifiersAndKey()
    {
        var a = new Shortcut(ModifierKeys.Ctrl | ModifierKeys.Alt, "F13");
        var b = new Shortcut(ModifierKeys.Alt | ModifierKeys.Ctrl, "f13");
        var c = new Shortcut(ModifierKeys.Ctrl, "F13");

        Assert.Equal(a, b);
        Assert.Equal(a.GetHashCode(), b.GetHashCode());
        Assert.NotEqual(a, c);
    }

    [Fact]
    public void KeyNames_HaveNoDuplicates()
    {
        Assert.Equal(KeyNames.All.Count, KeyNames.All.Distinct(StringComparer.OrdinalIgnoreCase).Count());
    }

    [Theory]
    [InlineData("F13", true)]
    [InlineData("F24", true)]
    [InlineData("f18", true)]
    [InlineData("F12", false)]
    [InlineData("F1", false)]
    [InlineData("A", false)]
    public void KeyNames_IsSpareFunctionKey(string key, bool expected)
    {
        Assert.Equal(expected, KeyNames.IsSpareFunctionKey(key));
    }
}
