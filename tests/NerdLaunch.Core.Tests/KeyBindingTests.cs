using NerdLaunch.Core.Config;

namespace NerdLaunch.Core.Tests;

public class KeyBindingTests
{
    [Theory]
    [InlineData(ActionType.App, @"C:\Users\me\AppData\Roaming\Spotify\Spotify.exe", "Spotify")]
    [InlineData(ActionType.App, @"C:\Users\me\Desktop\Visual Studio Code.lnk", "Visual Studio Code")]
    [InlineData(ActionType.App, @"shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App", "WindowsCalculator")]
    [InlineData(ActionType.File, @"C:\Users\me\Documents\", "Documents")]
    [InlineData(ActionType.File, @"C:\Users\me\notes.today.txt", "notes.today")]
    [InlineData(ActionType.File, @"C:\", "C:")]
    [InlineData(ActionType.File, "/Users/me/Projects", "Projects")]
    [InlineData(ActionType.File, ".gitignore", ".gitignore")]
    [InlineData(ActionType.Url, "https://www.nerdy-nest.com/shop", "nerdy-nest.com")]
    [InlineData(ActionType.Url, "https://github.com/nerdy-nest", "github.com")]
    [InlineData(ActionType.Command, "powershell.exe", "powershell")]
    public void DisplayName_FallsBackToTheTargetName(ActionType type, string target, string expected)
    {
        var binding = new KeyBinding { Action = new LaunchAction { Type = type, Target = target } };

        Assert.Equal(expected, binding.DisplayName);
    }

    [Fact]
    public void DisplayName_PrefersTheGivenName()
    {
        var binding = new KeyBinding
        {
            Name = "  Music  ",
            Action = new LaunchAction { Type = ActionType.App, Target = @"C:\Apps\Spotify.exe" },
        };

        Assert.Equal("Music", binding.DisplayName);
    }
}
