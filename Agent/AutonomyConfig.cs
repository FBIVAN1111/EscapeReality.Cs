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

    // (1) renamed from Path — no longer shadows System.IO.Path inside this class
    public static string ConfigPath =>
        Path.Combine(ConfigDir(Audit.Dir, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData)), "config.json");

    internal static string ConfigDir(string dir, string baseDir)
    {
        // (2) empty dir now lands in our own subfolder, not %LOCALAPPDATA% root
        if (string.IsNullOrWhiteSpace(dir))
            return Path.Combine(baseDir, "EscapeReality");
        var full = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dir, baseDir));
        return Path.GetDirectoryName(full) is { Length: > 0 } parent ? parent : full;
    }

    static bool IsEnvTrue(string? value) =>
        value is "1" || string.Equals(value, "true", StringComparison.OrdinalIgnoreCase);

    // (6) accepts true/false, "true"/"false"/"1"/"0", and 1/0 — same forms as the env path
    static bool TryReadBool(JsonElement obj, string name, out bool value)
    {
        value = false;
        if (!obj.TryGetProperty(name, out var el)) return false;
        switch (el.ValueKind)
        {
            case JsonValueKind.True: value = true; return true;
            case JsonValueKind.False: value = false; return true;
            case JsonValueKind.String:
                var s = el.GetString();
                if (s is "1" || string.Equals(s, "true", StringComparison.OrdinalIgnoreCase)) { value = true; return true; }
                if (s is "0" || string.Equals(s, "false", StringComparison.OrdinalIgnoreCase)) { value = false; return true; }
                return false;
            case JsonValueKind.Number:
                if (el.TryGetInt32(out var n) && (n == 0 || n == 1)) { value = n == 1; return true; }
                return false;
            default:
                return false;
        }
    }

    public static AutonomyConfig Load(string? path = null) => LoadWithWarnings(path).Config;

    public static (AutonomyConfig Config, List<string> Warnings) LoadWithWarnings(string? path = null)
    {
        path ??= ConfigPath;
        var cfg = new AutonomyConfig();
        var warnings = new List<string>();
        try
        {
            if (File.Exists(path))
            {
                using var doc = JsonDocument.Parse(File.ReadAllText(path));
                if (doc.RootElement.ValueKind != JsonValueKind.Object)
                {
                    warnings.Add($"Malformed config root ({doc.RootElement.ValueKind}); using defaults.");
                }
                else if (doc.RootElement.TryGetProperty("autonomy", out var a))
                {
                    // (8) non-object autonomy section gets its own message instead of a generic catch
                    if (a.ValueKind != JsonValueKind.Object)
                    {
                        warnings.Add($"Malformed autonomy section ({a.ValueKind}); using defaults.");
                    }
                    else
                    {
                        var rawProfile = a.TryGetProperty("profile", out var p) && p.ValueKind == JsonValueKind.String
                            ? (p.GetString() ?? "strict")
                            : "strict";
                        var profileValue = rawProfile;
                        if (profileValue.ToLowerInvariant() is not ("permissive" or "strict"))
                        {
                            warnings.Add($"Unknown autonomy profile '{rawProfile}' in config; falling back to 'strict'.");
                            profileValue = "strict";
                        }

                        var enabledOk = TryReadBool(a, "enabled", out var enabled);
                        if (!enabledOk && a.TryGetProperty("enabled", out var e))
                            warnings.Add($"Non-boolean 'enabled' value ({e.ValueKind}); treating as false.");

                        var destructiveOk = TryReadBool(a, "allowDestructive", out var destructive);
                        if (!destructiveOk && a.TryGetProperty("allowDestructive", out var d))
                            warnings.Add($"Non-boolean 'allowDestructive' value ({d.ValueKind}); treating as false.");

                        cfg = new AutonomyConfig(
                            enabled,
                            profileValue,
                            destructive,
                            a.TryGetProperty("maxMinutes", out var m) && m.TryGetInt32(out var mm) ? Math.Clamp(mm, 1, 240) : 25,
                            a.TryGetProperty("maxReplans", out var r) && r.TryGetInt32(out var rr) ? Math.Clamp(rr, 0, 50) : 10);
                    }
                }
            }
        }
        catch (Exception ex)
        {
            warnings.Add($"Failed to load autonomy config: {ex.Message}");
        }

        if (IsEnvTrue(Environment.GetEnvironmentVariable("ER_AUTONOMY")))
            cfg = cfg with { Enabled = true };

        // (3) env profile is now validated the same way the JSON value is
        var profile = Environment.GetEnvironmentVariable("ER_PROFILE");
        if (!string.IsNullOrWhiteSpace(profile))
        {
            if (profile.ToLowerInvariant() is "permissive" or "strict")
                cfg = cfg with { Profile = profile };
            else
                warnings.Add($"Unknown ER_PROFILE '{profile}'; keeping '{cfg.Profile}'.");
        }

        if (IsEnvTrue(Environment.GetEnvironmentVariable("ER_ALLOW_DESTRUCTIVE")))
            cfg = cfg with { AllowDestructive = true };
        if (int.TryParse(Environment.GetEnvironmentVariable("ER_AUTONOMY_MINUTES"), out var minutes))
            cfg = cfg with { MaxMinutes = Math.Clamp(minutes, 1, 240) };
        return (cfg, warnings);
    }

    public bool Save(string? path = null) => TrySave(path, out _);

    // (4) atomic write + error surfaced instead of swallowed
    public bool TrySave(string? path, out string? error)
    {
        error = null;
        path ??= ConfigPath;
        string? tmp = null;
        try
        {
            JsonObject root;
            if (File.Exists(path))
            {
                if (JsonNode.Parse(File.ReadAllText(path)) is not JsonObject obj)
                {
                    error = "Existing config root is not a JSON object.";
                    return false;
                }
                root = obj;
            }
            else
            {
                root = new JsonObject();
            }

            root["autonomy"] = new JsonObject
            {
                ["enabled"] = Enabled,
                ["profile"] = Profile,
                ["allowDestructive"] = AllowDestructive,
                ["maxMinutes"] = MaxMinutes,
                ["maxReplans"] = MaxReplans
            };

            var dir = Path.GetDirectoryName(path);
            if (string.IsNullOrEmpty(dir))
            {
                error = $"Config path has no directory: '{path}'.";
                return false;
            }
            Directory.CreateDirectory(dir);
            tmp = Path.Combine(dir, $".{Path.GetFileName(path)}.{Guid.NewGuid():N}.tmp");
            File.WriteAllText(tmp, root.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));
            File.Move(tmp, path, overwrite: true);
            tmp = null;
            return true;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return false;
        }
        finally
        {
            if (tmp is not null)
            {
                try { File.Delete(tmp); } catch { /* best effort */ }
            }
        }
    }

    public List<string> Validate()
    {
        var errors = ToPolicy().SelfTest();
        if (Profile?.ToLowerInvariant() is not ("permissive" or "strict"))
            errors.Add($"Unknown autonomy profile: '{Profile}'");
        if (MaxMinutes is < 1 or > 240)
            errors.Add($"Invalid MaxMinutes: {MaxMinutes} (expected 1-240)");
        if (MaxReplans is < 0 or > 50)
            errors.Add($"Invalid MaxReplans: {MaxReplans} (expected 0-50)");
        return errors;
    }

    public AutonomyConfig ForRun(string mode) => ForRunWithNote(mode).Config;

    public (AutonomyConfig Config, string? Note) ForRunWithNote(string mode) =>
        string.Equals(mode?.Trim(), "all", StringComparison.OrdinalIgnoreCase)
            ? (this with { Enabled = true, Profile = "permissive", AllowDestructive = true },
               "Mode 'all' escalated autonomy to enabled/permissive/allowDestructive.")
            : (this, null);

    public AutonomyPolicy ToPolicy() => new()
    {
        MaxTier = AllowDestructive ? AutonomyTier.Destructive : AutonomyTier.Desktop,
        PermissiveShell = string.Equals(Profile, "permissive", StringComparison.OrdinalIgnoreCase),
        AllowDestructive = AllowDestructive,
        ShellAllowlist = new HashSet<string>(DefaultAllowlist, StringComparer.OrdinalIgnoreCase)
    };
}
