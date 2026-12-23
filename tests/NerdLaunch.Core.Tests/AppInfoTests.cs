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
    public void Programs_AreInTheInstallFolderAndItsAppFolder()
    {
        Assert.Equal(Path.Combine(_folder, "NerdLaunch.exe"), AppInfo.AgentExePathIn(_folder));
        Assert.Equal(Path.Combine(_folder, "App", "NerdLaunch.Settings.exe"), AppInfo.SettingsExePathIn(_folder));
    }

    // Both programs' view of one install. Folders are passed the way
    // AppContext.BaseDirectory gives them, with a separator at the end.

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void BothPrograms_AgreeOnTheirInstall(bool portable)
    {
        CreateInstall(_folder, portable);
        var agentSees = AppInfo.InstallFolderFor(ProgramFolder(AppInfo.AgentExePathIn(_folder)));
        var settingsSees = AppInfo.InstallFolderFor(ProgramFolder(AppInfo.SettingsExePathIn(_folder)));

        Assert.Equal(_folder, agentSees);
        Assert.Equal(_folder, settingsSees);
        Assert.Equal(portable, AppInfo.IsPortableIn(agentSees));
        Assert.Equal(portable, AppInfo.IsPortableIn(settingsSees));
        Assert.Equal(AppInfo.SettingsFolderFor(agentSees, portable), AppInfo.SettingsFolderFor(settingsSees, portable));
        Assert.Equal(AppInfo.InstanceSuffixFor(agentSees, portable), AppInfo.InstanceSuffixFor(settingsSees, portable));
        Assert.True(File.Exists(AppInfo.AgentExePathIn(settingsSees)));
        Assert.True(File.Exists(AppInfo.SettingsExePathIn(agentSees)));
    }

    [Fact]
    public void BothPrograms_AgreeWhenTheInstallFolderIsNamedApp()
    {
        var install = Path.Combine(_folder, "App");
        CreateInstall(install, portable: true);

        Assert.Equal(install, AppInfo.InstallFolderFor(ProgramFolder(AppInfo.AgentExePathIn(install))));
        Assert.Equal(install, AppInfo.InstallFolderFor(ProgramFolder(AppInfo.SettingsExePathIn(install))));
    }

    [Fact]
    public void InstallFolder_OfTheSettingsApp_DoesNotNeedTheAgent()
    {
        // So that "Start NerdLaunch" and the portable marker are looked for in the right place.
        Assert.Equal(_folder, AppInfo.InstallFolderFor(Path.Combine(_folder, "app") + Path.DirectorySeparatorChar));
    }

    [Fact]
    public void InstallFolder_CanBeTheRootOfADrive()
    {
        var root = Path.GetPathRoot(_folder)!;

        Assert.Equal(root, AppInfo.InstallFolderFor(Path.Combine(root, "App") + Path.DirectorySeparatorChar));
        Assert.Equal(root, AppInfo.InstallFolderFor(root));
    }

    [Fact]
    public void InstallFolder_InBuildOutput_IsTheProgramsOwn()
    {
        Assert.Equal(_folder, AppInfo.InstallFolderFor(_folder + Path.DirectorySeparatorChar));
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

    private static void CreateInstall(string folder, bool portable)
    {
        Directory.CreateDirectory(Path.Combine(folder, AppInfo.AppFolderName));
        File.WriteAllText(AppInfo.AgentExePathIn(folder), "");
        File.WriteAllText(AppInfo.SettingsExePathIn(folder), "");
        if (portable)
        {
            File.WriteAllText(Path.Combine(folder, AppInfo.PortableMarkerFileName), "");
        }
    }

    private static string ProgramFolder(string exePath) => Path.GetDirectoryName(exePath)! + Path.DirectorySeparatorChar;

    [Fact]
    public void InstanceSuffix_IgnoresCaseAndTrailingSeparator()
    {
        var suffix = AppInfo.InstanceSuffixFor(_folder, portable: true);

        Assert.Equal(suffix, AppInfo.InstanceSuffixFor(_folder.ToUpperInvariant() + Path.DirectorySeparatorChar, portable: true));
    }
}
