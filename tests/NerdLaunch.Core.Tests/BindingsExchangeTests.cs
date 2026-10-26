using System.Text;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Tests;

public class BindingsExchangeTests
{
    [Fact]
    public void ExportThenImport_KeepsEverythingButArrivesDisabled()
    {
        var original = new KeyBinding
        {
            Name = "Backup",
            Shortcut = new Shortcut(ModifierKeys.Ctrl | ModifierKeys.Alt, "F13"),
            Action = new LaunchAction
            {
                Type = ActionType.Command,
                Target = "powershell.exe",
                Arguments = "-File backup.ps1",
                RunAsAdmin = true,
                HideWindow = true,
            },
        };

        var result = Import(BindingsExchange.Export([original]));

        Assert.Null(result.Error);
        var imported = Assert.Single(result.Bindings);
        Assert.False(imported.Enabled);
        Assert.Equal(original.Id, imported.Id);
        Assert.Equal("Backup", imported.Name);
        Assert.Equal(original.Shortcut, imported.Shortcut);
        Assert.Equal("-File backup.ps1", imported.Action.Arguments);
        Assert.True(imported.Action.RunAsAdmin);
        Assert.True(imported.Action.HideWindow);
    }

    [Fact]
    public void Import_GivesNewIdsWhenTheyClashWithExistingBindings()
    {
        var binding = Url("https://a.example");

        var result = Import(BindingsExchange.Export([binding]), existingIds: [binding.Id]);

        Assert.NotEqual(binding.Id, Assert.Single(result.Bindings).Id);
    }

    [Fact]
    public void Import_AcceptsAWholeConfigFile()
    {
        var config = new AppConfig();
        config.Settings.Paused = true;
        config.Bindings.Add(Url("https://a.example"));

        var result = Import(ConfigJson.Serialize(config));

        Assert.Null(result.Error);
        Assert.Single(result.Bindings);
    }

    [Fact]
    public void Import_RejectsFilesOverOneMegabyte()
    {
        var padding = new string(' ', BindingsExchange.MaxImportBytes);

        var result = Import(BindingsExchange.Export([Url("https://a.example")]) + padding);

        Assert.Equal(ImportError.TooLarge, result.Error);
        Assert.Empty(result.Bindings);
    }

    [Theory]
    [InlineData("not json")]
    [InlineData("""{ "bindings": [ { "shortcut": { "key": "F13" }, "action": { "type": "macro", "target": "x" } } ] }""")]
    [InlineData("""{ "bindings": [ { "shortcut": { "key": "F13" }, "action": { "type": "url", "target": "x", "hideWindow": "yes" } } ] }""")]
    public void Import_RejectsFilesThatArentBindings(string json)
    {
        Assert.Equal(ImportError.NotABindingsFile, Import(json).Error);
    }

    [Fact]
    public void Import_RejectsInvalidBindingsAndSaysWhy()
    {
        var result = Import("""{ "bindings": [ { "shortcut": { "key": "F13" }, "action": { "type": "url", "target": "javascript:alert(1)" } } ] }""");

        Assert.Equal(ImportError.InvalidBindings, result.Error);
        Assert.Equal(ConfigProblemKind.NotWebAddress, Assert.Single(result.Problems!).Kind);
        Assert.Empty(result.Bindings);
    }

    [Fact]
    public void Import_RejectsNewerVersions()
    {
        Assert.Equal(ImportError.NewerVersion, Import("""{ "schemaVersion": 2, "bindings": [] }""").Error);
    }

    [Fact]
    public void Import_RejectsFilesWithNoBindings()
    {
        Assert.Equal(ImportError.NoBindings, Import("""{ "schemaVersion": 1, "bindings": [] }""").Error);
    }

    [Fact]
    public void Import_AcceptsAByteOrderMark()
    {
        var json = "﻿" + BindingsExchange.Export([Url("https://a.example")]);

        Assert.Null(Import(json).Error);
    }

    [Fact]
    public void Copy_MakesAnIndependentBinding()
    {
        var original = Url("https://a.example");

        var same = original.Copy();
        var duplicate = original.Copy(newId: true);
        same.Action.Target = "https://b.example";

        Assert.Equal(original.Id, same.Id);
        Assert.NotEqual(original.Id, duplicate.Id);
        Assert.Equal("https://a.example", original.Action.Target);
        Assert.Equal("https://a.example", duplicate.Action.Target);
    }

    [Fact]
    public void WindowBounds_AreSavedOnlyWhenSet()
    {
        var config = new AppConfig();
        Assert.DoesNotContain("window", ConfigJson.Serialize(config), StringComparison.Ordinal);

        config.Settings.Window = new WindowBounds { X = 10, Y = 20, Width = 960, Height = 640 };
        var again = ConfigJson.Deserialize(ConfigJson.Serialize(config));

        Assert.Equal(960, again.Settings.Window?.Width);
    }

    private static ImportResult Import(string json, IEnumerable<Guid>? existingIds = null)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return BindingsExchange.Import(stream, existingIds ?? []);
    }

    private static KeyBinding Url(string url) => new()
    {
        Shortcut = new Shortcut(ModifierKeys.None, "F13"),
        Action = new LaunchAction { Type = ActionType.Url, Target = url },
    };
}
