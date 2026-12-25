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
    foreach (var path in new[] { "../outside", @"C:\outside", "file:stream", "CON", "conin$.txt", "COM1.log", "LPT9", "COM\u00B9" })
    {
        bool rejected = false;
        try { tools.Resolve(path); } catch (IOException) { rejected = true; }
        Check(rejected, "reject " + path);
    }
    foreach (var path in new[] { "COM0", "LPT0" })
        Check(tools.Resolve(path) == Path.Combine(folder, path), "allow " + path);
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
    Check(!AutonomousLoop.Fresh((nint)1, (nint)1, [1], [1], 180001), "expired frame rejected");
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
    Check(policy.SelfTest().Count==0 && new AutonomyConfig().Validate().Count==0,"startup and run policy checks");
    Check(new AutonomyConfig(Profile:"invalid").Validate().Count!=0,"bad profile fails closed");
    Check(InternetCheck.Matches("Check my internet") && !InternetCheck.Matches("Check my internet and write")
        && AutonomyPolicy.Classify("internet_check","")==AutonomyTier.Read && AutonomyPolicy.Classify("InternetTool","check")==AutonomyTier.Read
        && registry.Resolve("InternetTool")!.Review(new("InternetTool","check","","",""))==null,"internet read tier and no grant");
    foreach(var op in new[]{"find","observe","screenshot","move","click","right_click","double_click","drag","scroll","type","key","hotkey"})
        Check(new[]{"DesktopTool","desktop_action"}.All(name=>AutonomyPolicy.Classify(name,op)==AutonomyTier.Desktop&&policy.Auto(AutonomyTier.Desktop,null)),"desktop grant "+op);
    void Reject(Action test,string reason){
        try{test();}catch(InvalidOperationException){Check(true,reason);return;}
        throw new Exception("FAIL "+reason);
    }
    DesktopGuard.Keyboard("type",new string('a',256));
    DesktopGuard.Keyboard("hotkey","ctrl+a");
    Reject(()=>DesktopGuard.Keyboard("type",new string('x',257)),"257 characters blocked");
    Reject(()=>DesktopGuard.Keyboard("key","win+r"),"unsupported shortcut blocked");
    Reject(()=>DesktopGuard.Tree(true,false),"populated tree blocks coordinate click");
    var target=new DesktopGuard.Target(1,12,"test");
    Reject(()=>DesktopGuard.Frame(target,target with{Title="other"},default,default,[1],[1],Environment.TickCount64),"window identity changed");
    Check(DesktopGuard.Inside(0,0,10,10)&&!DesktopGuard.Inside(10,1,10,10)&&!DesktopGuard.Inside(-1,0,10,10),"point bounds");
    var limits=new RunBudget{MaxActions=4,MaxWallClock=TimeSpan.FromMinutes(1)};
    Check(limits.Fail(false)==null&&limits.Replan()==null&&limits.Fail(false)==null&&limits.Fail(false)!=null,"failure cap across replans");
    Check(AutonomyPolicy.Classify("FileSystemTool","patch")==AutonomyTier.Write,"patch tier");
    var granted=new AutonomyConfig(true,"permissive",true).ToPolicy();
    Check(!policy.Auto(AutonomyTier.Shell,"Remove-Item sample")&&granted.Auto(AutonomyTier.Shell,"Remove-Item sample"),"destructive command reclassification");
    Audit.Dir=Path.Combine(folder,"artifacts");
    var loop=new AutonomousLoop();
    var display=new Capture.Display("fixture",new System.Drawing.Rectangle(0,0,1,1),true);
    JsonObject Call(string name,object args)=>System.Text.Json.JsonSerializer.SerializeToNode(new{function=new{name,arguments=args}})!.AsObject();
    JsonObject Batch(params JsonObject[] calls)=>new(){["role"]="assistant",["content"]="",["tool_calls"]=new JsonArray(calls)};
    var multi=new RunBudget{MaxActions=2,MaxWallClock=TimeSpan.FromSeconds(20)};
    int saves=0;
    var status=await loop.ChatLoopAsync("fixture",new(),tools,false,2,display,
        (_,_)=>Task.FromResult(Batch(Call("read_file",new{path="sample.txt"}),Call("read_file",new{path="sample.txt"}))),
        (_,_,_)=>throw new Exception("unexpected card"),(_,_)=>{},()=>saves++,default,policy,multi);
    Check(status=="budget"&&multi.Actions==2&&saves>=2,"two dispatches in one turn charge twice and checkpoint");
    foreach(var allow in new[]{false,true}){
        int cards=0; bool autoNote=false;
        // Invalid timeout prevents process creation even if approval is automatic.
        await loop.ChatLoopAsync("fixture",new(),tools,true,1,display,
            (_,_)=>Task.FromResult(Batch(Call("run_powershell",new{command="Remove-Item sample",timeout_sec=0}))),
            (_,_,_)=>{cards++;return Task.FromResult(false);},
            (ch,_)=>autoNote|=ch=="note",()=>{},default,allow?granted:policy);
        Check(cards==(allow?0:1)&&autoNote==allow&&File.Exists(file),"destructive access "+(allow?"on skips card":"off shows card"));
    }
    var defaults=new AutonomyConfig();
    var all=defaults.ForRun("all").ToPolicy();
    Check(all.AllTools&&Enum.GetValues<AutonomyTier>().All(t=>all.Auto(t,null))&&!defaults.ForRun("auto").ToPolicy().AllTools,"all tools grant is run scoped");
    var script=new Step("PowerShellTool","run","Add-Content -LiteralPath sample.txt -Value 'once'; (1..3 | Measure-Object -Sum).Sum","","6");
    var db=Path.Combine(folder,"fixture.db");
    try{
        foreach(bool accepted in new[]{false,true}){
            int cards=0;
            var runner=new Orchestrator(new ScriptPlan(script),registry,new MemoryStore(db,Guid.NewGuid().ToString("N")),
                (_,_,_)=>{cards++;return Task.FromResult(false);},(_,_)=>{},3,accepted?all:null,
                new RunBudget{MaxActions=3,MaxWallClock=TimeSpan.FromMinutes(1)});
            var response=await runner.RunAsync("fixture",default);
            Check(response.Success==accepted&&cards==(accepted?0:1)&&File.ReadAllText(file).Trim()==(accepted?"sampleonce":"sample"),
                accepted?"Codex dispatch runs script once including verification":"declined Codex action performs no write");
        }
    }finally{
        Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
        File.Delete(db);
    }
    var ps=registry.Resolve("PowerShellTool")!;
    var failed=await ps.ExecuteAsync(script with {value="Write-Output diagnostic; exit 7"},default);
    Check(!failed.Success&&failed.Output.Contains("diagnostic")&&failed.Evidence.Contains("exit=7"),"nonzero exit retains output");
    foreach(bool accepted in new[]{false,true}){
        int cards=0;
        var log=new JsonArray();
        var local=new RunBudget{MaxActions=1,MaxWallClock=TimeSpan.FromSeconds(30)};
        await loop.ChatLoopAsync("fixture",log,tools,true,1,display,
            (_,_)=>Task.FromResult(Batch(Call("run_powershell",new{command="1..4 | Measure-Object -Sum | Select-Object -ExpandProperty Sum"}))),
            (_,_,_)=>{cards++;return Task.FromResult(true);},(_,_)=>{},()=>{},default,accepted?all:null,local);
        Check(cards==(accepted?0:1)&&log.Last()!["status"]!.ToString()=="ok"&&JsonNode.Parse(log.Last()!["content"]!.ToString())!["stdout"]!.ToString().Trim()=="10",
            accepted?"Ollama grant runs pipeline without card":"approved fallback runs pipeline without secondary filter");
    }
    var retryBudget=new RunBudget{MaxActions=2,MaxWallClock=TimeSpan.FromSeconds(30),MaxReplans=0};
    var retryStatus=await loop.ChatLoopAsync("fixture",new(),tools,true,2,display,
        (_,_)=>Task.FromResult(Batch(Call("run_powershell",new{command="exit 7"}),Call("read_file",new{path="sample.txt"}))),
        (_,_,_)=>throw new Exception("unexpected card"),(_,_)=>{},()=>{},default,all,retryBudget);
    Check(retryStatus=="budget"&&retryBudget.Replans==1&&retryBudget.Actions==1,"failed shell discards queued calls and honors replan cap");
    foreach(var stop in new[]{false,true}){
        string expected=stop?"stopped":"budget";
        var id=Guid.NewGuid().ToString("N");
        var journal=new RunJournal(id,null,null,"fixture",2);
        var history=new JsonArray();
        var limits2=new RunBudget{MaxActions=2,MaxWallClock=TimeSpan.FromSeconds(stop?15:2)};
        using var userStop=new CancellationTokenSource();
        using var timer=limits2.Start(userStop.Token);
        var marker=Path.Combine(folder,"started-"+expected);
        if(stop)userStop.CancelAfter(2000);
        bool saved=false;
        try{
            await loop.ChatLoopAsync("fixture",history,tools,false,2,display,
                (_,_)=>Task.FromResult(Batch(Call("run_powershell",new{command=$"Set-Content -LiteralPath 'started-{expected}' -Value ok; Start-Sleep -Seconds 20",timeout_sec=25}))),
                (_,_,_)=>Task.FromResult(true),journal.Record,()=>saved=history.Count>2,timer.Token,null,limits2);
            throw new Exception("Expected cancellation");
        }catch(OperationCanceledException){journal.Finish(timer.Checkpoint(journal.Record));}
        var row=RunJournal.List().Single(r=>r.id==id);
        var transcript=System.Text.Json.JsonSerializer.Serialize(RunJournal.Load(id));
        Check(File.Exists(marker)&&saved&&row.outcome==expected&&history.Last()!["status"]!.ToString()==expected
            &&transcript.Contains(stop?"Stopped by user":"Budget exhausted"),"mid-command "+expected+" recorded in transcript and journal");
    }
    Console.WriteLine("All offline checks passed. No desktop input or cloud requests made.");
}
finally
{
    foreach(var path in new[]{"sample.txt","artifacts/audit.jsonl","runs.jsonl","started-budget","started-stopped"}){var full=Path.Combine(folder,path);if(File.Exists(full))File.Delete(full);}
    if(Directory.Exists(Path.Combine(folder,"artifacts")))Directory.Delete(Path.Combine(folder,"artifacts"));
    Directory.Delete(folder);
}

sealed class ScriptPlan(Step step):IProvider{
    public Task<Plan> PlanAsync(string goal,string recentContext,CancellationToken ct)=>Task.FromResult(new Plan("",[step],""));
    public Task<Plan> ReviseAsync(ExecutionState state,CancellationToken ct)=>Task.FromResult(new Plan("",[],"checked"));
}
