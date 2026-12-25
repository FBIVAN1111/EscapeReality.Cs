using EscapeReality.Agent;

namespace Verification;

internal static class PolicyTests
{
    static int _fail;

    static void Check(string name, bool ok)
    {
        Console.WriteLine((ok ? "PASS " : "FAIL ") + name);
        if (!ok) _fail++;
    }

    internal static int Run()
    {
        var permissive = new AutonomyPolicy { MaxTier = AutonomyTier.Desktop, PermissiveShell = true };
        var granted = new AutonomyPolicy
        {
            MaxTier = AutonomyTier.Destructive, PermissiveShell = true, AllowDestructive = true
        };
        var strict = new AutonomyPolicy
        {
            MaxTier = AutonomyTier.Desktop, PermissiveShell = false,
            ShellAllowlist = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "git", "dotnet" }
        };

        Check("rm destructive", AutonomyPolicy.IsDestructiveCommand("rm -rf out"));
        Check("remove-item destructive", AutonomyPolicy.IsDestructiveCommand("Remove-Item out -Recurse"));
        Check("git clean destructive", AutonomyPolicy.IsDestructiveCommand("git clean -fdx"));
        Check("semicolon compound destructive", AutonomyPolicy.IsDestructiveCommand("cd sub; rm -rf out"));
        Check("and compound destructive", AutonomyPolicy.IsDestructiveCommand("cd sub && npm uninstall left-pad"));
        Check("pipe destructive", AutonomyPolicy.IsDestructiveCommand("Get-ChildItem | Remove-Item"));
        Check("wrapped command destructive", AutonomyPolicy.IsDestructiveCommand("pwsh -Command \"Remove-Item out\""));
        Check("git status safe", !AutonomyPolicy.IsDestructiveCommand("git status"));
        Check("dotnet build safe", !AutonomyPolicy.IsDestructiveCommand("dotnet build"));

        Check("classify shell destructive", AutonomyPolicy.Classify("run_powershell", "run", "rm -rf x") == AutonomyTier.Destructive);
        Check("classify shell safe", AutonomyPolicy.Classify("run_powershell", "run", "git status") == AutonomyTier.Shell);
        Check("classify internet read", AutonomyPolicy.Classify("internet_check", "run") == AutonomyTier.Read);
        Check("classify desktop input", AutonomyPolicy.Classify("desktop", "click") == AutonomyTier.Desktop);
        Check("classify patch write", AutonomyPolicy.Classify("filesystemtool", "patch") == AutonomyTier.Write);

        Check("internet goal matches", InternetCheck.Matches("check my internet"));
        Check("non internet goal rejected", !InternetCheck.Matches("list the workspace"));

        Check("permissive blocks destructive without grant", !permissive.Auto(AutonomyTier.Destructive, "rm x"));
        Check("grant allows destructive", granted.Auto(AutonomyTier.Destructive, "rm x"));
        Check("auto reclassifies destructive shell", !permissive.Auto(AutonomyTier.Shell, "rm -rf x"));
        Check("permissive allows plain shell", permissive.Auto(AutonomyTier.Shell, "cargo build"));
        Check("strict blocks unknown head", !strict.Auto(AutonomyTier.Shell, "cargo build"));
        Check("strict allows allowlisted head", strict.Auto(AutonomyTier.Shell, "git status"));
        Check("strict blocks destructive allowlisted", !strict.Auto(AutonomyTier.Destructive, "git clean -fdx"));
        Check("internet allowed under strict", strict.Auto(AutonomyTier.Read, null));
        Check("read allowed", strict.Auto(AutonomyTier.Read, null));
        Check("write allowed", strict.Auto(AutonomyTier.Write, null));

        var cap = new RunBudget { MaxActions = 2, MaxWallClock = TimeSpan.FromMinutes(5) };
        Check("charge allows under cap", cap.Charge() is null);
        Check("charge allows at cap", cap.Charge() is null);
        Check("charge blocks over cap", cap.Charge() is not null);
        Check("action reason labelled", cap.Charge()?.Contains("Action") == true);

        var clock = new RunBudget { MaxActions = 99, MaxWallClock = TimeSpan.FromMilliseconds(30) };
        Thread.Sleep(80);
        Check("wall clock blocks", clock.Charge() is not null);
        Check("clock reason labelled", clock.Charge()?.Contains("clock") == true);

        var streak = new RunBudget { MaxActions = 99, MaxWallClock = TimeSpan.FromMinutes(5), MaxConsecutiveFailures = 2 };
        Check("failure under limit", streak.Fail(false) is null);
        Check("failure at limit", streak.Fail(false) is not null);
        Check("success resets streak", streak.Fail(true) is null);

        var replans = new RunBudget { MaxActions = 99, MaxWallClock = TimeSpan.FromMinutes(5), MaxReplans = 1 };
        Check("first replan allowed", replans.Replan() is null);
        Check("second replan blocked", replans.Replan() is not null);

        return _fail;
    }
}

internal static class PolicyTestsBootstrap
{
    [System.Runtime.CompilerServices.ModuleInitializer]
    internal static void Init()
    {
        if (PolicyTests.Run() > 0) Environment.ExitCode = 1;
    }
}
