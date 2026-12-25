using System.IO;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Data.Sqlite;

namespace EscapeReality.Agent;

public sealed record AgentResult(bool Success,string Answer,int Attempts,string? Outcome=null);
public sealed record Observation(Step Step,bool Verified,string Output,string Evidence);
public sealed class ExecutionState(string goal,int budget)
{
    public string Goal=>goal;
    public List<Observation> Observations {get;}=[];
    public int Remaining=>budget-Observations.Count;
    public string Status {get;set;}="running";
}
public sealed class VerificationEngine
{
    public async Task<ToolResult> CheckAsync(IAgentTool tool,Step step,ToolResult result,CancellationToken ct){
        if(!result.Success)return result;
        if(tool is PowerShellTool ps)return await ps.VerifyAsync(step,result,ct);
        if(!string.IsNullOrEmpty(step.expected)&&!result.Output.Contains(step.expected,StringComparison.OrdinalIgnoreCase))
            return result with{Success=false,Evidence="Expected output was absent."};
        return result;
    }
}
public sealed class MemoryStore(string dbPath,string runId)
{
    private SqliteConnection Open(){
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath)!);
        var db=new SqliteConnection(new SqliteConnectionStringBuilder{DataSource=dbPath}.ToString());
        db.Open();
        using var create=db.CreateCommand();
        create.CommandText="CREATE TABLE IF NOT EXISTS agent_runs (id TEXT PRIMARY KEY, updated TEXT, state TEXT)";
        create.ExecuteNonQuery();return db;
    }
    public string RecentContext(){
        // Never transfer context from another run to a cloud provider.
        using var db=Open();using var cmd=db.CreateCommand();
        cmd.CommandText="SELECT state FROM agent_runs WHERE id=$id";
        cmd.Parameters.AddWithValue("$id",runId);
        return cmd.ExecuteScalar() as string??"";
    }
    public void Persist(ExecutionState state){
        using var db=Open();using var cmd=db.CreateCommand();
        cmd.CommandText="INSERT OR REPLACE INTO agent_runs VALUES($id,$at,$state)";
        cmd.Parameters.AddWithValue("$id",runId);
        cmd.Parameters.AddWithValue("$at",DateTime.UtcNow.ToString("O"));
        cmd.Parameters.AddWithValue("$state",JsonSerializer.Serialize(state));
        cmd.ExecuteNonQuery();
    }
}

public sealed class Orchestrator(IProvider provider, ToolRegistry tools, MemoryStore memory,
    Func<string,string,CancellationToken,Task<bool>> approve,Action<string,object?> emit,int budget=6,
    AutonomyPolicy? policy=null,RunBudget? runBudget=null)
{
    readonly VerificationEngine verify=new();
    public async Task<AgentResult> RunAsync(string goal,CancellationToken ct){
        var state=new ExecutionState(goal,Math.Max(1,runBudget?.MaxActions??Math.Clamp(budget,1,6)));
        AgentResult End(bool ok,string text){
            state.Status=ok?"done":"blocked";
            emit(ok?"answer":"error",text);
            return new(ok,text,state.Observations.Count);
        }
        AgentResult Exhausted(string reason){
            var result=End(false,"Budget exhausted. "+reason);
            state.Status="budget";
            return result with { Outcome="budget" };
        }
        try{
            var plan=await provider.PlanAsync(goal,memory.RecentContext(),ct);
            while(true){
                ct.ThrowIfCancellationRequested();
                if(!string.IsNullOrWhiteSpace(plan.diagnosis))emit("note",plan.diagnosis);
                if(plan.steps.Length==0){
                    var missing=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach(var o in state.Observations){
                        if(o.Step.operation=="resolve"&&!o.Verified)missing.Add(o.Step.value);
                        if(o.Verified && o.Step.operation=="add_path")missing.Remove(o.Step.argument);
                        if(o.Verified && o.Step.operation=="resolve")missing.Remove(o.Step.value);
                    }
                    bool verified=state.Observations.LastOrDefault()?.Verified==true && missing.Count==0;
                    return End(verified,verified&&plan.answer.Length>0?plan.answer:
                        "No verified completion. "+(plan.answer.Length>0?plan.answer:plan.diagnosis));
                }
                if(state.Remaining==0)return Exhausted("Action limit reached.");
                foreach(var step in plan.steps){
                    ct.ThrowIfCancellationRequested();
                    if(state.Remaining==0)break;
                    if(runBudget!=null){var stop=runBudget.Charge();if(stop!=null)return Exhausted(stop);}
                    var id=Guid.NewGuid().ToString("N");
                    emit("tool",new{id,name=step.tool+" · "+step.operation,args=step});
                    var tool=tools.Resolve(step.tool);
                    ToolResult result;
                    try{
                        if(tool==null)result=new(false,"tool_not_found");
                        else{
                            var review=tool.Review(step);
                            var command=tool is PowerShellTool?PowerShellTool.Command(step):null;
                            var tier=AutonomyPolicy.Classify(step.tool,step.operation,command);
                            bool automatic=policy?.Auto(tier,command)==true;
                            if(review!=null&&automatic)emit("note",$"Auto-approved · {tier} · {step.tool} {step.operation}");
                            if(review!=null&&!automatic&&!await approve(id,review,ct)){
                                emit("result",new{id,status="blocked",result="Declined by user."});
                                return End(false,"Stopped at your request.");
                            }
                            ct.ThrowIfCancellationRequested();
                            var output=tool is DesktopTool desktop && review!=null
                                ?await desktop.AfterApproval(step,ct):await tool.ExecuteAsync(step,ct);
                            if(tool is DesktopTool d && d.Artifact is {} shot)
                                emit("artifact",new{id,key=shot.Key,hash=RunJournal.Hash(shot.Bytes)});
                            result=await verify.CheckAsync(tool,step,output,ct);
                        }
                    }catch(OperationCanceledException) when(ct.IsCancellationRequested){
                        var status=runBudget?.Deadline?.Outcome??"stopped";
                        var message=runBudget?.Deadline?.Message??"Stopped by user.";
                        state.Observations.Add(new Observation(step,false,message,status));
                        emit("result",new{id,status,result=message});
                        throw;
                    }catch(Exception e) when(e is not OperationCanceledException){
                        result=new(false,e.Message,"Tool error");
                    }
                    var observation=new Observation(step,result.Success,result.Output[..Math.Min(4000,result.Output.Length)],result.Evidence);
                    state.Observations.Add(observation);
                    bool deliveryOnly=tool is DesktopTool && step.operation is ("click" or "type" or "key" or "hotkey" or "scroll" or "drag") && result.Success;
                    var evidence=new {verified=result.Success&&!deliveryOnly,deliveryOnly,details=result.Evidence};
                    emit("result",new{id,status=result.Success?"ok":"failed",result=result.Output,evidence});
                    memory.Persist(state);
                    Audit.Write(new{goal,provider="codex",observation});
                    if(runBudget!=null){var stop=runBudget.Fail(result.Success);if(stop!=null)return Exhausted(stop);}
                    if(!result.Success && tool is DesktopTool)return End(false,result.Output);
                    if(!result.Success)break;
                }
                ct.ThrowIfCancellationRequested();
                if(runBudget!=null && !state.Observations[^1].Verified){var stop=runBudget.Replan();if(stop!=null)return Exhausted(stop);}
                plan=await provider.ReviseAsync(state,ct);
            }
        }catch(OperationCanceledException){state.Status=runBudget?.Deadline?.Outcome??(ct.IsCancellationRequested?"stopped":"error");throw;}
        catch{state.Status="error";throw;}
        finally{memory.Persist(state);}
    }
}
