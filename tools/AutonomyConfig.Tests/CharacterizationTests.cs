using System;
using System.IO;
using System.Text.Json;
using EscapeReality.Agent;
using Xunit;

[Collection("env")]
public sealed class CharacterizationTests
{
    // PROVISIONAL (E)
    [Theory]
    [InlineData("True", true)]
    [InlineData("yes", false)]
    [Trait("provisional", "E")]
    public void EnvEnabledAcceptsTrueCaseInsensitively_Provisional(string value, bool expected)
    {
    using var env = new EnvScope().Set("ER_AUTONOMY", value);
    using var dir = new TempDir();
    Assert.Equal(expected, AutonomyConfig.Load(dir.File()).Enabled);
    }

    // PROVISIONAL (E)
    [Fact]
    public void EnvProfileWithTrailingSpaceFallsBackToStrict()
    {
        using var env = new EnvScope().Set("ER_PROFILE", "permissive ");
        using var dir = new TempDir();
        var cfg = AutonomyConfig.Load(dir.File());
        Assert.Equal("strict", cfg.Profile);
        Assert.False(cfg.ToPolicy().PermissiveShell);
    }

    // PROVISIONAL (B)
    [Theory]
    [InlineData("all", true)]
    [InlineData("All", true)]
    [InlineData(" all ", true)]
    [InlineData("ALL", true)]
    [InlineData("some", false)]
    [Trait("provisional", "B")]
    public void OnlyNormalizedAllEscalates_Provisional(string mode, bool escalates)
    {
        var cfg = new AutonomyConfig(AllowDestructive: false).ForRun(mode);
        Assert.Equal(escalates, cfg.Enabled);
        Assert.Equal(escalates, cfg.AllowDestructive);
        Assert.Equal(escalates ? "permissive" : "strict", cfg.Profile);
    }

    [Theory]
    [InlineData("[1,2]")]
    [InlineData("42")]
    [InlineData("{")]
    public void NonObjectOrTruncatedRootReturnsDefaults(string json)
    {
        using var env = new EnvScope();
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), json);
        Assert.Equal(new AutonomyConfig(), AutonomyConfig.Load(dir.File()));
    }
    // PROVISIONAL (E)
    [Theory]
    [InlineData(false, null, false)]
    [InlineData(true, null, true)]
    [InlineData(false, "true", true)]
    [InlineData(true, "false", true)]
    [Trait("provisional", "E")]
    public void EnabledEnvironmentPrecedence_Provisional(bool fileEnabled, string? value, bool expected)
    {
        using var env = new EnvScope().Set("ER_AUTONOMY", value);
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), JsonSerializer.Serialize(new { autonomy = new { enabled = fileEnabled } }));
        Assert.Equal(expected, AutonomyConfig.Load(dir.File()).Enabled);
    }

    [Fact]
    public void StringBooleanIsAcceptedAndLimitsClamp()
    {
        using var env = new EnvScope();
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), JsonSerializer.Serialize(new { autonomy = new { enabled = "true", maxMinutes = -9, maxReplans = 99 } }));
        var cfg = AutonomyConfig.Load(dir.File());
        Assert.True(cfg.Enabled);
        Assert.Equal(1, cfg.MaxMinutes);
        Assert.Equal(50, cfg.MaxReplans);
    }

    [Fact]
    public void SaveOverArrayReturnsFalseAndPreservesRoot()
    {
        using var dir = new TempDir();
        const string json = "[1,2]";
        File.WriteAllText(dir.File(), json);
        Assert.False(new AutonomyConfig().Save(dir.File()));
        Assert.Equal(json, File.ReadAllText(dir.File()));
    }

    [Fact]
    public void SavePreservesUnrelatedKeys()
    {
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), JsonSerializer.Serialize(new { other = 42 }));
        new AutonomyConfig().Save(dir.File());
        using var doc = JsonDocument.Parse(File.ReadAllText(dir.File()));
        Assert.Equal(42, doc.RootElement.GetProperty("other").GetInt32());
    }

    [Fact]
    public void ValidateUsesProfileError() => Assert.Contains(new AutonomyConfig(Profile: "bad").Validate(), e => e.Contains("Unknown autonomy profile: 'bad'", StringComparison.OrdinalIgnoreCase));
    [Fact]
    public void FrozenDirectoryNameExpression()
    {
        Assert.Equal("", Path.GetDirectoryName("audit"));
        Assert.Null(Path.GetDirectoryName(Path.GetPathRoot(Path.GetFullPath("."))!));
        Assert.Throws<ArgumentNullException>(() => Path.Combine(Path.GetDirectoryName("")!, "config.json"));
        }

    // PROVISIONAL (E)
    [Theory]
    [InlineData("ER_AUTONOMY", "enabled", "false", "1", "True")]
    [InlineData("ER_AUTONOMY", "enabled", "true", "0", "True")]
    [InlineData("ER_AUTONOMY", "enabled", "false", "0", "False")]
    [InlineData("ER_AUTONOMY", "enabled", "true", null, "True")]
    [InlineData("ER_AUTONOMY", "enabled", "false", null, "False")]
    [InlineData("ER_ALLOW_DESTRUCTIVE", "allowDestructive", "false", "1", "True")]
    [InlineData("ER_ALLOW_DESTRUCTIVE", "allowDestructive", "true", "0", "True")]
    [InlineData("ER_ALLOW_DESTRUCTIVE", "allowDestructive", "false", null, "False")]
    [InlineData("ER_ALLOW_DESTRUCTIVE", "allowDestructive", "true", null, "True")]
    [InlineData("ER_PROFILE", "profile", "\"strict\"", "permissive", "permissive")]
    [InlineData("ER_PROFILE", "profile", "\"permissive\"", "strict", "strict")]
    [InlineData("ER_PROFILE", "profile", "\"strict\"", null, "strict")]
    [InlineData("ER_PROFILE", "profile", "\"permissive\"", null, "permissive")]
    [InlineData("ER_AUTONOMY_MINUTES", "maxMinutes", "10", "60", "60")]
    [InlineData("ER_AUTONOMY_MINUTES", "maxMinutes", "60", "10", "10")]
    [InlineData("ER_AUTONOMY_MINUTES", "maxMinutes", "10", null, "10")]
    [InlineData("ER_AUTONOMY_MINUTES", "maxMinutes", "60", null, "60")]
    [Trait("provisional", "E")]
    public void EnvironmentPrecedenceMatrix_Provisional(string variable, string key, string json, string? envValue, string expected)
    {
        using var env = new EnvScope().Set(variable, envValue);
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), "{\"autonomy\":{\"" + key + "\":" + json + "}}");
        var cfg = AutonomyConfig.Load(dir.File());
        var actual = variable switch { "ER_AUTONOMY" => cfg.Enabled.ToString(), "ER_ALLOW_DESTRUCTIVE" => cfg.AllowDestructive.ToString(), "ER_PROFILE" => cfg.Profile, _ => cfg.MaxMinutes.ToString() };
        Assert.Equal(expected, actual);
        }
        
    }
