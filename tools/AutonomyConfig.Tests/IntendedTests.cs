using System;
using System.IO;
using System.Text.Json;
using EscapeReality.Agent;
using Xunit;

[Collection("env")]
[Trait("suite", "intended")]
public sealed class IntendedTests
{
    // PROVISIONAL (E)
    [Theory]
    [InlineData("True")]
    [InlineData("TRUE")]
    [Trait("provisional", "E")]
    public void EnvTrueIsCaseInsensitive_Provisional(string value)
    {
        using var env = new EnvScope().Set("ER_AUTONOMY", value);
        using var dir = new TempDir();
        Assert.True(AutonomyConfig.Load(dir.File()).Enabled);
    }

    // PROVISIONAL (B)
    [Theory]
    [InlineData("All")]
    [InlineData(" all ")]
    [Trait("provisional", "B")]
    public void AllModeNormalizesCaseAndWhitespace_Provisional(string mode)
    {
        var config = new AutonomyConfig(AllowDestructive: false).ForRun(mode);
        Assert.True(config.Enabled);
        Assert.True(config.AllowDestructive);
        Assert.Equal("permissive", config.Profile);
    }

    [Fact]
    public void ValidationNamesProfileAndValue()
    {
        var errors = new AutonomyConfig(Profile: "bogus").Validate();
        Assert.Contains(errors, e => e.Contains("profile", StringComparison.OrdinalIgnoreCase) && e.Contains("bogus"));
    }

    // PROVISIONAL (E)
    [Theory]
    [InlineData(false, "1", true)]
    [InlineData(true, "0", true)]
    [InlineData(false, "0", false)]
    [InlineData(true, null, true)]
    [Trait("provisional", "E")]
    public void DestructiveEnvOnlyEnables_Provisional(bool fileValue, string? envValue, bool expected)
    {
        using var env = new EnvScope().Set("ER_ALLOW_DESTRUCTIVE", envValue);
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), JsonSerializer.Serialize(new { autonomy = new { allowDestructive = fileValue } }));
        Assert.Equal(expected, AutonomyConfig.Load(dir.File()).AllowDestructive);
    }

    // The internal ConfigDir seam is not present yet.
    [Fact]
    public void ConfigDirectoryResolvesRootsRelativeAndTrailingSeparators()
    {
        var method = typeof(AutonomyConfig).GetMethod("ConfigDir", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
        Assert.NotNull(method);
        using var dir = new TempDir();
        string Resolve(string input) => (string)method!.Invoke(null, new object[] { input, dir.Path })!;
        var root = Path.GetPathRoot(dir.Path)!;
        Assert.Equal(root, Resolve(root));
        Assert.Equal(dir.Path, Resolve("audit"));
        Assert.Equal(dir.Path, Resolve(Path.Combine(dir.Path, "audit") + Path.DirectorySeparatorChar));
        Assert.Equal(Path.Combine(dir.Path, "EscapeReality"), Resolve(""));
    }
    private static AutonomyConfig LoadConfig(string path) => AutonomyConfig.Load(path);

    [Theory]
    [InlineData("[1,2]")]
    [InlineData("42")]
    [InlineData("{")]
    public void MalformedRootReturnsDefaults(string json)
    {
        using var env = new EnvScope();
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), json);
        var cfg = LoadConfig(dir.File());
        Assert.Equal(new AutonomyConfig(), cfg);
    }

    [Fact]
    public void UnreadableFileReturnsDefaults()
    {
        using var env = new EnvScope();
        using var dir = new TempDir();
        using var locked = new FileStream(dir.File(), FileMode.Create, FileAccess.ReadWrite, FileShare.None);
        var cfg = LoadConfig(dir.File());
        Assert.Equal(new AutonomyConfig(), cfg);
    }

    [Fact]
    public void InvalidFileProfileFallsBackToStrict()
    {
        using var env = new EnvScope();
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), "{\"autonomy\":{\"profile\":\"bogus\"}}");
        var cfg = LoadConfig(dir.File());
        Assert.Equal("strict", cfg.Profile);
    }
    // PROVISIONAL (B)
    [Theory]
    [InlineData("all")]
    [InlineData("All")]
    [InlineData(" all ")]
    [Trait("provisional", "B")]
    public void AllModeReportsEscalation_Provisional(string mode)
    {
        var result = new AutonomyConfig(AllowDestructive: false).ForRun(mode);
        Assert.True(result.AllowDestructive);
        Assert.True(result.Enabled);
        Assert.Equal("permissive", result.Profile);
    }
    [Fact]
    public void SaveCreatesMissingDirectory()
    {
        using var dir = new TempDir();
        var path = System.IO.Path.Combine(dir.Path, "nested", "config.json");
        new AutonomyConfig().Save(path);
        Assert.True(File.Exists(path));
        }
    [Fact]
    public void SaveFailureReturnsFalseAndKeepsExistingFile()
    {
        using var dir = new TempDir();
        var path = dir.File();
        const string original = "{\"keep\":1}";
        File.WriteAllText(path, original);
        using var locked = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None);
        var result = new AutonomyConfig().Save(path);
        locked.Dispose();
        Assert.False(result);
        Assert.Equal(original, File.ReadAllText(path));
    }
    [Fact]
    public void ValidationNamesEachLimitAndValue()
    {
        var errors = new AutonomyConfig(MaxMinutes: 0, MaxReplans: -1).Validate();
        Assert.Contains(errors, e => e.Contains("MaxMinutes", StringComparison.OrdinalIgnoreCase) && e.Contains("0"));
        Assert.Contains(errors, e => e.Contains("MaxReplans", StringComparison.OrdinalIgnoreCase) && e.Contains("-1"));
        }
        

    [Theory]
    [InlineData("[1,2]")]
    [InlineData("42")]
    [InlineData("{")]
    public void SaveOverNonObjectReturnsFalse(string json)
    {
        using var dir = new TempDir();
        File.WriteAllText(dir.File(), json);
        var result = new AutonomyConfig().Save(dir.File());
        Assert.False(result);
        Assert.Equal(json, File.ReadAllText(dir.File()));
    }

}
