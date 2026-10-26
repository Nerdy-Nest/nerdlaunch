using NerdLaunch.Core;

namespace NerdLaunch.Core.Tests;

public class AppInfoTests
{
    [Fact]
    public void SettingsFolder_IsUnderNerdyNest()
    {
        var expectedEnd = Path.Combine("NerdyNest", "NerdLaunch");

        Assert.EndsWith(expectedEnd, AppInfo.SettingsFolder, StringComparison.Ordinal);
    }
}
