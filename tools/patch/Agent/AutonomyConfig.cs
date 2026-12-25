using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace EscapeReality.Agent;

public sealed record AutonomyConfig(
    bool Enabled = false,
    string Profile = "strict",
    bool AllowDestructive = false,
    int MaxMinutes = 25,
    int MaxReplans = 10)
{
    static readonly string[] DefaultAllowlist =
        ["git", "dotnet", "node", "npm", "pwsh", "powershell", "dir", "type", "where", "Get-ChildItem"];

    public static string Path => System.IO.Path.Combine(
        System.IO.Path.GetDirectoryName(Audit.Dir)!, "config.json");

    public static AutonomyConfig Load()
    {
        var cfg = new AutonomyConfig();
        try
        {
            if (File.Exists(Path))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(Path));
                if (doc.RootElement.TryGetProperty("autonomy", out var a))
                    cfg = new AutonomyConfig(
                        a.TryGetProperty("enabled", out var e) && e.ValueKind == JsonValueKind.True,
                        a.TryGetProperty("profile", out var p) ? (p.GetString() ?? "strict") : "strict",
                        a.TryGetProperty("allowDestructive", out var d) && d.ValueKind == JsonValueKind.True,
                        a.TryGetProperty("maxMinutes", out var m) && m.TryGetInt32(out var mm) ? Math.Clamp(mm, 1, 240) : 25,
                        a.TryGetProperty("maxReplans", out var r) && r.TryGetInt32(out var rr) ? Math.Clamp(rr, 0, 50) : 10);
            }
        }
        catch (Exception) { }

        if (Environment.GetEnvironmentVariable("ER_AUTONOMY") is "1" or "true")
            cfg = cfg with { Enabled = true };
        var profile = Environment.GetEnvironmentVariable("ER_PROFILE");
        if (!string.IsNullOrWhiteSpace(profile)) cfg = cfg with { Profile = profile };
        if (Environment.GetEnvironmentVariable("ER_ALLOW_DESTRUCTIVE") is "1" or "true")
            cfg = cfg with { AllowDestructive = true };
        if (int.TryParse(Environment.GetEnvironmentVariable("ER_AUTONOMY_MINUTES"), out var minutes))
            cfg = cfg with { MaxMinutes = Math.Clamp(minutes, 1, 240) };
        return cfg;
    }

    public void Save()
    {
        try
        {
            JsonObject root = File.Exists(Path)
                ? JsonNode.Parse(File.ReadAllText(Path)) as JsonObject ?? new JsonObject()
                : new JsonObject();
            root["autonomy"] = new JsonObject
            {
                ["enabled"] = Enabled,
                ["profile"] = Profile,
                ["allowDestructive"] = AllowDestructive,
                ["maxMinutes"] = MaxMinutes,
                ["maxReplans"] = MaxReplans
            };
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path)!);
            File.WriteAllText(Path, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
        }
        catch (Exception) { }
    }

    public List<string> Validate(){
        var errors=ToPolicy().SelfTest();
        if(Profile?.ToLowerInvariant() is not ("permissive" or "strict"))errors.Add("Unknown autonomy profile");
        if(MaxMinutes is <1 or >240 || MaxReplans is <0 or >50)errors.Add("Invalid autonomy limits");
        return errors;
    }

    public AutonomyPolicy ToPolicy() => new()
    {
        MaxTier = AllowDestructive ? AutonomyTier.Destructive : AutonomyTier.Desktop,
        PermissiveShell = string.Equals(Profile,"permissive", StringComparison.OrdinalIgnoreCase),
        AllowDestructive = AllowDestructive,
        ShellAllowlist = new HashSet<string>(DefaultAllowlist, StringComparer.OrdinalIgnoreCase)
    };
}
