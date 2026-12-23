using System.Text.Json;
using NerdLaunch.Core.Config;
using NerdLaunch.Core.Status;

namespace NerdLaunch.Core.Tests;

public sealed class StatusStoreTests : IDisposable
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
    public void Load_WithNoFile_ReturnsNull()
    {
        Assert.Null(new StatusStore(_folder).Load());
    }

    [Fact]
    public void Save_ThenLoad_RoundTrips()
    {
        var store = new StatusStore(_folder);
        var id = Guid.NewGuid();
        var status = new AgentStatus
        {
            Paused = true,
            ConfigStatus = ConfigLoadStatus.Invalid,
            InvalidConfigMovedTo = @"C:\x\config.json.invalid-2026-10-26-153000",
        };
        status.Bindings.Add(new BindingStatus
        {
            Id = id,
            Hotkey = HotkeyState.InUseByOtherApp,
            LastActionError = new ActionError { Kind = ActionErrorKind.Cancelled, ErrorCode = 1223 },
        });

        store.Save(status);
        var loaded = store.Load();

        Assert.NotNull(loaded);
        Assert.True(loaded.Paused);
        Assert.Equal(ConfigLoadStatus.Invalid, loaded.ConfigStatus);
        Assert.Equal(status.InvalidConfigMovedTo, loaded.InvalidConfigMovedTo);
        var binding = Assert.Single(loaded.Bindings);
        Assert.Equal(id, binding.Id);
        Assert.Equal(HotkeyState.InUseByOtherApp, binding.Hotkey);
        Assert.Equal(ActionErrorKind.Cancelled, binding.LastActionError?.Kind);
        Assert.False(File.Exists(store.StatusPath + ".tmp"));
    }

    [Fact]
    public void Save_UsesReadableNames()
    {
        var store = new StatusStore(_folder);
        var status = new AgentStatus { ConfigStatus = ConfigLoadStatus.NewerVersion };
        status.Bindings.Add(new BindingStatus { Id = Guid.NewGuid(), Hotkey = HotkeyState.UsedByOtherBinding });

        store.Save(status);
        using var json = JsonDocument.Parse(File.ReadAllText(store.StatusPath));

        Assert.Equal("newerVersion", json.RootElement.GetProperty("configStatus").GetString());
        Assert.Equal("usedByOtherBinding", json.RootElement.GetProperty("bindings")[0].GetProperty("hotkey").GetString());
    }

    [Fact]
    public void ActiveCount_CountsRegisteredHotkeys()
    {
        var status = new AgentStatus();
        status.Bindings.Add(new BindingStatus { Hotkey = HotkeyState.Registered });
        status.Bindings.Add(new BindingStatus { Hotkey = HotkeyState.Disabled });
        status.Bindings.Add(new BindingStatus { Hotkey = HotkeyState.Registered });

        Assert.Equal(2, status.ActiveCount);
    }

    [Fact]
    public void Load_BrokenFile_ReturnsNull()
    {
        var store = new StatusStore(_folder);
        Directory.CreateDirectory(_folder);
        File.WriteAllText(store.StatusPath, "{ broken");

        Assert.Null(store.Load());
    }

    // The settings app reads as soon as it hears of a write, so a read can
    // still be going on when the agent writes again.
    [Fact]
    public async Task Save_WhileTheFileIsBeingRead_WaitsAndReplacesIt()
    {
        var store = new StatusStore(_folder);
        store.Save(new AgentStatus());

        var reader = new FileStream(store.StatusPath, FileMode.Open, FileAccess.Read, FileShare.Read);
        var save = Task.Run(() => store.Save(new AgentStatus { Suspended = true }), TestContext.Current.CancellationToken);
        await Task.Delay(50, TestContext.Current.CancellationToken);
        await reader.DisposeAsync();
        await save;

        Assert.True(store.Load()?.Suspended);
        Assert.False(File.Exists(store.StatusPath + ".tmp"));
    }
}
