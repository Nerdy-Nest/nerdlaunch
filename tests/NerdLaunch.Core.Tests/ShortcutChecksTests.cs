using NerdLaunch.Core.Config;
using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Tests;

public class ShortcutChecksTests
{
    [Theory]
    [InlineData("F13")]
    [InlineData("Ctrl+Alt+F13")]
    [InlineData("Ctrl+Alt+K")]
    [InlineData("Ctrl+Shift+F5")]
    public void Check_GoodMacropadShortcutsHaveNoWarnings(string text)
    {
        Assert.Empty(ShortcutChecks.Check(Parse(text), []));
    }

    [Theory]
    [InlineData("A")]
    [InlineData("1")]
    [InlineData("Shift+A")]
    [InlineData("Enter")]
    [InlineData("F5")]
    [InlineData("MediaPlayPause")]
    public void Check_WarnsWhenTakingOverACommonKey(string text)
    {
        var warning = Assert.Single(ShortcutChecks.Check(Parse(text), []));
        Assert.Equal(ShortcutWarningKind.TakesOverCommonKey, warning.Kind);
    }

    [Theory]
    [InlineData("Ctrl+C")]
    [InlineData("Alt+Tab")]
    [InlineData("Alt+F4")]
    [InlineData("Win+L")]
    [InlineData("Win+Shift+S")]
    [InlineData("Win+1")]
    [InlineData("Ctrl+Shift+Escape")]
    [InlineData("PrintScreen")]
    public void Check_WarnsAboutWindowsShortcuts(string text)
    {
        var warning = Assert.Single(ShortcutChecks.Check(Parse(text), []));
        Assert.Equal(ShortcutWarningKind.WindowsShortcut, warning.Kind);
    }

    [Fact]
    public void Check_FindsOtherBindingsWithTheSameShortcut()
    {
        var spotify = Binding("Ctrl+Alt+F13");
        var other = Binding("F14");

        var warning = Assert.Single(ShortcutChecks.Check(Parse("ctrl+alt+f13"), [spotify, other]));

        Assert.Equal(ShortcutWarningKind.UsedByOtherBinding, warning.Kind);
        Assert.Same(spotify, warning.OtherBinding);
    }

    [Fact]
    public void Check_IgnoresTheBindingBeingEdited()
    {
        var spotify = Binding("F13");

        Assert.Empty(ShortcutChecks.Check(Parse("F13"), [spotify], editingBindingId: spotify.Id));
    }

    [Fact]
    public void Suggestions_AreF13ToF24ThenCtrlAlt()
    {
        var suggestions = ShortcutChecks.Suggestions().Select(s => s.ToString()).ToList();

        Assert.Equal(24, suggestions.Count);
        Assert.Equal("F13", suggestions[0]);
        Assert.Equal("F24", suggestions[11]);
        Assert.Equal("Ctrl+Alt+F13", suggestions[12]);
        Assert.Equal("Ctrl+Alt+F24", suggestions[23]);
    }

    [Fact]
    public void NextSuggestion_SkipsShortcutsInUse()
    {
        var bindings = new[] { Binding("F13"), Binding("F14"), Binding("F16") };

        Assert.Equal(Parse("F15"), ShortcutChecks.NextSuggestion(bindings));
    }

    [Fact]
    public void NextSuggestion_IsNullWhenAllAreUsed()
    {
        var bindings = ShortcutChecks.Suggestions().Select(s => new KeyBinding { Shortcut = s }).ToList();

        Assert.Null(ShortcutChecks.NextSuggestion(bindings));
    }

    private static Shortcut Parse(string text) =>
        Shortcut.TryParse(text, out var shortcut) ? shortcut : throw new ArgumentException(text);

    private static KeyBinding Binding(string shortcut) => new() { Shortcut = Parse(shortcut) };
}
