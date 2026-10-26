using NerdLaunch.Core.Config;
using NerdLaunch.Core.Shortcuts;

namespace NerdLaunch.Core.Tests;

public class ConfigValidatorTests
{
    [Fact]
    public void Validate_AcceptsAValidConfig()
    {
        var config = new AppConfig();
        config.Bindings.Add(Binding(ActionType.App, @"C:\Apps\app.exe"));
        config.Bindings.Add(Binding(ActionType.App, @"shell:AppsFolder\Microsoft.WindowsCalculator_8wekyb3d8bbwe!App"));
        config.Bindings.Add(Binding(ActionType.File, @"C:\Users\me\Documents"));
        config.Bindings.Add(Binding(ActionType.Url, "https://nerdy-nest.com/path?q=1"));
        config.Bindings.Add(Binding(ActionType.Command, "powershell.exe"));

        Assert.Empty(ConfigValidator.Validate(config));
    }

    [Fact]
    public void Validate_ReportsBadSchemaVersion()
    {
        var config = new AppConfig { SchemaVersion = 0 };

        AssertSingleProblem(config, "schemaVersion", ConfigProblemKind.InvalidSchemaVersion);
    }

    [Fact]
    public void Validate_ReportsMissingAndDuplicateIds()
    {
        var config = new AppConfig();
        var first = Binding(ActionType.Url, "https://a.example");
        var missing = Binding(ActionType.Url, "https://b.example");
        missing.Id = Guid.Empty;
        var duplicate = Binding(ActionType.Url, "https://c.example");
        duplicate.Id = first.Id;
        config.Bindings.AddRange([first, missing, duplicate]);

        var problems = ConfigValidator.Validate(config);

        Assert.Equal(2, problems.Count);
        Assert.Contains(new ConfigProblem("bindings[1].id", ConfigProblemKind.MissingId), problems);
        Assert.Contains(new ConfigProblem("bindings[2].id", ConfigProblemKind.DuplicateId, first.Id), problems);
    }

    [Fact]
    public void Validate_ReportsUnsupportedKey()
    {
        var config = new AppConfig();
        var binding = Binding(ActionType.Url, "https://a.example");
        binding.Shortcut = new Shortcut(ModifierKeys.None, "F25");
        config.Bindings.Add(binding);

        AssertSingleProblem(config, "bindings[0].shortcut.key", ConfigProblemKind.UnsupportedKey);
    }

    [Fact]
    public void Validate_ReportsUnknownEnumValues()
    {
        var config = new AppConfig();
        var binding = Binding(ActionType.App, "app.exe");
        binding.Action.Type = (ActionType)7;
        binding.Action.IfRunning = (IfRunning)9;
        config.Settings.Theme = (AppTheme)5;
        config.Bindings.Add(binding);

        var problems = ConfigValidator.Validate(config);

        Assert.Contains(new ConfigProblem("settings.theme", ConfigProblemKind.UnknownValue), problems);
        Assert.Contains(new ConfigProblem("bindings[0].action.type", ConfigProblemKind.UnknownActionType, binding.Id), problems);
        Assert.Contains(new ConfigProblem("bindings[0].action.ifRunning", ConfigProblemKind.UnknownValue, binding.Id), problems);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Validate_ReportsMissingTarget(string target)
    {
        var config = new AppConfig();
        config.Bindings.Add(Binding(ActionType.File, target));

        AssertSingleProblem(config, "bindings[0].action.target", ConfigProblemKind.MissingTarget);
    }

    [Theory]
    [InlineData("nerdy-nest.com")]
    [InlineData("ftp://nerdy-nest.com")]
    [InlineData("file:///C:/Windows/System32/calc.exe")]
    [InlineData("javascript:alert(1)")]
    [InlineData(@"C:\Windows\notepad.exe")]
    [InlineData("https://")]
    public void Validate_OnlyAllowsHttpAndHttpsWebsites(string target)
    {
        var config = new AppConfig();
        config.Bindings.Add(Binding(ActionType.Url, target));

        AssertSingleProblem(config, "bindings[0].action.target", ConfigProblemKind.NotWebAddress);
    }

    [Fact]
    public void Validate_ReportsTextThatIsTooLong()
    {
        var config = new AppConfig();
        var binding = Binding(ActionType.Command, "cmd.exe");
        binding.Name = new string('n', ConfigValidator.MaxNameLength + 1);
        binding.Action.Arguments = new string('a', ConfigValidator.MaxTextLength + 1);
        config.Bindings.Add(binding);

        var problems = ConfigValidator.Validate(config);

        Assert.Equal(2, problems.Count);
        Assert.Contains(new ConfigProblem("bindings[0].name", ConfigProblemKind.TooLong, binding.Id), problems);
        Assert.Contains(new ConfigProblem("bindings[0].action.arguments", ConfigProblemKind.TooLong, binding.Id), problems);
    }

    private static void AssertSingleProblem(AppConfig config, string path, ConfigProblemKind kind)
    {
        var problem = Assert.Single(ConfigValidator.Validate(config));
        Assert.Equal(path, problem.Path);
        Assert.Equal(kind, problem.Kind);
    }

    private static KeyBinding Binding(ActionType type, string target) => new()
    {
        Shortcut = new Shortcut(ModifierKeys.None, "F13"),
        Action = new LaunchAction { Type = type, Target = target },
    };
}
