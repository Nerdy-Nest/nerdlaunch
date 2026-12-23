using System.Text.Json;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Tests;

public class ConfigJsonTests
{
    // The example from docs/BRIEF.md.
    private const string BriefExample = """
        {
          "schemaVersion": 1,
          "settings": {
            "startWithWindows": false,
            "notifyOnError": true,
            "theme": "system",
            "paused": false
          },
          "bindings": [
            {
              "id": "8f3c1a2e-5b7d-4e8a-9c21-7d4e5f6a8b90",
              "name": "Spotify",
              "enabled": true,
              "shortcut": { "modifiers": ["ctrl", "alt"], "key": "F13" },
              "action": {
                "type": "app",
                "target": "C:\\Users\\me\\AppData\\Roaming\\Spotify\\Spotify.exe",
                "arguments": "",
                "workingDirectory": "",
                "runAsAdmin": false,
                "ifRunning": "switch"
              }
            },
            {
              "id": "1b2c3d4e-0000-4000-8000-000000000002",
              "name": "Nerdy Nest",
              "enabled": true,
              "shortcut": { "modifiers": [], "key": "F14" },
              "action": { "type": "url", "target": "https://nerdy-nest.com" }
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_ReadsTheBriefExample()
    {
        var config = ConfigJson.Deserialize(BriefExample);

        Assert.Equal(1, config.SchemaVersion);
        Assert.Equal(AppTheme.System, config.Settings.Theme);
        Assert.True(config.Settings.NotifyOnError);
        Assert.Equal(2, config.Bindings.Count);

        var spotify = config.Bindings[0];
        Assert.Equal(Guid.Parse("8f3c1a2e-5b7d-4e8a-9c21-7d4e5f6a8b90"), spotify.Id);
        Assert.Equal("Spotify", spotify.Name);
        Assert.Equal(new Shortcut(ModifierKeys.Ctrl | ModifierKeys.Alt, "F13"), spotify.Shortcut);
        Assert.Equal(ActionType.App, spotify.Action.Type);
        Assert.Equal(@"C:\Users\me\AppData\Roaming\Spotify\Spotify.exe", spotify.Action.Target);
        Assert.Equal(IfRunning.Switch, spotify.Action.IfRunning);

        var website = config.Bindings[1];
        Assert.Equal(ModifierKeys.None, website.Shortcut.Modifiers);
        Assert.Equal(ActionType.Url, website.Action.Type);
        Assert.Empty(ConfigValidator.Validate(config));
    }

    [Fact]
    public void Serialize_RoundTrips()
    {
        var config = ConfigJson.Deserialize(BriefExample);

        var again = ConfigJson.Deserialize(ConfigJson.Serialize(config));

        Assert.Equal(ConfigJson.Serialize(config), ConfigJson.Serialize(again));
    }

    [Fact]
    public void Serialize_UsesSchemaNamesAndLeavesOutUnusedOptions()
    {
        var config = new AppConfig();
        config.Bindings.Add(new KeyBinding
        {
            Id = Guid.Parse("1b2c3d4e-0000-4000-8000-000000000002"),
            Shortcut = new Shortcut(ModifierKeys.Alt | ModifierKeys.Ctrl, "F14"),
            Action = new LaunchAction { Type = ActionType.Url, Target = "https://nerdy-nest.com" },
        });

        using var json = JsonDocument.Parse(ConfigJson.Serialize(config));
        var root = json.RootElement;
        var binding = root.GetProperty("bindings")[0];
        var action = binding.GetProperty("action");

        Assert.Equal(1, root.GetProperty("schemaVersion").GetInt32());
        Assert.Equal("system", root.GetProperty("settings").GetProperty("theme").GetString());
        Assert.Equal(["ctrl", "alt"], binding.GetProperty("shortcut").GetProperty("modifiers").EnumerateArray().Select(m => m.GetString()));
        Assert.Equal("url", action.GetProperty("type").GetString());
        Assert.Equal(["type", "target"], action.EnumerateObject().Select(p => p.Name));
    }

    [Fact]
    public void TroubleshootingLog_IsOffByDefaultAndOnlyWrittenWhenOn()
    {
        var config = ConfigJson.Deserialize(BriefExample);
        Assert.False(config.Settings.TroubleshootingLog);

        using (var off = JsonDocument.Parse(ConfigJson.Serialize(config)))
        {
            Assert.False(off.RootElement.GetProperty("settings").TryGetProperty("troubleshootingLog", out _));
        }

        config.Settings.TroubleshootingLog = true;
        var json = ConfigJson.Serialize(config);

        using (var on = JsonDocument.Parse(json))
        {
            Assert.True(on.RootElement.GetProperty("settings").GetProperty("troubleshootingLog").GetBoolean());
        }

        Assert.True(ConfigJson.Deserialize(json).Settings.TroubleshootingLog);
        Assert.Equal(1, ConfigJson.Deserialize(json).SchemaVersion);
    }

    [Fact]
    public void Deserialize_IgnoresSettingsItDoesNotKnow()
    {
        // How 1.0.0, which has no troubleshooting log, reads a file from a later 1.x.
        var config = ConfigJson.Deserialize("""{ "schemaVersion": 1, "settings": { "someLaterSetting": true, "notifyOnError": false } }""");

        Assert.False(config.Settings.NotifyOnError);
    }

    [Fact]
    public void Deserialize_AcceptsCommentsTrailingCommasAndAnyCase()
    {
        const string json = """
            {
              // written by hand
              "SchemaVersion": 1,
              "bindings": [
                { "shortcut": { "key": "f13" }, "action": { "type": "file", "target": "C:\\Notes", }, },
              ],
            }
            """;

        var binding = Assert.Single(ConfigJson.Deserialize(json).Bindings);

        Assert.Equal("F13", binding.Shortcut.Key);
        Assert.True(binding.Enabled);
        Assert.NotEqual(Guid.Empty, binding.Id);
    }

    [Theory]
    [InlineData("""{ "bindings": [ { "shortcut": { "key": "F13" }, "action": { "type": "macro", "target": "x" } } ] }""")]
    [InlineData("""{ "bindings": [ { "shortcut": { "modifiers": ["hyper"], "key": "F13" }, "action": { "type": "url", "target": "x" } } ] }""")]
    [InlineData("""{ "bindings": [ { "shortcut": { "key": "F13" } } ] }""")]
    [InlineData("""{ "bindings": [ { "shortcut": { "key": "F13" }, "action": { "target": "x" } } ] }""")]
    [InlineData("""{ "settings": { "theme": "purple" } }""")]
    [InlineData("null")]
    [InlineData("not json")]
    public void Deserialize_RejectsFilesItCannotUse(string json)
    {
        Assert.ThrowsAny<JsonException>(() => ConfigJson.Deserialize(json));
    }
}
