using NerdLaunch.Core.Config;
using NerdLaunch.Core.Logging;
using NerdLaunch.Core.Status;

namespace NerdLaunch.Core.Tests;

public sealed class TroubleshootingLogTests : IDisposable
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
    public void WhenOff_WritesNothing()
    {
        var log = new TroubleshootingLog(_folder);

        log.ActionFailed(ActionType.App, ActionErrorKind.NotFound, 2);
        log.UnexpectedError(new InvalidOperationException());

        Assert.False(File.Exists(log.LogPath));
    }

    [Fact]
    public void WhenOn_WritesOneLinePerEvent()
    {
        var log = new TroubleshootingLog(_folder, new FixedTimeProvider()) { Enabled = true };

        log.ActionFailed(ActionType.Command, ActionErrorKind.Cancelled, 1223);
        log.HotkeyFailed(HotkeyState.InUseByOtherApp, null);
        log.ConfigNotLoaded(ConfigLoadStatus.Unreadable);
        log.ConfigProblemFound(ConfigProblemKind.NotWebAddress);

        Assert.Equal(
            [
                "2026-10-26 15:30:00 +00:00 action-failed type=Command kind=Cancelled code=1223",
                "2026-10-26 15:30:00 +00:00 hotkey-failed state=InUseByOtherApp",
                "2026-10-26 15:30:00 +00:00 config-not-loaded status=Unreadable",
                "2026-10-26 15:30:00 +00:00 config-problem kind=NotWebAddress",
            ],
            File.ReadAllLines(log.LogPath));
        Assert.Equal(Path.Combine(_folder, "troubleshooting.log"), log.LogPath);
    }

    [Fact]
    public void TurnedOff_StopsWriting()
    {
        var log = new TroubleshootingLog(_folder) { Enabled = true };
        log.HotkeyFailed(HotkeyState.Failed, 5);

        log.Enabled = false;
        log.HotkeyFailed(HotkeyState.Failed, 5);

        Assert.Single(File.ReadAllLines(log.LogPath));
    }

    [Fact]
    public void UnexpectedError_RecordsTypeAndHResultButNotTheMessage()
    {
        var log = new TroubleshootingLog(_folder) { Enabled = true };

        log.UnexpectedError(new FileNotFoundException(@"Could not find C:\Users\me\Secret Project\plan.txt"));

        var line = Assert.Single(File.ReadAllLines(log.LogPath));
        Assert.EndsWith("unexpected-error type=System.IO.FileNotFoundException hresult=0x80070002", line, StringComparison.Ordinal);
        Assert.DoesNotContain("Secret", line, StringComparison.Ordinal);
    }

    [Fact]
    public void NeverGrowsPastOneMegabyte_StartsOverInstead()
    {
        var log = new TroubleshootingLog(_folder) { Enabled = true };
        Directory.CreateDirectory(_folder);
        File.WriteAllText(log.LogPath, new string('x', (int)TroubleshootingLog.MaxSizeBytes - 10));

        log.ActionFailed(ActionType.Url, ActionErrorKind.Other, 5);

        var line = Assert.Single(File.ReadAllLines(log.LogPath));
        Assert.Contains("action-failed type=Url kind=Other code=5", line, StringComparison.Ordinal);
    }

    [Fact]
    public void BelowTheCap_KeepsEarlierLines()
    {
        var log = new TroubleshootingLog(_folder) { Enabled = true };
        Directory.CreateDirectory(_folder);
        File.WriteAllText(log.LogPath, new string('x', 1000) + Environment.NewLine);

        log.ActionFailed(ActionType.Url, ActionErrorKind.Other, 5);

        Assert.Equal(2, File.ReadAllLines(log.LogPath).Length);
        Assert.True(new FileInfo(log.LogPath).Length <= TroubleshootingLog.MaxSizeBytes);
    }

    [Fact]
    public void WhenTheFolderCannotBeWritten_DoesNotThrow()
    {
        // A file where the folder should be, so the folder can't be created.
        Directory.CreateDirectory(_folder);
        var notAFolder = Path.Combine(_folder, "file");
        File.WriteAllText(notAFolder, "");
        var log = new TroubleshootingLog(notAFolder) { Enabled = true };

        log.ActionFailed(ActionType.App, ActionErrorKind.NotFound, 2);

        Assert.False(File.Exists(log.LogPath));
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 10, 26, 15, 30, 0, TimeSpan.Zero);

        public override TimeZoneInfo LocalTimeZone => TimeZoneInfo.Utc;
    }
}
