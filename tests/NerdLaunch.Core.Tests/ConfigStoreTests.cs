using NerdLaunch.Core.Config;
using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Tests;

public sealed class ConfigStoreTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "NerdLaunchTests", Guid.NewGuid().ToString("N"));

    public void Dispose()
    {
        if (Directory.Exists(_folder))
        {
            Directory.Delete(_folder, recursive: true);
        }
    }

    [Fact]
    public void Load_WithNoFile_ReturnsDefaults()
    {
        var result = new ConfigStore(_folder).Load();

        Assert.Equal(ConfigLoadStatus.NotFound, result.Status);
        Assert.Empty(result.Config.Bindings);
        Assert.False(result.IsReadOnly);
    }

    [Fact]
    public void CanWrite_MakesTheFolderAndLeavesNothingInIt()
    {
        Assert.True(new ConfigStore(_folder).CanWrite());
        Assert.Empty(Directory.EnumerateFileSystemEntries(_folder));
    }

    [Fact]
    public void CanWrite_WhenTheFolderCannotBeMade_IsFalse()
    {
        // A file where the folder should be.
        Directory.CreateDirectory(_folder);
        var notAFolder = Path.Combine(_folder, "file");
        File.WriteAllText(notAFolder, "");

        Assert.False(new ConfigStore(notAFolder).CanWrite());
    }

    [Fact]
    public void Save_ThenLoad_RoundTrips()
    {
        var store = new ConfigStore(_folder);
        var config = new AppConfig();
        config.Settings.Theme = AppTheme.Dark;
        config.Bindings.Add(Binding("F13", "https://nerdy-nest.com"));

        store.Save(config);
        var result = store.Load();

        Assert.Equal(ConfigLoadStatus.Loaded, result.Status);
        Assert.Empty(result.Problems);
        Assert.Equal(AppTheme.Dark, result.Config.Settings.Theme);
        Assert.Equal(config.Bindings[0].Id, Assert.Single(result.Config.Bindings).Id);
        Assert.False(File.Exists(store.TempPath));
    }

    [Fact]
    public void Save_KeepsThePreviousFileAsBackup()
    {
        var store = new ConfigStore(_folder);
        var config = new AppConfig();
        config.Bindings.Add(Binding("F13", "https://first.example"));
        store.Save(config);
        var firstFile = File.ReadAllText(store.ConfigPath);

        config.Bindings.Add(Binding("F14", "https://second.example"));
        store.Save(config);

        Assert.Equal(firstFile, File.ReadAllText(store.BackupPath));
        Assert.Equal(2, store.Load().Config.Bindings.Count);
        Assert.False(File.Exists(store.TempPath));
    }

    [Fact]
    public void Save_WritesUtf8WithoutByteOrderMark()
    {
        var store = new ConfigStore(_folder);

        store.Save(new AppConfig());

        Assert.Equal((byte)'{', File.ReadAllBytes(store.ConfigPath)[0]);
    }

    [Fact]
    public void Load_BrokenFile_IsKeptAsideAndNotOverwritten()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 10, 26, 15, 30, 0, TimeSpan.Zero));
        var store = new ConfigStore(_folder, time);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.ConfigPath, "{ this is not json");

        var result = store.Load();

        Assert.Equal(ConfigLoadStatus.Invalid, result.Status);
        Assert.Empty(result.Config.Bindings);
        Assert.NotNull(result.ErrorMessage);
        Assert.Equal(store.ConfigPath + ".invalid-2026-10-26-153000", result.InvalidFileMovedTo);
        Assert.Equal("{ this is not json", File.ReadAllText(result.InvalidFileMovedTo!));
        Assert.False(File.Exists(store.ConfigPath));

        // Reported once: the next load starts fresh.
        Assert.Equal(ConfigLoadStatus.NotFound, store.Load().Status);
    }

    [Fact]
    public void Load_BrokenFileTwiceInOneSecond_KeepsBoth()
    {
        var time = new FixedTimeProvider(new DateTimeOffset(2026, 10, 26, 15, 30, 0, TimeSpan.Zero));
        var store = new ConfigStore(_folder, time);
        Directory.CreateDirectory(_folder);

        File.WriteAllText(store.ConfigPath, "first");
        var first = store.Load().InvalidFileMovedTo;
        File.WriteAllText(store.ConfigPath, "second");
        var second = store.Load().InvalidFileMovedTo;

        Assert.NotEqual(first, second);
        Assert.Equal("first", File.ReadAllText(first!));
        Assert.Equal("second", File.ReadAllText(second!));
    }

    [Fact]
    public void Load_BrokenFileThatCannotBeMoved_IsUnreadableAndKept()
    {
        var store = new ConfigStore(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.ConfigPath, "{ this is not json");

        // Another program has it open for reading: it can be read, but not moved.
        using (new FileStream(store.ConfigPath, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            var result = store.Load();

            Assert.Equal(ConfigLoadStatus.Unreadable, result.Status);
            Assert.True(result.IsReadOnly);
            Assert.Null(result.InvalidFileMovedTo);
            Assert.NotNull(result.ErrorMessage);
            Assert.Empty(result.Config.Bindings);
        }

        Assert.Equal("{ this is not json", File.ReadAllText(store.ConfigPath));
        Assert.Single(Directory.GetFiles(_folder));

        // Once it is free, the next load moves it aside as usual.
        Assert.Equal(ConfigLoadStatus.Invalid, store.Load().Status);
    }

    [Fact]
    public void Load_BrokenFileMovedAsideByTheOtherProgram_IsNotFound()
    {
        var store = new ConfigStore(_folder, new MovesFileAwayTimeProvider(() => File.Delete(Path.Combine(_folder, AppInfo.ConfigFileName))));
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.ConfigPath, "{ this is not json");

        var result = store.Load();

        Assert.Equal(ConfigLoadStatus.NotFound, result.Status);
        Assert.False(result.IsReadOnly);
        Assert.Null(result.InvalidFileMovedTo);
    }

    [Fact]
    public void Load_ValidJsonWithBadValues_LoadsAndReportsProblems()
    {
        var store = new ConfigStore(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.ConfigPath, """
            { "schemaVersion": 1, "bindings": [ { "shortcut": { "key": "F13" }, "action": { "type": "url", "target": "ftp://x" } } ] }
            """);

        var result = store.Load();

        Assert.Equal(ConfigLoadStatus.Loaded, result.Status);
        Assert.Single(result.Config.Bindings);
        Assert.Equal(ConfigProblemKind.NotWebAddress, Assert.Single(result.Problems).Kind);
        Assert.True(File.Exists(store.ConfigPath));
    }

    [Fact]
    public void Load_NewerSchemaVersion_IsReadOnlyAndUntouched()
    {
        var store = new ConfigStore(_folder);
        Directory.CreateDirectory(_folder);
        const string newer = """
            { "schemaVersion": 2, "bindings": [ { "shortcut": { "key": "F13" }, "action": { "type": "macro", "target": "x" } } ] }
            """;
        File.WriteAllText(store.ConfigPath, newer);

        var result = store.Load();

        Assert.Equal(ConfigLoadStatus.NewerVersion, result.Status);
        Assert.True(result.IsReadOnly);
        Assert.Null(result.InvalidFileMovedTo);
        Assert.Equal(newer, File.ReadAllText(store.ConfigPath));
        Assert.Throws<InvalidOperationException>(() => store.Save(new AppConfig { SchemaVersion = 2 }));
    }

    [Fact]
    public void Load_NewerSchemaVersionThatParses_ShowsItsBindings()
    {
        var store = new ConfigStore(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.ConfigPath, """
            { "schemaVersion": 2, "newThing": true, "bindings": [ { "shortcut": { "key": "F13" }, "action": { "type": "url", "target": "https://a.example" } } ] }
            """);

        var result = store.Load();

        Assert.Equal(ConfigLoadStatus.NewerVersion, result.Status);
        Assert.Single(result.Config.Bindings);
    }

    [Fact]
    public void Load_LockedFile_IsUnreadableAndReadOnly()
    {
        var store = new ConfigStore(_folder);
        store.Save(new AppConfig());

        using (new FileStream(store.ConfigPath, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            var result = store.Load();

            Assert.Equal(ConfigLoadStatus.Unreadable, result.Status);
            Assert.True(result.IsReadOnly);
        }

        Assert.Equal(ConfigLoadStatus.Loaded, store.Load().Status);
    }

    private static KeyBinding Binding(string shortcut, string url) => new()
    {
        Shortcut = Shortcut.TryParse(shortcut, out var s) ? s : throw new ArgumentException(shortcut),
        Action = new LaunchAction { Type = ActionType.Url, Target = url },
    };

    private sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }

    /// <summary>
    /// Stands in for the settings app and the agent racing to move the same
    /// broken file: the store reads the time just before it moves the file, so
    /// the file disappears at that moment.
    /// </summary>
    private sealed class MovesFileAwayTimeProvider(Action moveFileAway) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow()
        {
            moveFileAway();
            return new DateTimeOffset(2026, 10, 26, 15, 30, 0, TimeSpan.Zero);
        }

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
