using EscapeReality.Agent;
using System.IO;
using System.Text.Json.Nodes;

var folder = Directory.CreateTempSubdirectory("ER-verify-").FullName;
var file = Path.Combine(folder, "sample.txt");
void Check(bool condition, string name)
{
    if (!condition) throw new Exception("FAIL " + name);
    Console.WriteLine("PASS " + name);
}
try
{
    File.WriteAllText(file, "sample");
    var tools = new Tools(folder);
    Check(tools.Resolve("sample.txt") == file, "relative path");
    foreach (var path in new[] { "../outside", @"C:\outside", "file:stream" })
    {
        bool rejected = false;
        try { tools.Resolve(path); } catch (IOException) { rejected = true; }
        Check(rejected, "reject " + path);
    }
    var registry = new ToolRegistry(tools);
    var desktop = registry.Resolve("DesktopTool")!;
    var step = new Step("DesktopTool", "find", "Example", "", "");
    Check(desktop.Review(step) != null, "desktop requires review");
    Check(!(await desktop.ExecuteAsync(step, default)).Success, "direct desktop execution denied");
    Check(registry.Resolve("Unknown") == null, "unknown tool");
    Check(registry.Resolve("PowerShellTool")!.Review(new Step("PowerShellTool", "resolve", "git", "", "")) != null, "shell requires review");
    Check(registry.Resolve("FileSystemTool")!.Review(new Step("FileSystemTool", "patch", "[]", "", "")) != null, "patch requires review");
    Check(AutonomousLoop.Fresh((nint)1, (nint)1, [1], [1], 100), "fresh matching frame");
    Check(!AutonomousLoop.Fresh((nint)1, (nint)2, [1], [1], 100), "focus change rejected");
    Check(!AutonomousLoop.Fresh((nint)1, (nint)1, [1], [2], 100), "changed frame rejected");
    Check(!AutonomousLoop.Fresh((nint)1, (nint)1, [1], [1], 60001), "expired frame rejected");
    var guard = new Outcome.Guard();
    var action = new JsonObject { ["type"] = "click" };
    var state = new Outcome.State("target", "hash", 1, 2);
    guard.Record(action, state, state);
    Check(guard.Repeated(action, state), "unchanged repeated action blocked");
    guard.Reset();
    Check(!guard.Repeated(action, state), "guard reset");
    using var cancel = new CancellationTokenSource();
    cancel.Cancel();
    bool cancelled = false;
    try { await tools.Execute("read_file", new JsonObject { ["path"] = "sample.txt" }, false, cancel.Token); }
    catch (OperationCanceledException) { cancelled = true; }
    Check(cancelled, "cancelled read");
    var text = await tools.Execute("read_file", new JsonObject { ["path"] = "sample.txt" }, false, default);
    Check(text.Contains("sample"), "workspace read");
    var policy = new AutonomyConfig(Enabled: true, Profile: "permissive", AllowDestructive: false).ToPolicy();
    Check(!policy.Auto(AutonomyTier.Destructive, null), "destructive tier denied");
    Check(policy.Auto(AutonomyTier.Write, null), "write tier granted");
    var budget = new RunBudget { MaxActions = 2, MaxWallClock = TimeSpan.FromMinutes(1), MaxReplans = 1 };
    Check(budget.Charge() == null && budget.Charge() == null && budget.Charge() != null, "action cap");
    Check(budget.Replan() == null && budget.Replan() != null, "replan cap");
    if (args.Contains("--grant-regression"))
    {
        var shellTier = AutonomyPolicy.Classify("run_powershell", "");
        if (policy.Auto(shellTier, "Remove-Item sample"))
        {
            Console.Error.WriteLine("FAIL destructive shell command receives automatic approval");
            Environment.ExitCode = 1;
        }
        else Console.WriteLine("PASS destructive shell command requires review");
    }

    Console.WriteLine("Baseline checks passed. No desktop input or cloud requests made.");
}
finally
{
    if (File.Exists(file)) File.Delete(file);
    Directory.Delete(folder);
}



