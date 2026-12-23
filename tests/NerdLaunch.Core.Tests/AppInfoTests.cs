using NerdLaunch.Core;

namespace NerdLaunch.Core.Tests;

public sealed class AppInfoTests : IDisposable
{
    private readonly string _folder = Path.Combine(Path.GetTempPath(), "NerdLaunchTests", Guid.NewGuid().ToString("N"));

    public AppInfoTests()
    {
        Directory.CreateDirectory(_folder);
    }

    public void Dispose() => Directory.Delete(_folder, recursive: true);

    [Fact]
    public void SettingsFolder_IsUnderNerdyNest()
    {
        var expectedEnd = Path.Combine("NerdyNest", "NerdLaunch");

        Assert.EndsWith(expectedEnd, AppInfo.SettingsFolder, StringComparison.Ordinal);
    }

    [Fact]
    public void IsPortable_OnlyWithTheMarkerFile()
    {
        Assert.False(AppInfo.IsPortableIn(_folder));

        File.WriteAllText(Path.Combine(_folder, AppInfo.PortableMarkerFileName), "");

        Assert.True(AppInfo.IsPortableIn(_folder));
    }

    [Fact]
    public void SettingsFolder_WhenPortable_IsNextToThePrograms()
    {
        Assert.Equal(Path.Combine(_folder, "Data"), AppInfo.SettingsFolderFor(_folder, portable: true));
    }

    [Fact]
    public void SettingsFolder_WhenNotPortable_IgnoresTheProgramFolder()
    {
        Assert.Equal(AppInfo.SettingsFolder, AppInfo.SettingsFolderFor(_folder, portable: false));
    }

    [Fact]
    public void InstanceSuffix_WhenNotPortable_IsEmpty()
    {
        // The installer finds the running agent by its name without a suffix.
        Assert.Equal("", AppInfo.InstanceSuffixFor(_folder, portable: false));
    }

    [Fact]
    public void InstanceSuffix_WhenPortable_IsDifferentForEachFolder()
    {
        var one = AppInfo.InstanceSuffixFor(_folder, portable: true);
        var two = AppInfo.InstanceSuffixFor(_folder + "2", portable: true);

        Assert.NotEqual("", one);
        Assert.NotEqual(one, two);
    }

    [Fact]
    public void InstanceSuffix_IgnoresCaseAndTrailingSeparator()
    {
        var suffix = AppInfo.InstanceSuffixFor(_folder, portable: true);

        Assert.Equal(suffix, AppInfo.InstanceSuffixFor(_folder.ToUpperInvariant() + Path.DirectorySeparatorChar, portable: true));
    }
}
