namespace EscapeReality.Agent;

public enum AutonomyTier { Read = 0, Write = 1, Shell = 2, Desktop = 3, Destructive = 4 }

public sealed class AutonomyPolicy
{
    public required AutonomyTier MaxTier { get; init; }
    public bool PermissiveShell { get; init; }
    public bool AllTools => MaxTier==AutonomyTier.Destructive && AllowDestructive && PermissiveShell;
    public bool AllowDestructive { get; init; }
    public HashSet<string> ShellAllowlist { get; init; } = new(StringComparer.OrdinalIgnoreCase);

    static readonly HashSet<string> DestructiveHeads = new(StringComparer.OrdinalIgnoreCase)
    {
        "rm","del","erase","rmdir","rd","mv","move","move-item","remove-item","clear-content",
        "format-volume","stop-process","reg","sc","robocopy","xcopy","shutdown","restart-computer",
        "uninstall-package","set-content","clear-item","remove-itemproperty","remove-variable","format","diskpart"
    };

    static readonly string[] Wrappers = { "pwsh", "powershell", "cmd", "bash", "sh" };
    static readonly string[] FlagForms = { " -command ", " -encodedcommand ", " /c ", " -c " };

    static string? Head(string? command)
    {
        if (string.IsNullOrWhiteSpace(command)) return null;
        var head = command.TrimStart().Split((char[]?)null,StringSplitOptions.RemoveEmptyEntries)[0];
        return head.TrimStart((char)38,(char)46).Trim((char)34);
    }

    static int FlagIndex(string segment)
    {
        var lower = segment.ToLowerInvariant();
        foreach (var flag in FlagForms)
        {
            var i = lower.IndexOf(flag, StringComparison.Ordinal);
            if (i >= 0) return i + flag.Length - 1;
        }
        return -1;
    }

    // Strips a shell wrapper so a verb nested inside -Command is still inspected.
    static string Unwrap(string segment)
    {
        for (int depth = 0; depth < 3; depth++)
        {
            var head = Head(segment);
            if (head is null) return segment;
            if (Array.FindIndex(Wrappers, w => w.Equals(head, StringComparison.OrdinalIgnoreCase)) < 0) return segment;
            var idx = FlagIndex(segment);
            if (idx < 0) return segment;
            segment = segment[(idx + 1)..].Trim();
            if (segment.Length >= 2 && segment[0] == (char)34 && segment[^1] == (char)34)
                segment = segment[1..^1].Trim();
        }
        return segment;
    }

    static string Second(string segment)
    {
        var parts = segment.TrimStart().Split((char)32, StringSplitOptions.RemoveEmptyEntries);
        return parts.Length > 1 ? parts[1].Trim((char)34) : "";
    }

    static bool SegmentDestructive(string raw)
    {
        var segment = Unwrap(raw);
        var head = Head(segment);
        if (head is null) return false;
        var second = Second(segment).ToLowerInvariant();
        return head.ToLowerInvariant() switch
        {
            "git" => second is "reset" or "clean" or "checkout" or "restore" or "rm" or "mv"
                     or "rebase" or "stash" or "push" or "pull" or "merge",
            "npm" or "pnpm" or "yarn" => second is "uninstall" or "remove" or "un" or "prune" or "publish",
            "dotnet" => second is "clean" or "nuget",
            _ => DestructiveHeads.Contains(head)
        };
    }

    public static bool IsDestructiveCommand(string? command)
    {
        if (string.IsNullOrWhiteSpace(command)) return false;
        foreach (var segment in command.Split(new[]{"&&","||",";","|","\r","\n"}, StringSplitOptions.RemoveEmptyEntries))
            if (SegmentDestructive(segment)) return true;
        return false;
    }

    public static AutonomyTier Classify(string tool, string operation, string? command = null)
    {
        var t = tool.ToLowerInvariant();
        var o = (operation ?? "").ToLowerInvariant();
        if (o is "delete" or "remove" or "reset" or "clean" or "truncate") return AutonomyTier.Destructive;
        if (t is "internet_check" or "internettool") return AutonomyTier.Read;
        if (t.Contains("desktop")) return AutonomyTier.Desktop;
        if (t=="filesystemtool" && o=="patch") return AutonomyTier.Write;
        if (t.Contains("powershell") || t.Contains("shell"))
            return IsDestructiveCommand(command) ? AutonomyTier.Destructive : AutonomyTier.Shell;
        if (t.Contains("write") || t.Contains("edit") || t.Contains("patch")
            || t.Contains("create") || t.Contains("append")) return AutonomyTier.Write;
        if (t.Contains("git") && o is not ("status" or "diff" or "log" or "branch")) return AutonomyTier.Write;
        return AutonomyTier.Read;
    }

    public bool Auto(AutonomyTier tier, string? command)
    {
        if (tier==AutonomyTier.Shell && IsDestructiveCommand(command)) tier=AutonomyTier.Destructive;
        if (tier > MaxTier) return false;
        if (tier == AutonomyTier.Destructive && !AllowDestructive) return false;
        if (tier == AutonomyTier.Shell && !PermissiveShell)
        {
            var head = Head(Unwrap(command ?? ""));
            return head != null && ShellAllowlist.Contains(head);
        }
        return true;
    }

    public (AutonomyTier Tier, bool Auto, string Head) Explain(string command)
    {
        var tier = Classify("run_powershell", "run", command);
        return (tier, Auto(tier, command), Head(Unwrap(command)) ?? "?");
    }

    // Deterministic classification checks. Runs before each autonomous run.
    public List<string> SelfTest()
    {
        var fail = new List<string>();
        void Check(string name, bool ok) { if (!ok) fail.Add(name); }
        var permissive = new AutonomyPolicy { MaxTier = AutonomyTier.Desktop, PermissiveShell = true };
        var granted = new AutonomyPolicy { MaxTier = AutonomyTier.Destructive, PermissiveShell = true, AllowDestructive = true };
        var strict = new AutonomyPolicy { MaxTier = AutonomyTier.Desktop, PermissiveShell = false,
            ShellAllowlist = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "git", "dotnet" } };

        Check("rm is destructive", IsDestructiveCommand("rm -rf out"));
        Check("git clean is destructive", IsDestructiveCommand("git clean -fdx"));
        Check("semicolon compound is destructive", IsDestructiveCommand("cd sub; rm -rf out"));
        Check("and compound is destructive", IsDestructiveCommand("cd sub && npm uninstall left-pad"));
        Check("wrapped command is destructive", IsDestructiveCommand("pwsh -Command \"Remove-Item out -Recurse\""));
        Check("git status is not destructive", !IsDestructiveCommand("git status"));
        Check("dotnet build is not destructive", !IsDestructiveCommand("dotnet build"));
        Check("destructive blocks without grant", !permissive.Auto(AutonomyTier.Destructive, "rm x"));
        Check("destructive passes with grant", granted.Auto(AutonomyTier.Destructive, "rm x"));
        Check("permissive shell allows plain command", permissive.Auto(AutonomyTier.Shell, "cargo build"));
        Check("strict shell blocks unknown head", !strict.Auto(AutonomyTier.Shell, "cargo build"));
        Check("strict shell allows allowlisted head", strict.Auto(AutonomyTier.Shell, "git status"));
        Check("strict shell blocks destructive allowlisted", !strict.Auto(AutonomyTier.Destructive, "git clean -fdx"));
        foreach(var operation in new[]{"observe","find","screenshot","move","click","right_click","double_click","type","key","hotkey","drag","scroll"})
            foreach(var name in new[]{"desktop_action","DesktopTool"}){
                var tier=Classify(name,operation);
                Check(name+" "+operation,tier==AutonomyTier.Desktop && permissive.Auto(tier,null));
            }
        Check("internet is read",Classify("internet_check","")==AutonomyTier.Read&&Classify("InternetTool","check")==AutonomyTier.Read);
        Check("patch is a write",Classify("FileSystemTool","patch")==AutonomyTier.Write);
        Check("destructive review matches config",Explain("Remove-Item sample").Auto==(AllowDestructive&&MaxTier==AutonomyTier.Destructive));
        return fail;
    }
}
